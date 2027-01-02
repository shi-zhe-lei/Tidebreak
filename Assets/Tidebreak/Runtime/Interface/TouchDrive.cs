using UnityEngine;
using UnityEngine.InputSystem;
using Phase=UnityEngine.InputSystem.TouchPhase;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal enum DriveKey { None, Gas, Brake, Boost, Jump }

    /// <summary>Drawing and hit testing share logical coordinates with a top-left origin.</summary>
    internal readonly struct TouchLayout
    {
        public readonly Vector2 Pedal,Pause,Camera;
        public readonly Vector2 Left,Right,Gas,Brake,Boost,Jump,Wheel;
        public readonly float ArrowRadius,GasRadius,ActionRadius,BoostRadius;
        public readonly bool Classic,AutoGas;
        public readonly float Tap,ClockEnd,RailBase,SteerRange,JumpTravel;
        public bool Mobile=>Tap>0;
        public const float PauseSize=53;
        public readonly float Edge;
        public readonly float PedalRadius,Travel;
        readonly float width,height;

        public TouchLayout(float width,float height,float tap=0,bool classic=true,bool autoGas=false)
        {
            AutoGas=autoGas;
            Classic=classic && !autoGas;
            this.width=width;
            this.height=height;
            bool portrait=height>width;
            Edge=Max(28,Padding(width)*.66f);
            Tap=tap;
            bool phone=tap>80;
            float inset=phone?23:25;
            Pause=tap>0?P(width-inset-tap*.5f,portrait?58:67):P(width-Edge-24,portrait?60:72);
            Camera=P(Pause.x-tap-13,Pause.y);
            ClockEnd=tap>0?Camera.x-tap*.5f-17:width-Edge-86;
            PedalRadius=phone?(portrait?64:74):tap>0?(portrait?56:64):portrait?54:62;
            Travel=phone?(portrait?94:105):tap>0?(portrait?83:94):portrait?80:94;
            float reach=portrait?(tap>0?30:34):phone?44:41;
            float bottom=phone?26:tap>0?30:22;
            Pedal=P(width-PedalRadius-reach,height-PedalRadius-Travel-bottom);
            RailBase=RailBottom(height,portrait,tap);
            SteerRange=autoGas?(portrait?82:phone?108:94):phone?112:tap>0?96:88;
            JumpTravel=phone?82:tap>0?68:64;

            // Distances from the nearest thumb, within the safe rectangle. The centre of a
            // portrait browser still has room for a paired phone's disconnect control.
            ArrowRadius=portrait?47:phone?82:68;
            GasRadius=portrait?55:phone?93:79;
            ActionRadius=portrait?45:phone?71:60;
            BoostRadius=autoGas?GasRadius:ActionRadius;
            float row=height-(portrait?88:phone?132:114);
            Left=P(portrait?65:phone?120:105,row);
            Right=P(portrait?175:phone?304:259,row);
            Wheel=(Left+Right)*.5f;
            Gas=P(width-(portrait?69:phone?130:117),height-(portrait?75:phone?130:114));
            Brake=P(width-(portrait?179:phone?314:272),height-(portrait?73:phone?110:99));
            Boost=autoGas?Gas:P(width-(portrait?69:phone?108:100),height-(portrait?184:phone?306:267));
            Jump=autoGas?P(width-(portrait?98:phone?178:161),height-(portrait?182:phone?306:267)):
                P(width-(portrait?176:phone?275:244),height-(portrait?170:phone?290:254));
        }

        public static float RailBottom(float height,bool portrait,float tap=0)=>
            height-(tap>80?(portrait?438:441):tap>0?(portrait?408:404):portrait?388:395);

        internal static float RearY(float height,bool portrait,float tap)=>
            height-(tap>0?(portrait?(tap>80?371:340):221):portrait?323:189);

        // Slightly enlarge the initial target. Require actual contact with the next button
        // when sliding, so the small gaps never toggle a gear back and forth.
        internal DriveKey KeyAt(Vector2 point,bool moving=false)
        {
            float extra=moving?0:Min(12,ActionRadius*.17f);
            float gas=GasRadius+extra,small=ActionRadius+extra,boost=BoostRadius+extra;
            if(!AutoGas && (point-Gas).sqrMagnitude<=gas*gas) return DriveKey.Gas;
            if((point-Brake).sqrMagnitude<=small*small) return DriveKey.Brake;
            if((point-Boost).sqrMagnitude<=boost*boost) return DriveKey.Boost;
            if((point-Jump).sqrMagnitude<=small*small) return DriveKey.Jump;
            return DriveKey.None;
        }

        internal bool NearKeys(Vector2 point,float extra=15)=>point.x>=Brake.x-ActionRadius-extra &&
            point.y>=Min(Boost.y-BoostRadius,Jump.y-ActionRadius)-extra &&
            point.x<=width+extra && point.y<=Max(Gas.y+GasRadius,Brake.y+ActionRadius)+extra;

        internal bool OnWheel(Vector2 point)=>AutoGas && point.x>=0 && point.x<=width*.5f &&
            point.y>=Max(145,height*.22f) && point.y<=height;

        // A straight upward stroke works from either edge of the wide boost key. Entering
        // the physical jump button also works, without requiring a particular stroke angle.
        internal bool UpFromBoost(Vector2 start,Vector2 point)
        {
            float rise=start.y-point.y;
            return AutoGas && rise>=JumpTravel && point.y<=Boost.y-BoostRadius*.53f &&
                Abs(point.x-start.x)<=rise*.95f;
        }

        internal bool OnArrows(Vector2 point)
        {
            if(AutoGas) return false;
            float r=ArrowRadius+Min(12,ArrowRadius*.17f);
            var nearest=P(Clamp(point.x,Left.x,Right.x),Left.y);
            return (point-nearest).sqrMagnitude<=r*r;
        }

        public bool OnPedal(Vector2 point)
        {
            if(!Classic) return false;
            float y=Clamp(point.y,Pedal.y-Travel,Pedal.y+Travel);
            float radius=PedalRadius+(Mobile?12:7);
            return (point-P(Pedal.x,y)).sqrMagnitude<=radius*radius;
        }

        static bool Inside(Vector2 point,Vector2 centre,float size)=>
            Abs(point.x-centre.x)<=size*.5f && Abs(point.y-centre.y)<=size*.5f;
        public bool OnPause(Vector2 point)=>Inside(point,Pause,Mobile?Tap:PauseSize);
        public bool OnCamera(Vector2 point)=>Mobile && Inside(point,Camera,Tap);
        public bool NearPause(Vector2 point)=>Mobile?point.x>ClockEnd && point.y<Pause.y+Tap*.5f+11:
            point.x>width-141 && point.y<124;
    }

    /// <summary>Track race gestures by their starting controls. Switching layouts clears every owner.</summary>
    internal sealed class TouchDrive
    {
        // Keep a new press pending until we know whether the previous owner is still down.
        // This makes simultaneous lifts and presses independent of the order of device slots.
        struct Contact
        {
            int? owner,candidate;
            Vector2 origin,now,start,latest;
            bool seen;
            public bool Owns(int id)=>owner==id;
            public bool Busy=>owner.HasValue || candidate.HasValue;
            public void Begin() { seen=false; candidate=null; }

            public void Sample(int id,Vector2 pos,bool began,bool eligible)
            {
                if(began)
                {
                    if(owner==id) owner=null;
                    if(eligible && !candidate.HasValue) { candidate=id; start=pos; }
                }
                if(owner==id) { seen=true; now=pos; }
                if(candidate==id) latest=pos;
            }

            public bool Resolve(out Vector2 first,out Vector2 current,out bool fresh)
            {
                fresh=!seen;
                if(fresh) { owner=candidate; origin=start; now=latest; }
                first=origin; current=now;
                return owner.HasValue;
            }
        }

        // Give each starting button its own owner. An extra finger can tap jump or brake while
        // the throttle stays down. Sliding changes only this finger's command, never its owner.
        struct ButtonHold
        {
            public Contact Finger;
            public DriveKey Key,Gear;
            public Vector2 BoostStart;
        }
        readonly ButtonHold[] buttons=new ButtonHold[(int)DriveKey.Jump+1];
        Contact field;
        Vector2 fieldStart;
        bool fieldJump,buttonJump,releasedJump,arrowsCancelled,automatic;
        float direction;
        TouchLayout layout;
        float width,height,scale;
        Vector2 origin;
        Touchscreen device;
        Contact lever,steering;
        bool cancelled,jumpLatched;
        float anchorX,anchorY,swipeX;
        public bool Camera {get;private set;}
        public bool Pause {get;private set;}
        public bool Held {get;private set;}
        public bool Brake {get;private set;}
        public bool Requested {get;private set;}
        public float Lift {get;private set;}
        public float Steer {get;private set;}
        public bool Turning {get;private set;}
        public Vector2 SteeringOrigin {get;private set;}
        public bool Gas=>layout.AutoGas?automatic:Held && !Brake;
        public bool Jumping=>Turning && jumpLatched || buttonJump || fieldJump || !layout.Classic && releasedJump;

        public void Reset()
        {
            lever=steering=default;
            System.Array.Clear(buttons,0,buttons.Length);
            field=default;
            SteeringOrigin=default;
            fieldJump=buttonJump=releasedJump=arrowsCancelled=automatic=false;
            Camera=Pause=Held=Brake=Requested=Turning=cancelled=jumpLatched=false;
            Lift=Steer=0;
        }

        /// <summary>A rotation or resize must not reinterpret old touches as new commands.</summary>
        internal void Begin(float width,float height,float scale=1,Vector2 origin=default,float tap=0,bool classic=true,bool autoGas=false)
        {
            classic&=!autoGas;
            if(width!=this.width || height!=this.height || scale!=this.scale || origin!=this.origin ||
                layout.Tap!=tap || layout.Classic!=classic || layout.AutoGas!=autoGas)
            {
                Reset();
                this.width=width; this.height=height; this.scale=scale; this.origin=origin;
                layout=new TouchLayout(width,height,tap,classic,autoGas);
            }
            automatic=autoGas;
            Camera=Pause=releasedJump=false;
            if(classic) lever.Begin();
            else
            {
                field.Begin();
                for(int i=1;i<buttons.Length;i++) buttons[i].Finger.Begin();
            }
            steering.Begin();
        }

        bool CanSwipe(Vector2 point)=>!layout.NearPause(point);

        internal void Finger(int id,Vector2 position,bool began)
        {
            if(began && layout.OnPause(position)) Pause=true;
            if(began && layout.OnCamera(position)) Camera=true;
            if(layout.Classic)
            {
                bool pedal=began && layout.OnPedal(position);
                lever.Sample(id,position,began,pedal);
                steering.Sample(id,position,began,began && !pedal && CanSwipe(position));
                return;
            }

            bool steer=began && (layout.AutoGas?layout.OnWheel(position) && CanSwipe(position):layout.OnArrows(position));
            steering.Sample(id,position,began,steer);
            if(!layout.AutoGas)
                field.Sample(id,position,began,began && !steer && !layout.NearKeys(position) && CanSwipe(position));
            var key=began?layout.KeyAt(position):DriveKey.None;
            for(int i=1;i<buttons.Length;i++)
                buttons[i].Finger.Sample(id,position,began,(int)key==i);
        }

        // Keep the last command through the gaps. Jump is an edge layered on top of the
        // current gas/boost command. Braking overrides both until its finger lifts or returns.
        void Buttons(ref Controls input)
        {
            Held=Brake=Requested=buttonJump=false;
            for(int i=1;i<buttons.Length;i++)
            {
                ref var hold=ref buttons[i];
                if(!hold.Finger.Resolve(out var start,out var point,out bool fresh)) continue;
                if(fresh)
                {
                    hold.Key=(DriveKey)i;
                    hold.Gear=hold.Key==DriveKey.Jump?DriveKey.None:hold.Key;
                    hold.BoostStart=start;
                    if(hold.Key==DriveKey.Jump) input.Jump=true;
                }
                if(!layout.NearKeys(point,46)) hold.Key=DriveKey.None;
                if(hold.Key==DriveKey.None) continue;
                var next=layout.KeyAt(point,true);
                if(layout.AutoGas)
                {
                    if(hold.Key==DriveKey.Boost && layout.UpFromBoost(hold.BoostStart,point))
                        next=DriveKey.Jump;
                    // Keep the upward stroke latched until the thumb moves back toward the
                    // centre. Tiny motions on the top rim must not trigger another jump.
                    if(hold.Key==DriveKey.Jump && next==DriveKey.Boost &&
                        point.y<layout.Boost.y-layout.BoostRadius*.36f) next=DriveKey.None;
                    if(next==DriveKey.Boost && (hold.Key!=next || point.y>hold.BoostStart.y))
                        hold.BoostStart=point;
                }
                if(next!=DriveKey.None && next!=hold.Key)
                {
                    hold.Key=next;
                    if(next==DriveKey.Jump)
                    {
                        input.Jump=true;
                        if(hold.Gear==DriveKey.Brake) hold.Gear=DriveKey.None;
                    }
                    else hold.Gear=next;
                }
                buttonJump|=hold.Key==DriveKey.Jump;
                Brake|=hold.Gear==DriveKey.Brake;
                Requested|=hold.Gear==DriveKey.Boost;
                Held|=hold.Gear!=DriveKey.None;
            }
            input.Brake|=Brake;
            automatic&=!Pause && !input.Brake;
            Requested&=Gas;
            Lift=Brake?-1:Requested?1:0;
            input.Throttle|=Gas;
            input.Boost|=Requested && !input.Brake;

            // A swipe on open water cannot acquire either thumb's controls.
            if(layout.AutoGas || !field.Resolve(out fieldStart,out var p,out bool first)) { fieldJump=false;return; }
            if(first) fieldJump=false;
            if(!fieldJump && JumpStroke(fieldStart.x,fieldStart.y,p)) fieldJump=input.Jump=true;
        }

        // A short return towards the centre should not change gear. Sliding far sideways cancels
        // the lever until release and never transfers the same contact to steering.
        void Throttle(ref Controls input)
        {
            bool active=lever.Resolve(out _,out var p,out bool fresh);
            if(fresh) cancelled=Brake=Requested=false;
            if(active && (Abs(p.x-layout.Pedal.x)>layout.PedalRadius+40 ||
               p.y<layout.Pedal.y-layout.Travel-layout.PedalRadius-104)) cancelled=true;
            Held=active && !cancelled;
            Lift=Held?Clamp((layout.Pedal.y-p.y)/layout.Travel,-1,1):0;
            Requested=Lift>=.6f || Requested && Lift>.3f;
            Brake=Lift<=-.6f || Brake && Lift<-.3f;
            input.Brake|=Brake;
            input.Throttle|=Held && !Brake;
            input.Boost|=Requested && !input.Brake;
        }

        // A thumb moving mostly sideways naturally follows an arc. Require a little more upward
        // travel in that case, without rejecting diagonal jumps or putting a timer on slower swipes.
        bool JumpStroke(float x,float y,Vector2 point)
        {
            float extra=layout.Mobile?Clamp((Abs(point.x-x)-layout.SteerRange)*.22f,0,31):0;
            return y-point.y>=layout.JumpTravel+extra;
        }

        // A small neutral margin around the midpoint retains the last direction during a slide.
        // Leaving the cluster sideways cancels steering. Sliding up can still jump mid-corner.
        void Arrows(Vector2 start,Vector2 point,bool fresh)
        {
            float centre=(layout.Left.x+layout.Right.x)*.5f;
            float radius=layout.ArrowRadius;
            if(fresh) { direction=start.x<centre?-1:1;arrowsCancelled=false; }
            if(point.x<layout.Left.x-radius-46 || point.x>layout.Right.x+radius+46 ||
                point.y>layout.Left.y+radius+46) arrowsCancelled=true;
            if(arrowsCancelled) { Turning=false;return; }
            if(Abs(point.x-centre)>radius*.13f) direction=Sign(point.x-centre);
            Steer=direction;
        }

        // Auto gas uses a floating horizontal stick. Beyond full lock the centre follows
        // the thumb, so reversing direction responds immediately even after a long drag.
        // A short dead zone filters resting noise. The race simulation already smooths the rudder.
        void DragSteer(Vector2 point)
        {
            float range=layout.SteerRange;
            anchorX=Clamp(anchorX,point.x-range,point.x+range);
            SteeringOrigin=P(anchorX,anchorY);
            float offset=point.x-anchorX;
            float t=InverseLerp(range*.06f,range,Abs(offset));
            Steer=Sign(offset)*t*(.68f+.32f*t);
        }

        // Only manual modes use vertical travel for a left-hand jump.
        void Swipe(ref Controls input)
        {
            Turning=steering.Resolve(out var start,out var p,out bool fresh);
            SteeringOrigin=layout.Wheel;
            Steer=0;
            if(!Turning) return;
            if(fresh) { swipeX=anchorX=start.x;anchorY=start.y;jumpLatched=false; }
            if(layout.AutoGas) DragSteer(p);
            else if(layout.Classic)
            {
                float range=layout.SteerRange;
                anchorX=Clamp(anchorX,p.x-range,p.x+range);
                float dx=p.x-anchorX;
                Steer=Sign(dx)*InverseLerp(layout.Mobile?range*.1f:8,range,Abs(dx));
            }
            else
            {
                Arrows(start,p,fresh);
                if(!Turning) return;
            }
            if(Abs(Steer)>.001f) input.Steer=Steer;
            if(layout.AutoGas) return;
            if(jumpLatched)
            {
                anchorY=Min(anchorY,p.y);
                if(p.y-anchorY>=RoundToInt(layout.JumpTravel*.72f)) { jumpLatched=false;anchorY=p.y;swipeX=p.x; }
            }
            else
            {
                if(p.y>=anchorY) {anchorY=p.y;swipeX=p.x;}
                if(JumpStroke(swipeX,anchorY,p)) { jumpLatched=true;anchorY=p.y;input.Jump=true; }
            }
        }

        internal void Apply(ref Controls input)
        {
            if(layout.Classic) Throttle(ref input);
            else Buttons(ref input);
            Swipe(ref input);
            input.Jump|=releasedJump;
        }

        // Android and WebKit may report the final motion together with the lift. Only accept
        // a jump from an eligible owner, never one from a cancelled thumb or a toolbar tap.
        bool JumpOnRelease(int id,Vector2 start,Vector2 end,bool began)
        {
            if(began)
            {
                if(!CanSwipe(start)) return false;
                if(layout.Classic)
                    return !steering.Busy && !layout.OnPedal(start) && JumpStroke(start.x,start.y,end);
                var key=layout.KeyAt(start);
                if(key!=DriveKey.None)
                    return !buttons[(int)key].Finger.Busy &&
                        (key==DriveKey.Jump || layout.KeyAt(end,true)==DriveKey.Jump ||
                         key==DriveKey.Boost && layout.UpFromBoost(start,end));
                if(layout.AutoGas || layout.NearKeys(start)) return false;
                bool occupied=layout.OnArrows(start)?steering.Busy:field.Busy;
                return !occupied && JumpStroke(start.x,start.y,end);
            }
            if(steering.Owns(id)) return !layout.AutoGas && !jumpLatched && !arrowsCancelled && JumpStroke(swipeX,anchorY,end);
            if(layout.Classic) return false;
            if(field.Owns(id)) return !fieldJump && JumpStroke(fieldStart.x,fieldStart.y,end);
            for(int i=1;i<buttons.Length;i++)
            {
                ref var hold=ref buttons[i];
                if(!hold.Finger.Owns(id) || hold.Key is DriveKey.None or DriveKey.Jump) continue;
                return layout.KeyAt(end,true)==DriveKey.Jump ||
                    hold.Key==DriveKey.Boost && layout.UpFromBoost(hold.BoostStart,end);
            }
            return false;
        }

        /// <summary>A brief tap may end between two polls, before the input system has button history.
        /// Compare start times so a later unrelated update cannot repeat an already released tap.</summary>
        internal static bool Pressed(UnityEngine.InputSystem.Controls.TouchControl touch,bool updated)
        {
            if(touch.press.wasPressedThisFrame) return touch.phase.ReadValue()!=Phase.Canceled;
            if(!updated || touch.phase.ReadValue()!=Phase.Ended) return false;
            var previous=touch.phase.ReadValueFromPreviousFrame();
            return previous==Phase.None || previous==Phase.Canceled ||
                previous==Phase.Ended && touch.startTime.ReadValue()!=touch.startTime.ReadValueFromPreviousFrame();
        }

        /// <summary>Read each contact once. Even when movement and press arrive together, capture at touchdown.</summary>
        public void Read(Touchscreen screen,float width,float height,float scale,ref Controls input,Vector2 origin=default,float tap=0,bool classic=true,bool autoGas=false)
        {
            if(device!=screen) { Reset(); device=screen; }
            if(screen==null) { Reset(); return; }
            Begin(width,height,scale,origin,tap,classic,autoGas);
            foreach(var touch in screen.touches)
            {
                bool began=Pressed(touch,screen.wasUpdatedThisFrame);
                bool down=touch.press.isPressed;
                if(!down)
                {
                    if(!screen.wasUpdatedThisFrame || touch.phase.ReadValue()!=Phase.Ended) continue;
                    if(!began && !touch.press.wasReleasedThisFrame) continue;
                }
                int id=touch.touchId.ReadValue();
                var point=Logical(touch.position.ReadValue(),origin,height,scale);
                var start=began?Logical(touch.startPosition.ReadValue(),origin,height,scale):default;
                // Do not claim a system gesture. Existing fingers may finish a drag beyond the safe edge.
                if(began && (start.x<0 || start.x>width || start.y<0 || start.y>height)) continue;
                // The last movement of a flick can arrive with the release. Never keep the stick
                // or throttle held for this extra sample, and never jump on a cancelled touch.
                if(!down)
                {
                    if(began)
                    {
                        if(layout.OnPause(start)) Pause=true;
                        if(layout.OnCamera(start)) Camera=true;
                    }
                    releasedJump|=JumpOnRelease(id,start,point,began);
                    continue;
                }
                if(began)
                {
                    Finger(id,start,true);
                    if(start==point) continue;
                }
                Finger(id,point,false);
            }
            Apply(ref input);
        }
    }
}
