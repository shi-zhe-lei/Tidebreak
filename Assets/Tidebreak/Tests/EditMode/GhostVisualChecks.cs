using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class GhostVisualChecks
    {
        static Replay Line()
        {
            var tape=new Replay();
            tape.Record(new Pilot(0,0));
            tape.Record(new Pilot(0,0){S=8,X=2,H=1,Steer=.5f});
            return tape;
        }

        [TestCase(Mode.TimeTrial,true)]
        [TestCase(Mode.Sprint,true)]
        [TestCase(Mode.Cup,true)]
        [TestCase(Mode.Story,false)]
        [TestCase(Mode.Versus,false)]
        [TestCase(Mode.Relay,false)]
        public void OnlyLiveSoloEventsCanShowRecordedPoses(Mode mode,bool allowed)
        {
            var race=new Race(new Course(1),mode);
            var tape=Line();
            Assert.IsFalse(Flotilla.TryGhostPose(race,0,null,0,out _));
            Assert.IsFalse(Flotilla.TryGhostPose(race,.01f,tape,0,out _));
            Assert.AreEqual(allowed,Flotilla.TryGhostPose(race,0,tape,.005f,out var point));
            if(allowed) Assert.AreEqual(.4f,point.x,.0001f);
            Assert.IsFalse(Flotilla.TryGhostPose(race,0,tape,tape.Finish,out _));
            race.Me.Finish=.05f;
            Assert.IsFalse(Flotilla.TryGhostPose(race,0,tape,0,out _));
            Assert.Zero(race.Ticks);
        }

        static float Fade(Vector3 point,float gap=float.PositiveInfinity)=>
            Flotilla.GhostVisibility(point,Vector3.zero,Vector3.forward,540,Vector3.forward*18,gap*gap);

        [Test]
        public void GhostCannotCoverTheChaseCameraOrARealHull()
        {
            Assert.Zero(Fade(Vector3.back*15));
            Assert.Zero(Fade(new Vector3(11,0,4)));
            Assert.Zero(Fade(Vector3.forward*9));
            Assert.Zero(Fade(Vector3.forward*19));
            Assert.Zero(Fade(Vector3.forward*50,2));
            Assert.AreEqual(1,Fade(Vector3.forward*50));
            Assert.AreEqual(1,Fade(new Vector3(12,0,18)));
            Assert.That(Fade(Vector3.forward*25),Is.EqualTo(.5f).Within(.0001f));
            Assert.That(Fade(Vector3.forward*50,5.4f),Is.EqualTo(.5f).Within(.0001f));
            Assert.That(Fade(Vector3.forward*500),Is.InRange(.01f,.99f));
            Assert.Zero(Fade(Vector3.forward*540));
        }

        [Test]
        public void BowCameraStillProtectsAnInvisiblePlayerAtTheLapSeam()
        {
            var course=new Course(2);
            var me=course.Frame(course.Length-1);
            var ghost=course.Frame(1);
            var eye=me.Pos+me.Forward*1.9f+Vector3.up;
            Assert.Zero(Flotilla.GhostVisibility(ghost.Pos,eye,me.Forward,690,me.Pos,float.PositiveInfinity));
            Assert.Zero(Flotilla.GhostVisibility(ghost.Pos,me.Pos-me.Forward*15,me.Forward,690,me.Pos,float.PositiveInfinity));
        }

        [Test]
        public void MemoryMaterialExposesTheIndependentOpacityControl()
        {
            var memory=Geo.Material("Ghost");
            try
            {
                Assert.AreEqual("Tidebreak/Memory",memory.shader.name);
                Assert.IsTrue(memory.HasProperty("_GhostFade"));
                Assert.That(memory.renderQueue,Is.GreaterThanOrEqualTo(3_000));
            }
            finally { Object.DestroyImmediate(memory); }
        }
    }
}
