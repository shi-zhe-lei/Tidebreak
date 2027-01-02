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

        Controls Buttons(float tap,bool tall,params (int id,Vector2 point,bool began)[] contacts)
        {
            int width=tall?700:W,height=tall?1_244:H;
            drive.Begin(width,height,tap:tap,classic:false);
            foreach(var contact in contacts) drive.Finger(contact.id,contact.point,contact.began);
            var input=default(Controls);
            drive.Apply(ref input);
            return input;
        }

        [TestCase(1_260,900,98)]
        [TestCase(2_120,900,98)]
        [TestCase(1_260,945,70)]
        [TestCase(700,1_244,98)]
        [TestCase(826,1_000,70)]
        public void AutoGasHasOnlyThreeRightTargetsAndNoHiddenManualThrottle(int w,int h,float tap)
        {
            var a=new TouchLayout(w,h,tap,autoGas:true);
            Assert.IsTrue(a.AutoGas && !a.Classic);
            Assert.IsTrue(a.OnWheel(a.Wheel) && !a.OnArrows(a.Wheel) && !a.OnPedal(a.Pedal));
            Assert.IsFalse(a.OnWheel(new Vector2(93,71)));
            Assert.IsFalse(a.OnWheel(new Vector2(w*.51f,h*.64f)));
            Assert.AreEqual(DriveKey.Boost,a.KeyAt(new TouchLayout(w,h,tap,false).Gas));
            Assert.AreEqual(DriveKey.Brake,a.KeyAt(a.Brake));
            Assert.AreEqual(DriveKey.Jump,a.KeyAt(a.Jump));
            Assert.Greater(a.BoostRadius,a.ActionRadius);
            Assert.That(a.Jump.x,Is.InRange(a.Brake.x,a.Boost.x));
            Assert.Greater(a.Jump.y-a.ActionRadius,a.RailBase+43);
            Assert.Less(a.Jump.y,a.Boost.y-a.BoostRadius);
            Assert.Greater(Vector2.Distance(a.Jump,a.Boost),a.BoostRadius+a.ActionRadius+6);
            Assert.Greater(a.Brake.x-a.ActionRadius,w*.5f+(tap+132)*.5f);
            Assert.Less(a.Boost.x+a.BoostRadius,w-12);
            for(int x=w-410;x<=w;x+=9)
                for(int y=h-410;y<=h;y+=9)
                {
                    var point=new Vector2(x,y);
                    var key=a.KeyAt(point);
                    if(key==DriveKey.Gas || key!=DriveKey.None && !a.NearKeys(point))
                        Assert.Fail($"Invalid automatic button at {point}: {key}");
                }
        }

        [TestCase(1_260,900,98)]
        [TestCase(1_260,945,70)]
        [TestCase(700,1_244,98)]
        public void AFreeLeftDragTrimsTheRudderFollowsFullLockAndNeverJumps(int w,int h,float tap)
        {
            var a=new TouchLayout(w,h,tap,false,true);
            var start=new Vector2(w*.37f,h*.58f);
            float range=a.SteerRange;
            Controls Drag(float dx,bool press=false)
            {
                drive.Begin(w,h,tap:tap,classic:false,autoGas:true);
                drive.Finger(1,start+new Vector2(dx,press?0:-210),press);
                var input=default(Controls);
                drive.Apply(ref input);
                Assert.IsTrue(input.Throttle && drive.Turning);
                Assert.IsFalse(input.Jump || input.Boost || drive.Jumping);
                return input;
            }
            Assert.AreEqual(0,Drag(0,true).Steer);
            Assert.AreEqual(start,drive.SteeringOrigin);
            Assert.AreEqual(0,Drag(range*.04f).Steer);
            Assert.That(Drag(range*.25f).Steer,Is.InRange(.08f,.23f));
            Assert.That(Drag(range*.5f).Steer,Is.InRange(.3f,.5f));
            Assert.AreEqual(1,Drag(range*2.4f).Steer,.001);
            Assert.AreEqual(start.x+range*1.4f,drive.SteeringOrigin.x,.001);
            Assert.That(Drag(range*2.34f).Steer,Is.InRange(.8f,.99f),"The first inward motion must reduce full lock.");
            Assert.AreEqual(0,Drag(range*1.4f).Steer,.001);
            Assert.AreEqual(-1,Drag(0).Steer,.001);
            drive.Begin(w,h,tap:tap,classic:false,autoGas:true);
            var released=default(Controls);
            drive.Apply(ref released);
            Assert.AreEqual(new Controls{Throttle=true},released);
            Assert.AreEqual(a.Wheel,drive.SteeringOrigin);
            Assert.IsFalse(drive.Turning);
        }

        [TestCase(1_260,900,98)]
        [TestCase(1_260,945,70)]
        [TestCase(700,1_244,98)]
        public void TheBoostRimCanSwipeUpToJumpAndStayUnderPower(int w,int h,float tap)
        {
            var a=new TouchLayout(w,h,tap,false,true);
            Controls Slide(Vector2 point,bool first=false)
            {
                drive.Begin(w,h,tap:tap,classic:false,autoGas:true);
                drive.Finger(1,first?a.Wheel:a.Wheel+Vector2.right*a.SteerRange,first);
                drive.Finger(2,point,first);
                var input=default(Controls);
                drive.Apply(ref input);
                return input;
            }
            var edge=a.Boost+Vector2.right*(a.BoostRadius*.71f);
            var lift=edge-Vector2.up*(a.JumpTravel+6);
            Assert.AreNotEqual(DriveKey.Jump,a.KeyAt(lift,true));
            Assert.AreEqual(new Controls{Throttle=true,Boost=true},Slide(edge,true));
            var held=new Controls{Throttle=true,Boost=true,Steer=1};
            var leap=held;
            leap.Jump=true;
            Assert.AreEqual(leap,Slide(lift));
            Assert.AreEqual(held,Slide(a.Boost-Vector2.up*(a.BoostRadius*.48f)));
            Assert.AreEqual(held,Slide(lift));
            Assert.AreEqual(held,Slide(a.Boost));
            Assert.AreEqual(leap,Slide(a.Jump));
            Assert.AreEqual(held,Slide(a.Jump));
            Assert.AreEqual(new Controls{Brake=true,Steer=1},Slide(a.Brake));
        }

        [Test]
        public void AutomaticThrottleYieldsToTheBrakePauseAndModeSwitches()
        {
            var a=new TouchLayout(W,H,98,false,true);
            Controls Read(bool held=false,bool brake=false,bool pause=false,bool external=false)
            {
                var input=new Controls{Brake=external};
                drive.Begin(W,H,tap:98,autoGas:true);
                if(held) drive.Finger(1,a.Boost,!drive.Held);
                if(brake) drive.Finger(2,a.Brake,true);
                if(pause) drive.Finger(3,a.Pause,true);
                drive.Apply(ref input);
                return input;
            }
            var gas=new Controls{Throttle=true};
            var boost=new Controls{Throttle=true,Boost=true};
            Assert.AreEqual(gas,Read());
            Assert.IsTrue(drive.Gas && !drive.Held);
            Assert.AreEqual(boost,Read(true));
            Assert.AreEqual(new Controls{Brake=true},Read(true,true));
            Assert.AreEqual(boost,Read(true));
            Assert.AreEqual(new Controls{Brake=true},Read(true,external:true));
            Assert.IsFalse(drive.Gas || drive.Requested);
            Assert.AreEqual(default(Controls),Read(true,pause:true));
            Assert.IsTrue(drive.Pause && !drive.Gas);
            drive.Reset();
            Assert.IsFalse(drive.Gas || drive.Requested || drive.Brake);
            Assert.AreEqual(gas,Read());
            Assert.AreEqual(new Controls{Brake=true},Read(brake:true));
            Assert.AreEqual(gas,Read());

            Assert.IsTrue(Buttons(98,false,(5,a.Boost,true)).Throttle);
            drive.Begin(W,H,tap:98,classic:false,autoGas:true);
            drive.Finger(5,a.Boost,false);
            var switched=default(Controls);
            drive.Apply(ref switched);
            Assert.AreEqual(gas,switched,"The old gas key is not a new boost press.");
            Assert.AreEqual(default(Controls),Buttons(98,false,(5,a.Boost,false)));
        }

        [TestCase(1_260,900,98)]
        [TestCase(2_120,900,98)]
        [TestCase(1_260,945,70)]
        [TestCase(1_260,1_260,70)]
        [TestCase(700,1_244,98)]
        [TestCase(826,1_000,70)]
        public void ThumbButtonsFitTheSafeAreaWithoutCoveringTheCentre(int width,int height,float tap)
        {
            var pad=new TouchLayout(width,height,tap,false);
            Assert.IsFalse(pad.Classic);
            var keys=new[]{DriveKey.Gas,DriveKey.Brake,DriveKey.Boost,DriveKey.Jump};
            var centres=new[]{pad.Left,pad.Right,pad.Gas,pad.Brake,pad.Boost,pad.Jump};
            float Radius(int i)=>i<2?pad.ArrowRadius:i==2?pad.GasRadius:pad.ActionRadius;
            float gap=(tap+132)*.5f;
            for(int i=0;i<centres.Length;i++)
            {
                var p=centres[i];
                float r=Radius(i);
                Assert.That(p.x,Is.InRange(r+12,width-r-12));
                Assert.That(p.y,Is.InRange(pad.RailBase+43+r,height-r-12));
                Assert.Greater(Mathf.Abs(p.x-width*.5f),gap+r);
                for(int j=0;j<i;j++)
                    Assert.Greater(Vector2.Distance(p,centres[j]),r+Radius(j)+6);
                if(i<2) Assert.IsTrue(pad.OnArrows(p));
                else Assert.AreEqual(keys[i-2],pad.KeyAt(p));
            }
            Assert.AreEqual(DriveKey.None,pad.KeyAt(new Vector2(width*.5f+gap,height-55)));
            Assert.IsFalse(pad.OnArrows(new Vector2(width*.5f-gap,height-55)));
        }

        [TestCase(98,false)]
        [TestCase(70,false)]
        [TestCase(98,true)]
        public void TwoThumbsCanCornerAndSlideBetweenAllFourActions(float tap,bool tall)
        {
            var a=new TouchLayout(tall?700:W,tall?1_244:H,tap,false);
            Controls Move(Vector2 right,bool start=false)=>Buttons(tap,tall,(1,a.Left,start),(2,right,start));
            var gas=new Controls{Steer=-1,Throttle=true};
            var boost=new Controls{Steer=-1,Throttle=true,Boost=true};
            Assert.AreEqual(gas,Move(a.Gas,true));
            Assert.AreEqual(boost,Move(a.Boost));
            var airborne=boost;
            airborne.Jump=true;
            Assert.AreEqual(airborne,Move(a.Jump));
            Assert.IsTrue(drive.Gas && drive.Jumping && drive.Requested);
            for(int i=0;i<12;i++) Assert.AreEqual(boost,Move(a.Jump));
            Assert.AreEqual(gas,Move(a.Gas));
            Assert.IsFalse(drive.Jumping || drive.Requested);
            Assert.AreEqual(new Controls{Steer=-1,Brake=true},Move(a.Brake));
            Assert.IsTrue(drive.Brake && !drive.Gas);
            Assert.AreEqual(gas,Move(a.Gas));
            Assert.AreEqual(new Controls{Steer=-1,Throttle=true,Jump=true},Move(a.Jump));
            Assert.AreEqual(gas,Move(a.Gas));
            Assert.AreEqual(default(Controls),Buttons(tap,tall));
        }

        [TestCase(98)]
        [TestCase(70)]
        public void ArrowSlidesHaveHysteresisAndAllowAnUpstrokeDuringBoost(float tap)
        {
            var a=new TouchLayout(W,H,tap,false);
            Controls Turn(Vector2 point,bool start=false)=>Buttons(tap,false,(1,point,start),(2,a.Boost,start));
            Assert.AreEqual(-1,Turn(a.Left,true).Steer);
            var mid=(a.Left+a.Right)*.5f;
            Assert.AreEqual(-1,Turn(mid+Vector2.right*3).Steer);
            Assert.AreEqual(1,Turn(a.Right).Steer);
            Assert.AreEqual(1,Turn(mid-Vector2.right*3).Steer);
            var up=a.Right-Vector2.up*(a.JumpTravel+6);
            Assert.AreEqual(new Controls{Steer=1,Throttle=true,Boost=true,Jump=true},Turn(up));
            Assert.IsFalse(Turn(up).Jump);
            Assert.AreEqual(-1,Turn(a.Left).Steer);
            Assert.AreEqual(0,Turn(a.Gas).Steer);
            Assert.AreEqual(0,Turn(a.Right).Steer,"A cancelled thumb cannot rejoin until lifted.");
        }

        [Test]
        public void IndependentButtonsCannotStealAnExistingFingerOrInheritItOnRelease()
        {
            var a=new TouchLayout(W,H,98,false);
            var moving=new Controls{Throttle=true,Steer=-1};
            Assert.AreEqual(moving,Buttons(98,false,(1,a.Left,true),(2,a.Gas,true)));
            Assert.AreEqual(moving,Buttons(98,false,(3,a.Right,true),(4,a.Gas,true),(2,a.Gas,false),(1,a.Left,false)));
            Assert.AreEqual(new Controls{Steer=-1,Brake=true,Jump=true},
                Buttons(98,false,(5,a.Brake,true),(6,a.Jump,true),(2,a.Gas,false),(1,a.Left,false)));
            Assert.AreEqual(moving,Buttons(98,false,(2,a.Gas,false),(1,a.Left,false),(6,a.Jump,false)));
            Assert.AreEqual(default(Controls),Buttons(98,false,(3,a.Right,false),(4,a.Boost,false)));
            Assert.AreEqual(new Controls{Jump=true},Buttons(98,false,(7,a.Jump,true)));
            Assert.AreEqual(default(Controls),Buttons(98,false,(7,a.Jump,false)));
        }

        [Test]
        public void AFreeSwipeCanJumpButCannotTakeOverPressedControls()
        {
            var a=new TouchLayout(W,H,98,false);
            var start=new Vector2(W*.5f,H*.5f);
            Assert.AreEqual(default(Controls),Buttons(98,false,(1,start,true)));
            Assert.AreEqual(default(Controls),Buttons(98,false,(1,a.Gas,false)));
            Assert.AreEqual(new Controls{Jump=true,Throttle=true},
                Buttons(98,false,(1,start-Vector2.up*110,false),(3,a.Gas,true)));
            Assert.AreEqual(new Controls{Throttle=true},Buttons(98,false,(1,start-Vector2.up*130,false),(3,a.Gas,false)));
        }

        [Test]
        public void LosingFocusOrSwitchingLayoutsReleasesBothThumbs()
        {
            var a=new TouchLayout(W,H,98,false);
            Assert.IsTrue(Buttons(98,false,(1,a.Left,true),(2,a.Boost,true)).Boost);
            drive.Reset();
            Assert.AreEqual(default(Controls),Buttons(98,false,(1,a.Left,false),(2,a.Jump,false)));
            Assert.IsTrue(Buttons(98,false,(1,a.Right,true),(2,a.Brake,true)).Brake);
            drive.Begin(W,H,tap:98,classic:true);
            drive.Finger(1,a.Left,false);
            drive.Finger(2,a.Pedal,false);
            var idle=default(Controls);
            drive.Apply(ref idle);
            Assert.AreEqual(default(Controls),idle);
            Assert.AreEqual(default(Controls),Buttons(98,false,(1,a.Right,false),(2,a.Gas,false)));
        }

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
            Assert.Greater(top,layout.RailBase+43);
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
                Assert.Greater(rear-22,layout.RailBase+40);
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
            float by=TouchLayout.RailBottom(h,tall);
            Assert.AreEqual(h-(tall?388:395),by);
            var instruments=new Rect(w-CourseRail.Gutter,180,CourseRail.Gutter,by+42-180);
            Assert.IsTrue(pedal.xMin>=0 && pedal.yMin>=0 && pedal.xMax<=w && pedal.yMax<=h);
            Assert.IsFalse(pedal.Overlaps(rear),"Rear bearings");
            Assert.IsFalse(pedal.Overlaps(instruments),"Course progress");
            Assert.IsFalse(pedal.Overlaps(Deck.VenueBounds(w,h,true)),"Venue prompt");
            Assert.IsFalse(pedal.Overlaps(new Rect(18,157,240,313)),"Telemetry");
            if(!tall) Assert.IsFalse(pedal.Overlaps(new RaceMap(layout.Edge,h,true).Reserved),"Route map");
        }
    }
}
