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
            int[] firstTier={1,portable?3:2,2,1,1,2,1,portable?2:1,2,2,1,1,portable?0:Preferences.Presets};
            Assert.AreEqual(61,(int)Effect.Count);
            for(int tier=0;tier<Preferences.Presets;tier++)
                Assert.IsFalse(Preferences.DefaultEffect(Effect.FrameGeneration,tier,web,mac));
            Assert.AreEqual(5,Preferences.Presets);
            Assert.AreEqual(13,firstTier.Length);
            for(int quality=0;quality<Preferences.Presets;quality++)
                for(int i=0;i<firstTier.Length;i++)
                    Assert.AreEqual(quality>=firstTier[i],Preferences.DefaultEffect((Effect)i,quality,web,mac),
                        $"Tier {quality} / {(Effect)i}");
        }

        [Test]
        public void EachOverrideChangesOnlyItsOwnValueAndSurvivesPresetChanges()
        {
            var p=new Preferences { Quality=2 };
            var expected=new bool[(int)Effect.Count];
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
            for(int quality=0;quality<Preferences.Presets;quality++)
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
        public void SixtyRowProfileKeepsPinnedUpscalerAndWeatherAfterRowsMove()
        {
            Assert.AreEqual(13,(int)Effect.Upscale);
            Assert.AreEqual(59,(int)Effect.Sharpen);
            Assert.AreEqual(60,(int)Effect.FrameGeneration);
            Assert.AreEqual(7,Preferences.MaxLevel(Effect.Upscale));
            Assert.AreEqual(1,Preferences.MaxLevel(Effect.FrameGeneration));
            var old=new Preferences {Quality=4,GraphicsLevels=new int[60]};
            old.GraphicsLevels[10]=1; // Sky, explicitly off
            old.GraphicsLevels[11]=8; // Weather, thunder
            old.GraphicsLevels[13]=6; // DLAA
            old.GraphicsLevels[59]=4; // Sharpen
            var p=JsonUtility.FromJson<Preferences>(JsonUtility.ToJson(old));
            p.ValidateGraphics();
            Assert.AreEqual(61,p.GraphicsLevels.Length);
            Assert.IsFalse(p.Enabled(Effect.Sky));
            Assert.AreEqual(7,p.Level(Effect.Weather));
            Assert.AreEqual(5,p.Level(Effect.Upscale));
            Assert.AreEqual(3,p.Level(Effect.Sharpen));
            Assert.IsFalse(p.Pinned(Effect.FrameGeneration));
            Assert.IsFalse(p.Enabled(Effect.FrameGeneration));
            p.ChangeEffect(13,1);
            p.ChangeEffect(60,1);
            var saved=JsonUtility.FromJson<Preferences>(JsonUtility.ToJson(p));
            saved.ValidateGraphics();
            Assert.AreEqual(6,saved.Level(Effect.Upscale));
            Assert.IsTrue(saved.Enabled(Effect.FrameGeneration));
            saved.ChangeEffect(13,1);
            saved=JsonUtility.FromJson<Preferences>(JsonUtility.ToJson(saved));
            saved.ValidateGraphics();
            Assert.AreEqual(7,saved.Level(Effect.Upscale));
            Assert.AreEqual(8,saved.GraphicsLevels[13]);
            Assert.IsTrue(saved.Enabled(Effect.FrameGeneration));
            saved.ChangeEffect(13,1);
            Assert.AreEqual(0,saved.Level(Effect.Upscale));
            Assert.IsTrue(saved.Enabled(Effect.FrameGeneration));
            saved.ChangeEffect((int)Effect.Count);
            Assert.IsFalse(saved.Pinned(Effect.FrameGeneration));
            Assert.AreEqual(0,saved.Level(Effect.FrameGeneration));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void AppleSettingsHaveDistinctHelpAndDeviceRequirements(int language)
        {
            var options=new Preferences {Language=language};
            var deck=new Deck((Canvas2D)null,options);
            var baseline=deck.Explain(Effect.Upscale,false);
            options.GraphicsLevels[(int)Effect.Upscale]=7;
            string upscale=deck.Explain(Effect.Upscale,false);
            Assert.AreNotEqual(baseline,upscale);
            StringAssert.Contains(language==0?"MetalFX 空间超分":"MetalFX Spatial Upscaling",upscale);
            StringAssert.Contains("macOS 13",deck.Explain(Effect.Upscale,true));
            StringAssert.Contains("SSAA",deck.Explain(Effect.Upscale,true));
            options.GraphicsLevels[(int)Effect.Upscale]=8;
            string temporal=deck.Explain(Effect.Upscale,false);
            Assert.AreNotEqual(upscale,temporal);
            StringAssert.Contains(language==0?"MetalFX 时域超分":"MetalFX Temporal Upscaling",temporal);
            StringAssert.Contains(language==0?"插帧":"frame generation",deck.Explain(Effect.Upscale,true));
            StringAssert.Contains("macOS 13",deck.Explain(Effect.Upscale,true));
            string tip=deck.Explain(Effect.FrameGeneration,true);
            StringAssert.Contains("macOS 26",tip);
            StringAssert.Contains(language==0?"一帧":"one frame",tip);
        }

        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        public void SpatialKeepsIndependentAaAndTemporalSuspendsItWithoutClearingPins(int aa)
        {
            var p=new Preferences();
            p.GraphicsLevels[(int)Effect.Antialias]=aa+1;
            p.GraphicsLevels[(int)Effect.Upscale]=7;
            int effective=aa==6 && !SystemInfo.supportsMotionVectors?4:aa;
            Assert.AreEqual(effective,GraphicsSupport.Anti(p,p.Level(Effect.Upscale)));
            Assert.AreEqual(aa==7?1f:2f/3,GraphicsSupport.Scale(p,1_920,1_080,6,aa,true),.00001f);
            p.ChangeEffect((int)Effect.Upscale,1);
            Assert.AreEqual(7,p.Level(Effect.Upscale));
            Assert.Zero(GraphicsSupport.Anti(p,p.Level(Effect.Upscale)));
            Assert.AreEqual(2f/3,GraphicsSupport.Scale(p,1_920,1_080,7,0,true),.00001f);
            Assert.AreEqual(aa,p.Level(Effect.Antialias));
            p.ChangeEffect((int)Effect.Upscale,-1);
            Assert.AreEqual(effective,GraphicsSupport.Anti(p,p.Level(Effect.Upscale)));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void GenerationHeaderSeparatesMeasuredRatesAndDoesNotInventOutput(int language)
        {
            var deck=new Deck((Canvas2D)null,new Preferences{Language=language});
            var rates=deck.FrameRates(103,62,true,false);
            StringAssert.Contains(language==0?"基础":"BASE",rates.primary);
            StringAssert.Contains("62 FPS",rates.primary);
            StringAssert.Contains(language==0?"提交":"SUBMIT",rates.secondary);
            StringAssert.Contains("103 FPS",rates.secondary);
            var early=deck.FrameRates(0,0,true,false);
            StringAssert.Contains("-- FPS",early.primary);
            StringAssert.Contains("-- FPS",early.secondary);
            var waiting=deck.FrameRates(47,0,false,true);
            Assert.AreEqual("47 FPS",waiting.primary);
            StringAssert.Contains(language==0?"等待":"WAITING",waiting.secondary);
            var unavailable=deck.FrameRates(55,0,false,false);
            Assert.AreEqual("55 FPS",unavailable.primary);
            StringAssert.Contains(language==0?"不可用":"UNAVAILABLE",unavailable.secondary);
        }

        [Test]
        public void EveryEffectVisitsAllLevelsAndWrapsInBothDirections()
        {
            var p=new Preferences { Quality=2 };
            for(int i=0;i<(int)Effect.Count;i++)
            {
                var e=(Effect)i;
                int top=Preferences.MaxLevel(e);
                Assert.That(top,Is.InRange(1,16),e.ToString());
                int start=p.Level(e);
                for(int step=1;step<=top+1;step++)
                {
                    p.ChangeEffect(i,1);
                    Assert.IsTrue(p.Pinned(e));
                    Assert.AreEqual((start+step)%(top+1),p.Level(e),e.ToString());
                }
                p.ChangeEffect(i,-1);
                Assert.AreEqual((start+top)%(top+1),p.Level(e));
                p.ChangeEffect(i,1);
                Assert.AreEqual(start,p.Level(e));
            }
            var saved=JsonUtility.FromJson<Preferences>(JsonUtility.ToJson(p));
            saved.ValidateGraphics();
            CollectionAssert.AreEqual(p.GraphicsLevels,saved.GraphicsLevels);
            saved.ChangeEffect((int)Effect.Count);
            for(int i=0;i<(int)Effect.Count;i++) Assert.IsFalse(saved.Pinned((Effect)i));
        }

        [Test]
        public void OldThirteenBitProfilesAndShorterArraysCannotAliasNewControls()
        {
            var p=new Preferences { GraphicsOverrides=-1,GraphicsValues=0x1555,GraphicsLevels=null };
            p.ValidateGraphics();
            Assert.AreEqual(8_191,p.GraphicsOverrides);
            for(int i=0;i<(int)Effect.Count;i++)
            {
                Assert.AreEqual(i<13,p.Pinned((Effect)i));
                if(i<13) Assert.AreEqual((i&1)==0,p.Enabled((Effect)i));
            }
            p.GraphicsLevels=new[]{1,-2,35};
            p.ValidateGraphics();
            Assert.AreEqual((int)Effect.Count,p.GraphicsLevels.Length);
            Assert.AreEqual(0,p.Level(Effect.Light));
            Assert.AreEqual(0,p.GraphicsLevels[1]);
            Assert.AreEqual(0,p.GraphicsLevels[2]);
            p.ChangeEffect((int)Effect.Sharpen,1);
            Assert.AreEqual(8_191,p.GraphicsOverrides);
            Assert.AreEqual(0x1555,p.GraphicsValues);
        }

        [Test]
        public void GroupsPartitionAllControlsAndIncludeTheSharedResetRow()
        {
            var deck=new Deck((Canvas2D)null,new Preferences());
            var seen=new bool[(int)Effect.Count];
            Assert.AreEqual(7,Deck.Categories.Length);
            var display=Deck.Categories[0];
            Assert.AreEqual(9,display.Length);
            Assert.AreEqual(Effect.FrameGeneration,display[display.Length-1]);
            CollectionAssert.Contains(Deck.Categories[5],Effect.Sky);
            CollectionAssert.Contains(Deck.Categories[5],Effect.Weather);
            for(int group=0;group<Deck.Categories.Length;group++)
            {
                deck.SelectGroup(group);
                Assert.AreEqual(group,deck.Group);
                var rows=Deck.Categories[group];
                Assert.That(rows.Length,Is.InRange(1,10));
                foreach(var effect in rows)
                {
                    int i=(int)effect;
                    Assert.AreEqual(i,deck.Row);
                    Assert.IsFalse(seen[i],effect.ToString());
                    seen[i]=true;
                    deck.MoveChoice(1);
                }
                Assert.AreEqual((int)Effect.Count,deck.Row);
                deck.MoveChoice(1);
                Assert.AreEqual((int)rows[0],deck.Row);
                deck.MoveChoice(-1);
                Assert.AreEqual((int)Effect.Count,deck.Row);
                deck.MoveChoice(-1);
                Assert.AreEqual((int)rows[rows.Length-1],deck.Row);
            }
            CollectionAssert.DoesNotContain(seen,false);
            deck.SelectGroup(-1);
            Assert.AreEqual(6,deck.Group);
            deck.SelectGroup(7);
            Assert.AreEqual(0,deck.Group);
        }

        [Test]
        public void ManualScaleAndAdaptiveGoalRespectTheScreenCap()
        {
            var p=new Preferences { Quality=4,Refresh=90,Limit=Preferences.FollowScreen };
            p.GraphicsLevels[(int)Effect.Target]=6;
            Assert.AreEqual(90,p.BudgetGoal());
            p.GraphicsLevels[(int)Effect.Target]=2;
            Assert.AreEqual(30,p.BudgetGoal());
            p.GraphicsLevels[(int)Effect.Scale]=4;
            Assert.AreEqual(.75f,GraphicsSupport.Scale(p,1_920,1_080,0,0,false));
            Assert.AreEqual(1f,GraphicsSupport.Scale(p,1_920,1_080,5,0,false));
            Assert.AreEqual(1.5f,GraphicsSupport.Scale(p,1_920,1_080,0,7,false));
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
        [TestCase(4,1.25f,4_500_000)]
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
