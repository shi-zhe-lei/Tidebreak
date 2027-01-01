using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    /// <summary>Weather is sampled from the race clock and never needs a renderer, process RNG or disk.</summary>
    public class AtmosphereChecks
    {
        [TestCase(-1)]
        [TestCase(9)]
        public void DisabledAndUnknownWeatherAreInert(int selector)
        {
            var front=Atmosphere.Sample(selector,0,7,true);
            Assert.AreEqual(Vector4.zero,front.Climate);
            Assert.Zero(front.Wind);
            Assert.Zero(front.Aurora);
        }

        [Test]
        public void PinnedFrontIsIndependentOfRaceDurationAndVenue()
        {
            for(int selector=1;selector<=8;selector++)
            {
                var first=Atmosphere.Sample(selector,0,0,false);
                var next=Atmosphere.Sample(selector,5,3_011,false);
                Assert.AreEqual(first.Climate,next.Climate);
                Assert.AreEqual(first.Wind,next.Wind);
                Assert.AreEqual(first.Aurora,next.Aurora);
                Assert.That(first.Wind,Is.InRange(.01f,1f));
            }
        }

        [Test]
        public void RainFogWindAndAuroraHaveDistinctProfiles()
        {
            var clear=Atmosphere.Sample(1,2,1,false);
            var grey=Atmosphere.Sample(2,2,1,false);
            var fine=Atmosphere.Sample(3,2,1,false);
            var heavy=Atmosphere.Sample(4,2,1,false);
            var fog=Atmosphere.Sample(5,2,1,false);
            var storm=Atmosphere.Sample(7,2,1,false);
            var polar=Atmosphere.Sample(8,2,1,false);
            Assert.Greater(grey.Climate.x,clear.Climate.x);
            Assert.Zero(grey.Climate.y);
            Assert.Greater(fine.Climate.y,0);
            Assert.Greater(heavy.Climate.y,fine.Climate.y);
            Assert.Greater(storm.Climate.y,heavy.Climate.y);
            Assert.Greater(storm.Wind,heavy.Wind);
            Assert.Greater(fog.Climate.z,storm.Climate.z);
            Assert.Zero(fog.Climate.y);
            Assert.AreEqual(1f,polar.Aurora);
            Assert.Zero(polar.Climate.y);
        }

        [TestCase(0,1)]
        [TestCase(1,1)]
        [TestCase(2,8)]
        [TestCase(3,5)]
        [TestCase(4,3)]
        [TestCase(5,2)]
        public void AutomaticCycleStartsOnVenueFrontAndCrossfadesContinuously(int scene,int start)
        {
            var beginning=Atmosphere.Sample(0,scene,0,false);
            Assert.AreEqual(Atmosphere.Sample(start,scene,0,false).Climate,beginning.Climate);
            Assert.AreEqual(1f,Atmosphere.Direction(scene).magnitude,.00001f);
            Assert.AreEqual(beginning.Climate,Atmosphere.Sample(0,scene,180,false).Climate);
            for(int boundary=45;boundary<=180;boundary+=45)
            {
                var before=Atmosphere.Sample(0,scene,boundary-.01f,false);
                var after=Atmosphere.Sample(0,scene,boundary+.01f,false);
                Assert.Less(Vector4.Distance(before.Climate,after.Climate),.001f);
                Assert.AreEqual(before.Wind,after.Wind,.001f);
                Assert.AreEqual(before.Aurora,after.Aurora,.001f);
            }
        }

        [TestCase(6)]
        [TestCase(7)]
        public void DisablingLightningRemovesOnlyThePulse(int selector)
        {
            var lit=Atmosphere.Sample(selector,0,7,true);
            var dim=Atmosphere.Sample(selector,0,7,false);
            Assert.Greater(lit.Climate.w,0);
            Assert.Zero(dim.Climate.w);
            Assert.Zero(Atmosphere.Sample(selector,0,8,true).Climate.w);
            Assert.AreEqual(lit.Climate.y,dim.Climate.y);
            Assert.AreEqual(lit.Wind,dim.Wind);
            Assert.Zero(Atmosphere.Sample(4,0,7,true).Climate.w);
        }

        [Test]
        public void ProbeFacesLookOutwardWithOrthogonalAxes()
        {
            var dirs=new[] {Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            for(int i=0;i<dirs.Length;i++)
            {
                var rotation=HarbourProbe.FaceRotation(i);
                Assert.That(Vector3.Dot(rotation*Vector3.forward,dirs[i]),Is.EqualTo(1f).Within(.00001f));
                var up=i==2?Vector3.back:i==3?Vector3.forward:Vector3.up;
                Assert.That(Vector3.Dot(rotation*Vector3.up,up),Is.EqualTo(1f).Within(.00001f));
            }
        }

        [Test]
        public void ProbeTiersBoundMemoryAndUpdateOneFaceAtATime()
        {
            Assert.Zero(HarbourProbe.Size(0));
            Assert.Zero(HarbourProbe.Size(4));
            for(int i=1;i<=3;i++)
            {
                int size=HarbourProbe.Size(i);
                Assert.IsTrue(Mathf.IsPowerOfTwo(size));
                Assert.Greater(size,HarbourProbe.Size(i-1));
                Assert.That(HarbourProbe.Interval(i),Is.InRange(1f/30,.12f));
                if(i>1) Assert.Less(HarbourProbe.Interval(i),HarbourProbe.Interval(i-1));
            }
        }

        [Test]
        public void GeometricRainFitsTheDefaultMeshIndexFormat()
        {
            Assert.Zero(Atmosphere.DropCount(0));
            for(int tier=1;tier<=3;tier++)
            {
                Assert.Greater(Atmosphere.DropCount(tier),Atmosphere.DropCount(tier-1));
                Assert.Less(Atmosphere.DropCount(tier)*4,(int)ushort.MaxValue);
            }
        }
    }
}
