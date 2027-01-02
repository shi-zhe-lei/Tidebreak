using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class TouchDriveChecks
    {
        const int W=1_260,H=900;
        readonly TouchLayout pad=new TouchLayout(W,H);
        readonly Vector2 helm=new Vector2(340,580);
        TouchDrive drive;

        [SetUp]
        public void StartRace() => drive=new TouchDrive();

        // Only contacts still down are reported, even on release frames.
        Controls Frame(params (int id,Vector2 at,bool began)[] fingers)
        {
            drive.Begin(W,H);
            foreach(var finger in fingers) drive.Finger(finger.id,finger.at,finger.began);
            var input=default(Controls);
            drive.Apply(ref input);
            return input;
        }

        static void Pedal(Controls c,bool throttle,bool boost,bool brake=false)
        {
            Assert.AreEqual(throttle,c.Throttle,"Forward");
            Assert.AreEqual(boost,c.Boost,"Boost");
            Assert.AreEqual(brake,c.Brake,"Brake");
        }

        // Logical Y grows down the canvas. Positive levels represent the upper (boost) end.
        Vector2 Stop(float level)=>pad.Pedal-Vector2.up*(level*pad.Travel);

        [TestCase(98)]
        [TestCase(70)]
        public void TouchControlsHaveSeparateOwnersAndRejectSidewaysJumpDrift(float tap)
        {
            var layout=new TouchLayout(W,H,tap);
            Controls Step(Vector2 at,bool press,bool camera=false)
            {
                drive.Begin(W,H,tap:tap);
                drive.Finger(2,layout.Pedal-Vector2.up*layout.Travel,press);
                drive.Finger(3,at,press);
                if(camera) drive.Finger(4,layout.Camera,true);
                var input=default(Controls);
                drive.Apply(ref input);
                return input;
            }
            Assert.IsTrue(Step(helm,true).Boost);
            var corner=helm+new Vector2(260,-layout.JumpTravel);
            var turn=Step(corner,false,true);
            Assert.IsTrue(turn.Boost && turn.Steer==1 && !turn.Jump);
            Assert.IsTrue(drive.Camera && !drive.Pause);
            var leap=Step(corner-Vector2.up*40,false);
            Assert.IsTrue(leap.Boost && leap.Steer==1 && leap.Jump);
            Assert.IsFalse(drive.Camera);
            Assert.IsFalse(Step(corner-Vector2.up*60,false).Jump);

            drive.Begin(W,H,tap:tap==98?70:98);
            drive.Finger(2,layout.Pedal,false);
            drive.Finger(3,helm,false);
            var idle=default(Controls);
            drive.Apply(ref idle);
            Assert.AreEqual(default(Controls),idle);
        }

        [TestCase(1_260,900,98)]
        [TestCase(2_120,900,98)]
        [TestCase(1_260,1_000,70)]
        [TestCase(700,1_244,98)]
        [TestCase(826,1_000,70)]
        public void PhoneAndTabletControlsLeaveRoomForGaugeAndRearTraffic(int width,int height,float tap)
        {
            var layout=new TouchLayout(width,height,tap);
            bool tall=height>width;
            float radius=layout.PedalRadius;
            float top=layout.Pedal.y-layout.Travel-radius;
            Assert.Greater(top,layout.GaugeY+43);
            Assert.LessOrEqual(layout.Pedal.y+layout.Travel+radius,height-20);
            Assert.Greater(layout.Pedal.x-radius,width-225);
            Assert.IsTrue(layout.OnPedal(layout.Pedal+Vector2.right*radius));
            Assert.IsTrue(layout.OnPause(layout.Pause+Vector2.right*tap*.47f));
            Assert.IsTrue(layout.OnCamera(layout.Camera-Vector2.right*tap*.47f));
            Assert.IsFalse(layout.OnCamera(layout.Pause));
            Assert.IsTrue(layout.NearPause(layout.Camera));
            Assert.Less(layout.ClockEnd,layout.Camera.x-tap*.5f);
            Assert.Greater(layout.Camera.y-tap*.5f,0);
            float rear=TouchLayout.RearY(height,tall,tap);
            if(tall)
            {
                Assert.Less(rear+22,top);
                Assert.Greater(rear-22,layout.GaugeY+40);
            }
            else Assert.Less(rear+22,height-179);
        }

        [TestCase(1,true,true,false)]
        [TestCase(0,true,false,false)]
        [TestCase(-1,false,false,true)]
        public void PressingEachDetentDirectlySelectsItsMode(int level,bool throttle,bool boost,bool brake)
        {
            var start=Stop(level);
            Pedal(Frame((11,start,true)),throttle,boost,brake);
            for(int i=0;i<120;i++)
            {
                var held=Frame((11,start,false));
                Pedal(held,throttle,boost,brake);
                Assert.IsFalse(held.Jump);
            }
            Pedal(Frame(),false,false);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void DriveAndBrakeUseDistinctEngageAndReturnThresholds(int side)
        {
            Controls Drag(float fraction)=>Frame((7,Stop(side*fraction),false));
            Pedal(Frame((7,pad.Pedal,true)),true,false);
            Pedal(Drag(.59f),true,false);
            Pedal(Drag(.61f),side>0,side>0,side<0);
            Pedal(Drag(.59f),side>0,side>0,side<0);
            Pedal(Drag(.31f),side>0,side>0,side<0);
            Pedal(Drag(.29f),true,false);
            Pedal(Drag(.31f),true,false);
            Pedal(Drag(1),side>0,side>0,side<0);
            Pedal(Drag(0),true,false);
            Pedal(Drag(-1),side<0,side<0,side>0);
            Pedal(Frame(),false,false);
        }

        [Test]
        public void ASecondFingerCannotStealThePedalOrInheritItOnRelease()
        {
            Pedal(Frame((31,pad.Pedal,true)),true,false);
            Pedal(Frame((9,Stop(-1),true),(31,Stop(1),false)),true,true);
            Pedal(Frame((9,Stop(1),false),(31,pad.Pedal,false)),true,false);
            Pedal(Frame((9,Stop(1),false)),false,false);
            Pedal(Frame((9,pad.Pedal,false)),false,false);
            Pedal(Frame((34,pad.Pedal,true),(9,Stop(1),false)),true,false);
        }

        [Test]
        public void OnlyANewPressCanReplaceAnOwnerLostInTheSameFrame()
        {
            Pedal(Frame((7,Stop(1),true)),true,true);
            Pedal(Frame((9,Stop(-1),true)),false,false,true);
            Pedal(Frame((9,pad.Pedal,false)),true,false);
            Pedal(Frame(),false,false);
            Pedal(Frame((9,Stop(1),false)),false,false);
        }

        [Test]
        public void LeavingTheRailCannotJumpSteerOrRecaptureWithoutANewPress()
        {
            Pedal(Frame((5,pad.Pedal,true)),true,false);
            var outside=Stop(1)+Vector2.left*(pad.PedalRadius+41);
            var cancelled=Frame((5,outside,false));
            Pedal(cancelled,false,false);
            Assert.IsFalse(cancelled.Jump);
            Assert.AreEqual(0,cancelled.Steer);
            var moved=Frame((5,helm,false));
            Assert.AreEqual(0,moved.Steer);
            Assert.IsFalse(moved.Jump);
            Pedal(Frame((5,pad.Pedal,false)),false,false);
        }

        [Test]
        public void ANewPressMayReuseThePedalFingerIdForSteering()
        {
            Pedal(Frame((7,Stop(1),true)),true,true);
            Pedal(Frame((7,helm,true)),false,false);
            var moved=Frame((7,helm+Vector2.right*100,false));
            Assert.AreEqual(1,moved.Steer);
            Pedal(moved,false,false);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void HorizontalDragHasADeadZoneAndProportionalSteering(int sign)
        {
            Controls Drag(float x)=>Frame((8,helm+Vector2.right*(sign*x),false));
            Assert.AreEqual(0,Frame((8,helm,true)).Steer);
            Assert.AreEqual(0,Drag(8).Steer);
            Assert.AreEqual(sign*.5f,Drag(48).Steer,.02f);
            Assert.AreEqual(sign,Drag(88).Steer);
            Assert.AreEqual(0,Drag(0).Steer);
            Assert.AreEqual(-sign,Drag(-88).Steer);
            Assert.AreEqual(-sign,Drag(-140).Steer);
            Assert.AreEqual(0,Drag(-52).Steer,"Excess motion shifts the anchor");
            Assert.AreEqual(0,Frame().Steer);
        }

        [Test]
        public void SteeringAndRepeatableJumpEdgesWorkWhileBoosting()
        {
            var active=Stop(1);
            var start=Frame((1,helm,true),(2,pad.Pedal,true));
            Pedal(start,true,false);
            Controls Swipe(float up)=>Frame((2,active,false),(1,helm+new Vector2(-88,-up),false));
            Assert.IsFalse(Swipe(63).Jump,"Vertical pedal travel must not trigger jump");
            var jump=Swipe(64);
            Pedal(jump,true,true);
            Assert.AreEqual(-1,jump.Steer);
            Assert.IsTrue(jump.Jump);
            Assert.IsFalse(Swipe(78).Jump);
            Assert.IsFalse(Swipe(33).Jump);
            Assert.IsFalse(Swipe(97).Jump,"Returning only 45 units cannot re-arm the swipe");
            Assert.IsFalse(Swipe(51).Jump);
            Assert.IsTrue(Swipe(115).Jump,"A 46-unit drop re-arms the upward swipe");
            var brake=Frame((1,helm+Vector2.right*88,false),(2,Stop(-1),false));
            Assert.AreEqual(1,brake.Steer);
            Assert.IsFalse(brake.Jump);
            Pedal(brake,false,false,true);
        }

        [Test]
        public void ThePauseIconCannotStartAHelmGesture()
        {
            var pause=new Vector2(W-69,72);
            Frame((1,pause,true));
            var moved=Frame((1,pause+new Vector2(-104,-66),false));
            Assert.IsFalse(moved.Jump);
            Assert.AreEqual(0,moved.Steer);
            Pedal(moved,false,false);
        }

        [Test]
        public void TouchDoesNotDiscardUnrelatedKeyboardAndGamepadCommands()
        {
            var input=new Controls {Steer=.42f,Jump=true,Boost=true};
            drive.Begin(W,H);
            drive.Finger(4,pad.Pedal,true);
            drive.Apply(ref input);
            Assert.AreEqual(.42f,input.Steer);
            Assert.IsTrue(input.Jump);
            Pedal(input,true,true);
            input=new Controls {Steer=-.74f,Throttle=true,Brake=true,Jump=true,Boost=true};
            drive.Begin(W,H);
            drive.Apply(ref input);
            Assert.AreEqual(-.74f,input.Steer);
            Assert.IsTrue(input.Brake && input.Jump);
            Pedal(input,true,true,true);
        }

        [Test]
        public void ResetAndRotationMustNotTurnAHeldFingerIntoANewPress()
        {
            Pedal(Frame((12,pad.Pedal,true),(3,helm,true)),true,false);
            drive.Reset();
            var held=Frame((12,Stop(1),false),(3,helm+new Vector2(100,-100),false));
            Pedal(held,false,false);
            Assert.AreEqual(0,held.Steer);
            Assert.IsFalse(held.Jump);
            Pedal(Frame((14,pad.Pedal,true)),true,false);
            var portrait=new TouchLayout(700,1_244);
            drive.Begin(700,1_244);
            drive.Finger(14,portrait.Pedal,false);
            var input=default(Controls);
            drive.Apply(ref input);
            Pedal(input,false,false);
            drive.Begin(700,1_244);
            drive.Finger(18,portrait.Pedal-Vector2.up*portrait.Travel,true);
            drive.Apply(ref input);
            Pedal(input,true,true);
        }

        [TestCase(1_260,900)]
        [TestCase(1_440,900)]
        [TestCase(2_200,900)]
        [TestCase(1_260,1_260)]
        [TestCase(700,1_000)]
        [TestCase(700,1_244)]
        [TestCase(830,1_000)]
        [TestCase(950,1_000)]
        public void TheWholeRailLeavesRoomForTheDashboardAndRearBearings(int w,int h)
        {
            var layout=new TouchLayout(w,h);
            bool tall=h>w;
            float r=layout.PedalRadius,half=r+layout.Travel;
            var pedal=new Rect(layout.Pedal.x-r,layout.Pedal.y-half,2*r,2*half);
            var rear=new Rect(tall?12:300,h-(tall?323:189)-21,w-(tall?24:600),44);
            float by=TouchLayout.SpeedY(h,tall);
            Assert.AreEqual(h-(tall?388:395),by);
            var instruments=new Rect(w-348,by-104,335,146);
            Assert.IsTrue(pedal.xMin>=0 && pedal.yMin>=0 && pedal.xMax<=w && pedal.yMax<=h);
            Assert.IsFalse(pedal.Overlaps(rear),"Rear bearings");
            Assert.IsFalse(pedal.Overlaps(instruments),"Speed and energy");
            Assert.IsFalse(pedal.Overlaps(Deck.VenueBounds(w,h,true)),"Venue prompt");
            Assert.IsFalse(pedal.Overlaps(new Rect(18,157,240,313)),"Telemetry");
            if(!tall) Assert.IsFalse(pedal.Overlaps(new Rect(20,h-370,210,182)),"Route map");
        }
    }
}
