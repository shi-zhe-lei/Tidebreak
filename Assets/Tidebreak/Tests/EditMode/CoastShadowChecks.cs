using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class CoastShadowChecks
    {
        static Preferences Film()
        {
            var p=new Preferences {Quality=4};
            p.ChangeEffect((int)Effect.Count);
            return p;
        }

        static void Set(Preferences p,Effect e,int level)=>p.GraphicsLevels[(int)e]=level+1;

        [Test]
        public void NearSplitsRemainUsefulWhenTheLastSliceIsExtended()
        {
            Assert.AreEqual(new Vector3(25,80,180),ShadowPlan.FourSplits(400)*400);
            for(int i=0;i<=Preferences.MaxLevel(Effect.Range);i++)
            {
                int metres=Preferences.ShadowMetres(i);
                var v=ShadowPlan.FourSplits(metres);
                Assert.IsTrue(v.x>0 && v.x<v.y && v.y<v.z && v.z<1);
                Assert.LessOrEqual(v.x*metres,25.001f);
            }
        }

        [Test]
        public void FallbackKeepsLiveShadowsAndDoesNotRewriteUserOptions()
        {
            var p=Film();
            Set(p,Effect.Shadows,3);Set(p,Effect.FarShadows,1);Set(p,Effect.Range,10);
            var plan=new ShadowPlan(p,false,2_048);
            Assert.AreEqual(2_048,plan.Map);
            Assert.AreEqual(600,plan.Range);
            Assert.AreEqual(0,plan.Size);
            Assert.IsFalse(plan.Mirror || plan.Cache);
            Assert.AreEqual(3,p.Level(Effect.Shadows));
            Assert.IsTrue(p.Enabled(Effect.FarShadows));
        }

        [Test]
        public void MirrorAndMainShareTheAtlasUntilTheLastConsumerStops()
        {
            var p=Film();
            foreach(var e in new[]{Effect.Shadows,Effect.Reflection,Effect.FarShadows,Effect.MirrorShadows,Effect.ShadowCache})
                Set(p,e,1);
            ShadowPlan Plan()=>new(p,true,4_096);
            Assert.IsTrue(Plan().Mirror && Plan().Cache && Plan().Far==1_000);
            Set(p,Effect.FarShadows,0);
            Assert.IsTrue(Plan().Mirror && Plan().Cache && Plan().Far==0);
            Set(p,Effect.Reflection,0);
            Assert.AreEqual(0,Plan().Size);
            Set(p,Effect.FarShadows,1);
            Assert.IsTrue(Plan().Size>0 && !Plan().Mirror);
            Set(p,Effect.ShadowCache,0);
            Assert.IsTrue(!Plan().Cache && Plan().Size>0 && Plan().Size<=1_024);
            Set(p,Effect.Shadows,0);
            Assert.IsTrue(Plan().Size==0 && Plan().Map==0 && !Plan().Blend);
        }

        [Test]
        public void SlotAddressesWrapAcrossNegativeCoordinates()
        {
            for(int x=-31;x<32;x++)
            {
                int mask=0;
                for(int i=0;i<4;i++) mask|=1<<CoastalShadows.Slot(x+i);
                Assert.AreEqual(15,mask);
                Assert.AreEqual(CoastalShadows.Slot(x),CoastalShadows.Slot(x+4));
            }
        }

        [Test]
        public void OffscreenDockStackMayStillCoverAPatchOfWater()
        {
            var sun=new Vector3(.16f,.154f,1).normalized;
            var side=Vector3.Cross(Vector3.up,sun).normalized;
            var up=Vector3.Cross(sun,side);
            var stack=new Bounds(sun*532,Vector3.one*6);
            Assert.IsTrue(CoastalShadows.Overlaps(stack,side,up,Vector2.zero,Vector2.one));
            stack.center+=side*50;
            Assert.IsFalse(CoastalShadows.Overlaps(stack,side,up,Vector2.zero,Vector2.one));
        }
    }
}
