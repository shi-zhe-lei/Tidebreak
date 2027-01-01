using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    /// <summary>Exercise portable settings in memory without touching PlayerPrefs or the display.</summary>
    public class GraphicsOptionsChecks
    {
        [TestCase(false,false)]
        [TestCase(true,false)]
        [TestCase(false,true)]
        public void PlatformDefaultsCoverAllPresets(bool web,bool mac)
        {
            bool portable=web || mac;
            int[] firstTier={1,portable?3:2,2,1,1,2,1,portable?2:1,2,2,1,1,portable?0:4};
            Assert.AreEqual(firstTier.Length,(int)Effect.Count);
            for(int quality=0;quality<4;quality++)
                for(int i=0;i<firstTier.Length;i++)
                    Assert.AreEqual(quality>=firstTier[i],Preferences.DefaultEffect((Effect)i,quality,web,mac),
                        $"Tier {quality} / {(Effect)i}");
        }

        [Test]
        public void EachOverrideChangesOnlyItsOwnBitAndSurvivesPresetChanges()
        {
            var p=new Preferences { Quality=2 };
            var expected=new bool[13];
            for(int i=0;i<expected.Length;i++) expected[i]=p.Enabled((Effect)i);
            for(int i=0;i<expected.Length;i++)
            {
                p.ChangeEffect(i);
                expected[i]=!expected[i];
                for(int j=0;j<expected.Length;j++)
                {
                    Assert.AreEqual(j<=i,p.Pinned((Effect)j));
                    Assert.AreEqual(expected[j],p.Enabled((Effect)j));
                }
            }
            p.ChangeEffect(-1);
            p.ChangeEffect((int)Effect.Count+1);
            for(int quality=0;quality<4;quality++)
            {
                p.Quality=quality;
                for(int i=0;i<expected.Length;i++)
                    Assert.AreEqual(expected[i],p.Enabled((Effect)i));
            }
        }

        [Test]
        public void LegacyProfileMixedPinsAndResetRoundTripWithoutDisk()
        {
            var p=new Preferences();
            JsonUtility.FromJsonOverwrite("{\"Quality\":1}",p);
            Assert.Zero(p.GraphicsOverrides);
            p.ChangeEffect((int)Effect.Sky);
            p.ChangeEffect((int)Effect.Bloom);
            var restored=new Preferences();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(p),restored);
            restored.Quality=3;
            Assert.IsFalse(restored.Enabled(Effect.Sky));
            Assert.IsTrue(restored.Enabled(Effect.Weather));
            Assert.IsTrue(restored.Enabled(Effect.Hull));
            restored.Quality=0;
            Assert.IsTrue(restored.Enabled(Effect.Bloom));
            Assert.IsFalse(restored.Enabled(Effect.Hull));
            restored.ChangeEffect((int)Effect.Count);
            Assert.Zero(restored.GraphicsOverrides);
            Assert.Zero(restored.GraphicsValues);
            Assert.AreEqual(0,restored.Quality);
            for(int i=0;i<(int)Effect.Count;i++)
                Assert.AreEqual(Preferences.DefaultEffect((Effect)i,0,Preferences.Web,Preferences.Mac),
                    restored.Enabled((Effect)i));
        }

        [Test]
        public void ArrowsSwapColumnsAndWrapVerticallyIncludingReset()
        {
            for(int row=0;row<14;row++)
            {
                int adjacent=row%2==0?row+1:row-1;
                Assert.AreEqual(adjacent,Regatta.GraphicsRow(row,-1,0));
                Assert.AreEqual(adjacent,Regatta.GraphicsRow(row,1,0));
                Assert.AreEqual((row+12)%14,Regatta.GraphicsRow(row,0,-1));
                Assert.AreEqual((row+2)%14,Regatta.GraphicsRow(row,0,1));
                Assert.AreEqual(row,Regatta.GraphicsRow(row,0,0));
            }
        }

        static int Feed(ref ResolutionBudget budget,int frames,float seconds,int cap)
        {
            int changes=0;
            for(int i=0;i<frames;i++) if(budget.Observe(seconds,cap)) changes++;
            return changes;
        }

        [TestCase(1_280,720,1f)]
        [TestCase(1_600,900,.8f)]
        [TestCase(900,1_600,.8f)]
        public void SharedHudLimitsReductionInSmallWindows(int width,int height,float minimum)
        {
            var budget=new ResolutionBudget();
            budget.Reset(1,width,height);
            Feed(ref budget,660,.04f,60);
            Assert.AreEqual(minimum,budget.Scale,.001f);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(165)]
        public void FollowScreenKeepsFullScaleAtCapOrSixtyAndIgnoresSparseStalls(int refresh)
        {
            var p=new Preferences { Refresh=refresh,Limit=Preferences.FollowScreen };
            Assert.AreEqual(refresh,p.FrameCap);
            var b=new ResolutionBudget();
            b.Reset(1);
            int target=refresh==30?30:60;
            for(int i=0;i<5;i++)
            {
                Assert.IsFalse(b.Observe(.6f,p.FrameCap));
                Assert.IsFalse(b.Observe(.08f,p.FrameCap));
                Assert.Zero(Feed(ref b,2*target,1f/target,p.FrameCap));
            }
            Assert.AreEqual(1f,b.Scale);
            Assert.Greater(Feed(ref b,target,1.5f/target,p.FrameCap),0);
            Assert.Less(b.Scale,1f);
        }

        [Test]
        public void SustainedLoadDropsInStepsAndRecoversAfterFourGoodWindows()
        {
            var b=new ResolutionBudget();
            b.Reset(1);
            Assert.Zero(Feed(ref b,40,.025f,60));
            Assert.AreEqual(1,Feed(ref b,12,.025f,60));
            Assert.AreEqual(.935f,b.Scale,.0001f);
            Feed(ref b,600,.025f,60);
            Assert.AreEqual(.72f,b.Scale,.0001f);
            b.Reset(.8f);
            Assert.AreEqual(1,Feed(ref b,52,.025f,60));
            Assert.Zero(Feed(ref b,230,1f/60,60));
            Assert.AreEqual(1,Feed(ref b,80,1f/60,60));
            Assert.AreEqual(.76f,b.Scale,.0001f);
            Feed(ref b,1_000,1f/60,60);
            Assert.AreEqual(.8f,b.Scale,.0001f);
            Assert.AreEqual(b.Ceiling,b.Scale);
        }

        [TestCase(0,.7f,1_250_000)]
        [TestCase(1,.87f,1_850_000)]
        [TestCase(2,1f,2_850_000)]
        [TestCase(3,1.15f,4_500_000)]
        public void RetinaBudgetLimitsInternalPixelsOnlyWhenAdaptive(int tier,float native,int pixels)
        {
            Assert.AreEqual(native,ResolutionBudget.Maximum(tier,3_456,2_234,false));
            Assert.AreEqual(native,ResolutionBudget.Maximum(tier,0,0,true));
            Assert.AreEqual(native,ResolutionBudget.Maximum(tier,1_280,720,true));
            float expected=Mathf.Max(.5f,Mathf.Sqrt(pixels/(3_456f*2_234f)));
            Assert.AreEqual(expected,ResolutionBudget.Maximum(tier,3_456,2_234,true),.0001f);
            var b=new ResolutionBudget();
            b.Reset(ResolutionBudget.Maximum(tier,7_680,4_320,true));
            Assert.Zero(Feed(ref b,300,.04f,60));
            Assert.AreEqual(.5f,b.Scale);
        }
    }
}
