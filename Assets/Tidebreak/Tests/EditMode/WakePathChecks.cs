using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class WakePathChecks
    {
        static void Straight(WakePath path,float t)
        {
            path.Observe(t,new Vector3(13,0,72*t),Vector3.right,new Vector2(1-t,t),t);
        }

        [TestCase(24)]
        [TestCase(60)]
        [TestCase(165)]
        [TestCase(240)]
        public void FixedCadenceAndInterpolatedContactAreIndependentOfFrameRate(int fps)
        {
            var path=new WakePath();
            for(int frame=0;frame<=fps;frame++) Straight(path,frame/(float)fps);
            Assert.That(path.Count,Is.InRange(48,50));
            Assert.That(path.Head.Metres,Is.EqualTo(72f).Within(.01f));
            foreach(float age in new[]{0f,.007f,.3875f,1f})
            {
                Assert.IsTrue(path.TrySample(age,out var sample));
                float t=1-age;
                Assert.That(sample.Time,Is.EqualTo(t).Within(.0001f));
                Assert.That(sample.Center.x,Is.EqualTo(13f).Within(.001f));
                Assert.That(sample.Center.z,Is.EqualTo(72*t).Within(.01f));
                Assert.That(sample.Metres,Is.EqualTo(72*t).Within(.01f));
                Assert.That(sample.Contact.x,Is.EqualTo(1-t).Within(.001f));
                Assert.That(sample.Contact.y,Is.EqualTo(t).Within(.001f));
                Assert.That(sample.Drive,Is.EqualTo(t).Within(.001f));
            }
        }

        [Test]
        public void APartialTickRemainsVisibleWithoutDuplicatingPausedFrames()
        {
            var path=new WakePath();
            Straight(path,0);
            float head=WakePath.Step*1.5f;
            for(int i=0;i<90;i++) Straight(path,head);
            Assert.AreEqual(2,path.Count);
            Assert.AreEqual(head,path.Head.Time);
            float age=WakePath.Step*.25f;
            Assert.IsTrue(path.TrySample(age,out var sample));
            Assert.That(sample.Center.z,Is.EqualTo(72*(head-age)).Within(.001f));
            Assert.IsFalse(path.TrySample(-age,out _));
        }

        [Test]
        public void TurningAndLiftingLeaveTheOldWaterContactInWorldSpace()
        {
            var path=new WakePath();
            for(int i=0;i<=24;i++) Straight(path,i*WakePath.Step);
            var stern=path.Head;
            for(int i=1;i<=12;i++)
                path.Observe(.5f+i*WakePath.Step,stern.Center+Vector3.right*i,-Vector3.forward,Vector2.zero,1);
            Assert.IsTrue(path.TrySample(0,out var lifted));
            Assert.AreEqual(Vector2.zero,lifted.Contact);
            Assert.AreEqual(-Vector3.forward,lifted.Across);
            Assert.IsTrue(path.TrySample(.5f,out var old));
            Assert.That(Vector3.Distance(new Vector3(13,0,18),old.Center),Is.LessThan(.01f));
            Assert.AreEqual(Vector3.right,old.Across);
            Assert.That(old.Contact.x,Is.EqualTo(.75f).Within(.001f));
            Assert.That(old.Contact.y,Is.EqualTo(.25f).Within(.001f));
        }

        [TestCase(.51f,0f)]
        [TestCase(.23f,0f)]
        [TestCase(.29f,110f)]
        public void SeekingOrTeleportingCannotBridgeDisconnectedWater(float time,float lateralJump)
        {
            var path=new WakePath();
            for(int i=0;i<=12;i++) Straight(path,i*WakePath.Step);
            Assert.Greater(path.Count,1);
            var center=path.Head.Center+Vector3.right*lateralJump;
            path.Observe(time,center,Vector3.right,Vector2.one,.8f);
            Assert.AreEqual(1,path.Count);
            Assert.AreEqual(center,path.Head.Center);
            Assert.IsFalse(path.TrySample(.1f,out _));
        }

        [Test]
        public void PausingDoesNotAppendAndWrappedHistoryCanBeCleared()
        {
            var path=new WakePath();
            Assert.IsFalse(path.TrySample(0,out _));
            path.Observe(0,Vector3.zero,Vector3.right,Vector2.one,.8f);
            Assert.AreEqual(1,path.Count);
            for(int i=1;i<=192;i++)
                path.Observe(i*WakePath.Step,Vector3.forward*i,Vector3.right,Vector2.one,.8f);
            Assert.AreEqual(64,path.Count);
            for(int i=0;i<120;i++)
                path.Observe(4,Vector3.forward*192,Vector3.right,Vector2.one,.8f);
            Assert.AreEqual(64,path.Count);
            Assert.IsTrue(path.TrySample(1,out var old));
            Assert.That(old.Center.z,Is.EqualTo(144f).Within(.01f));
            path.Clear();
            Assert.AreEqual(0,path.Count);
            Assert.IsFalse(path.TrySample(0,out _));
            Straight(path,0);
            Assert.AreEqual(1,path.Count);
            Assert.IsFalse(path.TrySample(WakePath.Step,out _));
        }
    }
}
