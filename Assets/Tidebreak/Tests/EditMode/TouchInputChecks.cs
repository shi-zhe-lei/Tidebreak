using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Phase=UnityEngine.InputSystem.TouchPhase;

namespace Tidebreak.Tests
{
    /// <summary>Run queued contacts on the fixture's isolated input runtime, never on the user's touchscreen.</summary>
    public class TouchInputChecks : InputTestFixture
    {
        Touchscreen screen;
        TouchDrive drive;

        public override void Setup()
        {
            base.Setup();
            screen=InputSystem.AddDevice<Touchscreen>();
            drive=new TouchDrive();
        }

        public override void TearDown()
        {
            try
            {
                if(screen!=null && screen.added) InputSystem.RemoveDevice(screen);
            }
            finally { base.TearDown(); }
        }

        [Test]
        public void OffsetPedalAndSwipeUseTheSameSafeRectangleAfterRotation()
        {
            var origin=new Vector2(137,57);
            const float scale=1.25f;
            void Tap(int id,Phase phase,float x,float y)=>
                Contact(id,phase,origin.x+x*scale,origin.y+y*scale);
            Controls Read()
            {
                InputSystem.Update();
                var input=default(Controls);
                drive.Read(screen,1_600,900,scale,ref input,origin:origin);
                return input;
            }

            Tap(1,Phase.Began,1_495,178);
            Tap(2,Phase.Began,370,410);
            Assert.AreEqual(new Controls{Throttle=true},Read());
            Tap(1,Phase.Moved,1_495,272);
            Tap(2,Phase.Moved,469,490);
            Assert.AreEqual(new Controls{Throttle=true,Boost=true,Steer=1,Jump=true},Read());
            Tap(1,Phase.Moved,1_495,84);
            Assert.AreEqual(new Controls{Brake=true,Steer=1},Read());

            // Rotating to the other landscape orientation can change only the origin.
            origin=new Vector2(0,57);
            Assert.AreEqual(default(Controls),Read());
            Tap(3,Phase.Began,580,-9);
            Tap(3,Phase.Moved,684,126);
            Assert.AreEqual(default(Controls),Read(),"Do not steal a gesture that started below the safe area.");
            var pause=new TouchLayout(1_600,900).Pause;
            Tap(4,Phase.Began,pause.x,900-pause.y);
            Read();
            Assert.IsTrue(drive.Pause);
        }

        [Test]
        public void AShortMenuTapUsesTheStartPointExactlyOnce()
        {
            var helm=new Helm();
            Contact(1,Phase.Began,300,460);
            Contact(1,Phase.Ended,335,500);
            InputSystem.Update();
            helm.Read(.016f,false);
            Assert.IsTrue(helm.Touch && helm.Click);
            Assert.AreEqual(new Vector2(300,460),helm.Point);
            Assert.IsFalse(helm.Held);
            InputSystem.Update();
            helm.Read(.016f,false);
            Assert.IsFalse(helm.Click);
        }

        [TestCase(98)]
        [TestCase(70)]
        public void CameraAndPauseTapsStayIndependentOfANotchShiftedPedal(float tap)
        {
            var pad=new TouchLayout(1_600,900,tap);
            var origin=new Vector2(114,39);
            void Set(int id,Phase phase,Vector2 point)=>
                Contact(id,phase,origin.x+point.x,origin.y+900-point.y);
            Controls Read()
            {
                InputSystem.Update();
                var controls=default(Controls);
                drive.Read(screen,1_600,900,1,ref controls,origin:origin,tap:tap);
                return controls;
            }

            Set(3,Phase.Began,pad.Pedal);
            Assert.IsTrue(Read().Throttle);
            Set(6,Phase.Began,pad.Camera);
            Set(6,Phase.Ended,pad.Camera-Vector2.up*95);
            Assert.AreEqual(new Controls{Throttle=true},Read());
            Assert.IsTrue(drive.Camera);
            Assert.IsFalse(drive.Pause);
            Assert.AreEqual(new Controls{Throttle=true},Read());
            Assert.IsFalse(drive.Camera);
            Set(8,Phase.Began,pad.Pause);
            Assert.AreEqual(new Controls{Throttle=true},Read());
            Assert.IsTrue(drive.Pause);
        }

        [TestCase(98)]
        [TestCase(70)]
        public void AutomaticControlsSeparateLeftSwipesFromRightJumpReleases(float tap)
        {
            var layout=new TouchLayout(1_600,900,tap,false,true);
            var origin=new Vector2(115,46);
            void Set(int id,Phase phase,Vector2 p)=>Contact(id,phase,origin.x+p.x,origin.y+900-p.y);
            Controls Read()
            {
                InputSystem.Update();
                var input=default(Controls);
                drive.Read(screen,1_600,900,1,ref input,origin:origin,tap:tap,classic:false,autoGas:true);
                return input;
            }
            var gas=new Controls{Throttle=true};
            var leap=new Controls{Throttle=true,Jump=true};
            var left=new Vector2(620,504);
            var up=left-Vector2.up*220;
            Assert.AreEqual(gas,Read());
            Set(1,Phase.Began,left);
            Set(1,Phase.Ended,up);
            Assert.AreEqual(gas,Read(),"A quick upward flick on the wheel cannot jump.");
            Set(2,Phase.Began,left);
            Assert.AreEqual(gas,Read());
            Assert.AreEqual(left,drive.SteeringOrigin);
            Set(2,Phase.Moved,left-Vector2.right*layout.SteerRange);
            Set(3,Phase.Began,layout.Boost);
            Assert.AreEqual(new Controls{Steer=-1,Boost=true,Throttle=true},Read());
            Set(2,Phase.Ended,up);
            Assert.AreEqual(new Controls{Boost=true,Throttle=true},Read());
            Set(3,Phase.Ended,layout.Boost-Vector2.up*(layout.JumpTravel+7));
            Assert.AreEqual(leap,Read());
            Assert.AreEqual(gas,Read());
            Set(4,Phase.Began,layout.Jump);
            Set(4,Phase.Ended,layout.Jump);
            Assert.AreEqual(leap,Read());
            Assert.AreEqual(gas,Read());
            Set(5,Phase.Began,layout.Brake);
            Assert.AreEqual(new Controls{Brake=true},Read());
            Set(5,Phase.Canceled,layout.Jump);
            Assert.AreEqual(gas,Read());
            Set(6,Phase.Began,layout.Pause);
            Assert.AreEqual(default(Controls),Read());
            Assert.IsTrue(drive.Pause);
        }

        [Test]
        public void MissingTouchscreenCannotLeaveAnAutomaticThrottleRunning()
        {
            var input=default(Controls);
            drive.Read(screen,1_600,900,1,ref input,tap:98,autoGas:true);
            Assert.IsTrue(input.Throttle);
            InputSystem.RemoveDevice(screen);
            screen=null;
            input=default;
            drive.Read(screen,1_600,900,1,ref input,tap:98,autoGas:true);
            Assert.AreEqual(default(Controls),input);
            Assert.IsFalse(drive.Gas);
        }

        [TestCase(98)]
        [TestCase(70)]
        public void AReleasedThumbCanFinishTheJumpMotionButNeverKeepThePedalOrSteering(float tap)
        {
            var layout=new TouchLayout(1_600,900,tap,false);
            var origin=new Vector2(123,48);
            const float scale=1.35f;
            void Set(int id,Phase phase,Vector2 p)=>
                Contact(id,phase,origin.x+p.x*scale,origin.y+(900-p.y)*scale);
            Controls Read()
            {
                InputSystem.Update();
                var input=default(Controls);
                drive.Read(screen,1_600,900,scale,ref input,origin:origin,tap:tap,classic:false);
                return input;
            }

            Set(1,Phase.Began,layout.Left);
            Set(2,Phase.Began,layout.Gas);
            Assert.AreEqual(new Controls{Steer=-1,Throttle=true},Read());
            Set(1,Phase.Moved,layout.Right);
            Set(2,Phase.Ended,layout.Jump);
            Assert.AreEqual(new Controls{Steer=1,Jump=true},Read());
            Assert.AreEqual(new Controls{Steer=1},Read());
            Set(3,Phase.Began,layout.Gas);
            Set(3,Phase.Ended,layout.Boost);
            Assert.AreEqual(new Controls{Steer=1},Read(),"A short gas-to-boost slide is not an upward jump.");
            Set(4,Phase.Began,layout.Gas);
            Assert.IsTrue(Read().Throttle);
            Set(4,Phase.Canceled,layout.Jump);
            Set(1,Phase.Ended,layout.Right);
            Assert.AreEqual(default(Controls),Read());

            Set(5,Phase.Began,layout.Boost);
            Set(6,Phase.Began,layout.Right);
            Assert.AreEqual(new Controls{Throttle=true,Boost=true,Steer=1},Read());
            origin=new Vector2(0,48);
            Assert.AreEqual(default(Controls),Read(),"A new safe area cannot move existing fingers onto new controls.");
        }

        [Test]
        public void ShortJumpTapAndCameraUseSeparateEdgesWhileBoosting()
        {
            var layout=new TouchLayout(1_600,900,98,false);
            void Set(int id,Phase phase,Vector2 p)=>Contact(id,phase,p.x,900-p.y);
            Controls Read()
            {
                InputSystem.Update();
                var input=default(Controls);
                drive.Read(screen,1_600,900,1,ref input,tap:98,classic:false);
                return input;
            }
            Set(1,Phase.Began,layout.Boost);
            Set(2,Phase.Began,layout.Left);
            var held=new Controls{Throttle=true,Boost=true,Steer=-1};
            Assert.AreEqual(held,Read());
            Set(3,Phase.Began,layout.Jump);
            Set(3,Phase.Ended,layout.Jump);
            var jump=held;
            jump.Jump=true;
            Assert.AreEqual(jump,Read());
            Assert.IsTrue(drive.Jumping);
            Assert.AreEqual(held,Read());
            Assert.IsFalse(drive.Jumping);
            Set(4,Phase.Began,layout.Camera);
            Set(4,Phase.Ended,layout.Camera-Vector2.up*115);
            Assert.AreEqual(held,Read());
            Assert.IsTrue(drive.Camera);
            Set(5,Phase.Began,layout.Pause);
            Assert.AreEqual(held,Read());
            Assert.IsTrue(drive.Pause && !drive.Camera);
        }

        void Contact(int id,Phase phase,float x,float y,float scale=1)
        {
            InputSystem.QueueStateEvent(screen,new TouchState {
                touchId=id,phase=phase,position=new Vector2(x,y)*scale
            });
        }

        Controls Sample(float scale=1)
        {
            InputSystem.Update();
            var controls=default(Controls);
            drive.Read(screen,1_600,900,scale,ref controls);
            return controls;
        }

        [TestCase(1f)]
        [TestCase(1.75f)]
        public void SlideBetweenForwardBoostAndBrakeWithoutLifting(float scale)
        {
            Contact(17,Phase.Began,1_495,178,scale);
            Assert.AreEqual(new Controls{Throttle=true},Sample(scale));

            Contact(17,Phase.Moved,1_495,272,scale);
            Assert.AreEqual(new Controls{Throttle=true,Boost=true},Sample(scale));

            Contact(17,Phase.Moved,1_495,84,scale);
            Assert.AreEqual(new Controls{Brake=true},Sample(scale));

            Contact(17,Phase.Moved,1_495,178,scale);
            Assert.AreEqual(new Controls{Throttle=true},Sample(scale));

            Contact(17,Phase.Ended,1_495,178,scale);
            Assert.AreEqual(default(Controls),Sample(scale));
        }

        [Test]
        public void DirectEndPressesAndSameUpdateFingerReplacementChooseTheRightGear()
        {
            Contact(17,Phase.Began,1_495,272);
            Assert.AreEqual(new Controls{Throttle=true,Boost=true},Sample());
            Contact(17,Phase.Ended,1_495,272);
            Contact(32,Phase.Began,1_495,84);
            Assert.AreEqual(new Controls{Brake=true},Sample());
            Contact(32,Phase.Canceled,1_495,84);
            Assert.AreEqual(default(Controls),Sample());
        }

        [TestCase(456f,1f)]
        [TestCase(1_109f,1.75f)]
        public void FreeDragSteersInBothDirectionsFromTheOriginalContact(float x,float scale)
        {
            Contact(11,Phase.Began,x,380,scale);
            Assert.AreEqual(default(Controls),Sample(scale));
            Contact(11,Phase.Moved,x-45,380,scale);
            Assert.That(Sample(scale).Steer,Is.InRange(-.9f,-.1f));
            Contact(11,Phase.Moved,x-95,380,scale);
            Assert.AreEqual(new Controls{Steer=-1},Sample(scale));
            Contact(11,Phase.Moved,x+95,380,scale);
            Assert.AreEqual(new Controls{Steer=1},Sample(scale));
            Contact(11,Phase.Ended,x+95,380,scale);
            Assert.AreEqual(default(Controls),Sample(scale));
        }

        [Test]
        public void JumpRearmsOnTheReturnStrokeWhileSteeringAndBoosting()
        {
            Contact(11,Phase.Began,500,290);
            Contact(43,Phase.Began,1_495,178);
            Assert.AreEqual(new Controls{Throttle=true},Sample());
            Contact(11,Phase.Moved,402,290);
            Contact(43,Phase.Moved,1_495,272);
            var held=new Controls{Steer=-1,Throttle=true,Boost=true};
            Assert.AreEqual(held,Sample());

            var jump=held;
            jump.Jump=true;
            Contact(11,Phase.Moved,402,362);
            Assert.AreEqual(jump,Sample());
            Assert.AreEqual(held,Sample(),"Holding over the threshold must not repeat a jump");
            Contact(11,Phase.Moved,402,310);
            Assert.AreEqual(held,Sample());
            Contact(11,Phase.Moved,402,384);
            Assert.AreEqual(jump,Sample());

            Contact(11,Phase.Ended,402,384);
            Assert.AreEqual(new Controls{Throttle=true,Boost=true},Sample());
            Contact(43,Phase.Canceled,1_495,272);
            Assert.AreEqual(default(Controls),Sample());
        }

        [Test]
        public void AnUpwardSwipeInOneUpdateJumpsOnlyOutsideTheLever()
        {
            Contact(7,Phase.Began,505,320);
            Contact(7,Phase.Moved,505,397);
            Contact(12,Phase.Began,1_495,178);
            Contact(12,Phase.Moved,1_495,272);
            Assert.AreEqual(new Controls{Throttle=true,Boost=true,Jump=true},Sample());
            Contact(7,Phase.Ended,505,397);
            Assert.AreEqual(new Controls{Throttle=true,Boost=true},Sample());
            Contact(12,Phase.Ended,1_495,272);
            Assert.AreEqual(default(Controls),Sample());
        }

        [Test]
        public void LeavingTheLeverSidewaysCannotBecomeSteeringOrJumping()
        {
            Contact(3,Phase.Began,1_495,178);
            Assert.AreEqual(new Controls{Throttle=true},Sample());
            Contact(3,Phase.Moved,1_179,178);
            Assert.AreEqual(default(Controls),Sample());
            Contact(3,Phase.Moved,1_066,360);
            Assert.AreEqual(default(Controls),Sample());
            Contact(3,Phase.Canceled,1_066,360);
            Assert.AreEqual(default(Controls),Sample());
        }

        [Test]
        public void PausePressCannotTurnIntoSteering()
        {
            Contact(9,Phase.Began,1_519,828);
            Assert.AreEqual(default(Controls),Sample());
            Contact(9,Phase.Moved,1_230,650);
            Assert.AreEqual(default(Controls),Sample());
            Contact(9,Phase.Ended,1_230,650);
            Assert.AreEqual(default(Controls),Sample());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnlyTheReleaseCrossesTheJumpThreshold(bool sameUpdate)
        {
            Contact(7,Phase.Began,501,320);
            if(!sameUpdate)
            {
                Assert.AreEqual(default(Controls),Sample());
                Contact(7,Phase.Moved,501,365);
                Assert.AreEqual(default(Controls),Sample());
            }
            Contact(7,Phase.Ended,501,397);
            Assert.AreEqual(new Controls{Jump=true},Sample());
            Assert.AreEqual(default(Controls),Sample(),"A completed swipe emits only one jump");
        }

        [Test]
        public void LandingTheFingerAfterAnEmittedSwipeDoesNotJumpAgain()
        {
            Contact(5,Phase.Began,452,283);
            Sample();
            Contact(5,Phase.Moved,452,360);
            Assert.IsTrue(Sample().Jump);
            Contact(5,Phase.Ended,452,396);
            Assert.AreEqual(default(Controls),Sample());
        }

        [Test]
        public void CancelingAnUpwardSwipeDoesNotJump()
        {
            Contact(15,Phase.Began,600,350);
            Sample();
            Contact(15,Phase.Canceled,600,438);
            Assert.AreEqual(default(Controls),Sample());
            Assert.AreEqual(default(Controls),Sample());
        }

        [Test]
        public void ReleasingTheSliderAboveItsStartNeverTriggersAJump()
        {
            Contact(12,Phase.Began,1_495,178);
            Assert.AreEqual(new Controls{Throttle=true},Sample());
            Contact(12,Phase.Ended,1_495,272);
            Assert.AreEqual(default(Controls),Sample());
            Assert.AreEqual(default(Controls),Sample());
        }

        [Test]
        public void SecondFingerCanPauseOnceWhileTheThrottleIsHeld()
        {
            var pause=new TouchLayout(1_600,900).Pause;
            Contact(13,Phase.Began,1_495,178);
            Assert.IsTrue(Sample().Throttle);
            Assert.IsFalse(drive.Pause);
            Contact(21,Phase.Began,pause.x,900-pause.y);
            Assert.AreEqual(new Controls{Throttle=true},Sample());
            Assert.IsTrue(drive.Pause);
            Assert.AreEqual(new Controls{Throttle=true},Sample());
            Assert.IsFalse(drive.Pause,"An unmoving pause contact is not another press");
            Contact(21,Phase.Ended,pause.x,900-pause.y);
            Assert.AreEqual(new Controls{Throttle=true},Sample());
            Assert.IsFalse(drive.Pause);
            Contact(13,Phase.Ended,1_495,178);
            Assert.AreEqual(default(Controls),Sample());
        }

        [Test]
        public void LosingTheScreenClearsBothContactsBeforeTheNextDeviceReusesAnId()
        {
            Contact(3,Phase.Began,1_495,272);
            Contact(5,Phase.Began,550,410);
            Sample();
            Contact(5,Phase.Moved,645,410);
            Assert.AreEqual(new Controls{Throttle=true,Boost=true,Steer=1},Sample());

            InputSystem.RemoveDevice(screen);
            screen=null;
            Assert.AreEqual(default(Controls),Sample());

            screen=InputSystem.AddDevice<Touchscreen>();
            Contact(3,Phase.Began,1_495,178);
            Assert.AreEqual(new Controls{Throttle=true},Sample());
            Contact(3,Phase.Ended,1_495,178);
            Assert.AreEqual(default(Controls),Sample());
        }
    }
}
