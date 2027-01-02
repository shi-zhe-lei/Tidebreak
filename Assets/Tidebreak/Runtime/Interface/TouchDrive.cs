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
        public readonly Vector2 Pedal,Pause;
        public const float PauseSize=53;
        public readonly float Edge;
        public readonly float PedalRadius,Travel;
        readonly float width;

        public TouchLayout(float width,float height)
        {
            this.width=width;
            bool portrait=height>width;
            Edge=Max(28,Padding(width)*.66f);
            Pause=P(width-Edge-24,portrait?60:72);
            PedalRadius=portrait?54:62;
            Travel=portrait?80:94;
            Pedal=P(width-(portrait?88:105),height-(portrait?156:178));
        }

        public static float SpeedY(float height,bool portrait)=>height-(portrait?388:395);

        public bool OnPedal(Vector2 point)
        {
            float y=Clamp(point.y,Pedal.y-Travel,Pedal.y+Travel);
            float radius=PedalRadius+7;
            return (point-P(Pedal.x,y)).sqrMagnitude<=radius*radius;
        }

        public bool OnPause(Vector2 point)=>Abs(point.x-Pause.x)<=PauseSize*.5f && Abs(point.y-Pause.y)<=PauseSize*.5f;
        public bool NearPause(Vector2 point)=>point.x>width-141 && point.y<124;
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
        float anchorX,anchorY;
        const float JumpTravel=64;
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
            Pause=Held=Brake=Requested=Turning=cancelled=jumpLatched=false;
            Lift=Steer=0;
        }

        /// <summary>A rotation or resize must not reinterpret old touches as new commands.</summary>
        internal void Begin(float width,float height,float scale=1,Vector2 origin=default)
        {
            if(width!=this.width || height!=this.height || scale!=this.scale || origin!=this.origin)
            {
                Reset();
                this.width=width; this.height=height; this.scale=scale; this.origin=origin;
                layout=new TouchLayout(width,height);
            }
            Pause=false;
            lever.Begin();
            steering.Begin();
        }

        internal void Finger(int id,Vector2 position,bool began)
        {
            if(began && layout.OnPause(position)) Pause=true;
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

        // Horizontal travel is analogue. Vertical travel has a separate latch and never clears steering.
        void Swipe(ref Controls input)
        {
            Turning=steering.Resolve(out var start,out var p,out bool fresh);
            Steer=0;
            if(!Turning) return;
            if(fresh) { anchorX=start.x;anchorY=start.y;jumpLatched=false; }
            anchorX=Clamp(anchorX,p.x-88,p.x+88);
            float dx=p.x-anchorX;
            Steer=Sign(dx)*InverseLerp(8,88,Abs(dx));
            if(Abs(Steer)>.001f) input.Steer=Steer;
            if(jumpLatched)
            {
                anchorY=Min(anchorY,p.y);
                if(p.y-anchorY>=46) { jumpLatched=false;anchorY=p.y; }
            }
            else
            {
                anchorY=Max(anchorY,p.y);
                if(anchorY-p.y>=JumpTravel) { jumpLatched=true;anchorY=p.y;input.Jump=true; }
            }
        }

        internal void Apply(ref Controls input)
        {
            Throttle(ref input);
            Swipe(ref input);
        }

        /// <summary>Read each contact once. Even when movement and press arrive together, capture at touchdown.</summary>
        public void Read(Touchscreen screen,float width,float height,float scale,ref Controls input,Vector2 origin=default)
        {
            if(device!=screen) { Reset(); device=screen; }
            if(screen==null) { Reset(); return; }
            Begin(width,height,scale,origin);
            foreach(var touch in screen.touches)
            {
                bool began=touch.press.wasPressedThisFrame;
                bool down=touch.press.isPressed;
                if(!down)
                {
                    if(!screen.wasUpdatedThisFrame || touch.phase.ReadValue()!=Phase.Ended) continue;
                    // The very first poll has no button history. A short flick can have started
                    // and ended between polls, so compare the slot with its previous sample.
                    var previous=touch.phase.ReadValueFromPreviousFrame();
                    began|=previous==Phase.None || previous==Phase.Canceled ||
                        previous==Phase.Ended && touch.startTime.ReadValue()!=touch.startTime.ReadValueFromPreviousFrame();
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
                        if(!steering.Busy && !layout.OnPedal(start) && !layout.NearPause(start))
                            input.Jump|=start.y-point.y>=JumpTravel;
                    }
                    else if(steering.Owns(id) && !jumpLatched) input.Jump|=anchorY-point.y>=JumpTravel;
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
