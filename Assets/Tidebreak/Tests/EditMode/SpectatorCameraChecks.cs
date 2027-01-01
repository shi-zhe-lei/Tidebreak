using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class SpectatorCameraChecks
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void RailAndJumpShotsKeepTheBoatInView(int id)
        {
            var course=new Course(id);
            var camera=new SpectatorCamera();
            var modes=new[]{0,2,3,4};
            for(int s=0;s<=course.Length;s+=379)
            for(int j=0;j<2;j++)
            foreach(int mode in modes)
            {
                float shore=(course.Width-1.22f)*(j==0?-1:1);
                float jump=j==0?0:7.5f;
                float aspect=j==0?16f/9:.36f;
                var frame=course.Frame(s,shore);
                var hull=frame.Pos+Vector3.up*(.64f+jump);
                camera.Reset();
                var pose=camera.Follow(course,5,mode,false,hull,s,shore,jump,aspect,s*.01f,1/60f,false,null);
                Assert.Greater(pose.Eye.y,course.Wave(pose.Eye,s*.01f)+1);
                var toHull=Quaternion.Inverse(pose.Rotation)*(hull-pose.Eye);
                Assert.Greater(toHull.z,5);
                float half=toHull.z*Mathf.Tan(pose.Fov*Mathf.Deg2Rad*.5f);
                Assert.Less(Mathf.Abs(toHull.x),half*aspect);
                Assert.Less(Mathf.Abs(toHull.y),half);
                Assert.IsTrue(pose.Fov>0 && pose.Fov<=110);
            }
        }

        [Test]
        public void CockpitFollowsTheCorrectSeatWithoutChangingItsRollOrVelocity()
        {
            var pilot=new Pilot(4,2){Rolling=true,Steer=.95f,H=5,Vy=11};
            var frame=new Course(2).Frame(2_630,pilot.X);
            var hull=frame.Pos+Vector3.up*5;
            var normal=SpectatorCamera.Cockpit(frame,pilot,hull,1.7f,false,out var attitude);
            var still=SpectatorCamera.Cockpit(frame,pilot,hull,.46f,true,out _);
            var relative=Quaternion.Inverse(attitude)*(normal.Eye-hull);
            Assert.AreEqual(1.337f,relative.y,.002f);
            Assert.AreEqual(-.274f,relative.z,.002f);
            Assert.Greater(still.Fov,normal.Fov);
            Assert.Greater((still.Rotation*Vector3.up).y,(normal.Rotation*Vector3.up).y);
            Assert.IsTrue(pilot.Rolling);
            Assert.AreEqual(11,pilot.Vy);
        }

        [Test]
        public void ClearLowObstructionsAndDuckUnderTheRoof()
        {
            var camera=new SpectatorCamera();
            var course=new Course(0);
            var hull=course.Frame(80).Pos+Vector3.up;
            var low=camera.Follow(course,0,2,false,hull,80,0,0,1.8f,0,.01f,false,
                (eye,focus,id)=>eye.y<3);
            Assert.Greater(low.Eye.y,3);
            var roof=camera.Follow(course,1,3,false,hull,80,0,0,1.8f,0,.01f,false,
                (eye,focus,id)=>eye.y>11);
            Assert.Less(roof.Eye.y,11);
            Assert.Greater(roof.Eye.y,1);
        }

        [Test]
        public void SwitchingTargetsCutsWithoutFlyingAcrossTheCourse()
        {
            var camera=new SpectatorCamera();
            var course=new Course(1);
            var start=course.Frame(0).Pos+Vector3.up;
            var first=camera.Follow(course,0,0,false,start,0,0,0,1.7f,0,.016f,false,null);
            var blend=camera.Follow(course,0,2,false,start,0,0,0,1.7f,0,.016f,false,null);
            Assert.Less(Vector3.Distance(first.Eye,blend.Eye),3);
            var target=course.Frame(2_160).Pos+Vector3.up;
            var changed=camera.Follow(course,5,3,false,target,2_160,0,0,1.7f,0,.016f,false,null);
            Assert.Less(Vector3.Distance(target,changed.Eye),23);
            Assert.Greater(changed.Eye.y,14);
        }

        [Test]
        public void DirectorUsesRaceTimeAndLimitsMotionOnRequest()
        {
            Assert.AreEqual(3,SpectatorCamera.Direct(0,3,false));
            Assert.AreEqual(0,SpectatorCamera.Direct(3,0,false));
            Assert.AreEqual(2,SpectatorCamera.Direct(11,0,false));
            Assert.AreEqual(3,SpectatorCamera.Direct(17,0,false));
            Assert.AreEqual(4,SpectatorCamera.Direct(22,0,false));
            for(int t=0;t<80;t++)
            {
                int mode=SpectatorCamera.Direct(t,0,true);
                Assert.IsTrue(mode==0 || mode==3);
            }
        }
    }
}
