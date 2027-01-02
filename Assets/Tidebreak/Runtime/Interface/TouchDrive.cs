using UnityEngine;
using UnityEngine.InputSystem;
using Phase=UnityEngine.InputSystem.TouchPhase;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    /// <summary>Drawing and hit testing share logical coordinates with a top-left origin.</summary>
    internal readonly struct TouchLayout
    {
        public readonly Vector2 Pedal,Pause,Camera;
        public readonly float Tap,ClockEnd,GaugeY,SteerRange,JumpTravel;
        public bool Mobile=>Tap>0;
        public const float PauseSize=53;
        public readonly float Edge;
        public readonly float PedalRadius,Travel;
        readonly float width;

        public TouchLayout(float width,float height,float tap=0)
        {
            this.width=width;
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
            GaugeY=SpeedY(height,portrait,tap);
            SteerRange=phone?112:tap>0?96:88;
            JumpTravel=phone?82:tap>0?68:64;
        }

        public static float SpeedY(float height,bool portrait,float tap=0)=>
            height-(tap>80?(portrait?438:441):tap>0?(portrait?408:404):portrait?388:395);

        internal static float RearY(float height,bool portrait,float tap)=>
            height-(tap>0?(portrait?(tap>80?371:340):221):portrait?323:189);

        public bool OnPedal(Vector2 point)
        {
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

    /// <summary>One finger owns the three-position throttle. The other steers and can flick up to jump.</summary>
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
        public bool Jumping=>Turning && jumpLatched;

        public void Reset()
        {
            lever=steering=default;
            Camera=Pause=Held=Brake=Requested=Turning=cancelled=jumpLatched=false;
            Lift=Steer=0;
        }

        /// <summary>A rotation or resize must not reinterpret old touches as new commands.</summary>
        internal void Begin(float width,float height,float scale=1,Vector2 origin=default,float tap=0)
        {
            if(width!=this.width || height!=this.height || scale!=this.scale || origin!=this.origin || layout.Tap!=tap)
            {
                Reset();
                this.width=width; this.height=height; this.scale=scale; this.origin=origin;
                layout=new TouchLayout(width,height,tap);
            }
            Camera=Pause=false;
            lever.Begin();
            steering.Begin();
        }

        internal void Finger(int id,Vector2 position,bool began)
        {
            if(began && layout.OnPause(position)) Pause=true;
            if(began && layout.OnCamera(position)) Camera=true;
            bool pedal=began && layout.OnPedal(position);
            lever.Sample(id,position,began,pedal);
            steering.Sample(id,position,began,!pedal && !layout.NearPause(position));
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

        // Horizontal travel is analogue. Vertical travel has a separate latch and never clears steering.
        void Swipe(ref Controls input)
        {
            Turning=steering.Resolve(out var start,out var p,out bool fresh);
            Steer=0;
            if(!Turning) return;
            if(fresh) { swipeX=anchorX=start.x;anchorY=start.y;jumpLatched=false; }
            float range=layout.SteerRange;
            anchorX=Clamp(anchorX,p.x-range,p.x+range);
            float dx=p.x-anchorX;
            Steer=Sign(dx)*InverseLerp(layout.Mobile?range*.1f:8,range,Abs(dx));
            if(Abs(Steer)>.001f) input.Steer=Steer;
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
            Throttle(ref input);
            Swipe(ref input);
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
        public void Read(Touchscreen screen,float width,float height,float scale,ref Controls input,Vector2 origin=default,float tap=0)
        {
            if(device!=screen) { Reset(); device=screen; }
            if(screen==null) { Reset(); return; }
            Begin(width,height,scale,origin,tap);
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
                        if(!steering.Busy && !layout.OnPedal(start) && !layout.NearPause(start))
                            input.Jump|=JumpStroke(start.x,start.y,point);
                    }
                    else if(steering.Owns(id) && !jumpLatched) input.Jump|=JumpStroke(swipeX,anchorY,point);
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
