using static UnityEngine.Mathf;

namespace Tidebreak
{
    public sealed partial class Race
    {
        /// <summary>Steer toward the upcoming apex, leaving enough time to line up the next reward.
        /// All distances use the boat's own progress. No adjustment depends on rank or the player's inputs.</summary>
        Controls MasterGuide(Pilot p)
        {
            if(p.Finish>0) return default;
            var line=Ahead(p,out float gap);
            float speed=Max(30,p.V);
            float near=Track.BendAt(p.S+speed*.11f);
            float apex=Track.BendAt(p.S+speed*.42f);
            float exit=Track.BendAt(p.S+speed*.84f);
            float bend=.24f*near+.52f*apex+.24f*exit;
            float limit=Track.Width-2.8f;
            // Deterministic preferences vary the lines and reserve of the five rivals.
            // A later turn-in trades gate alignment for more time on the inside of bends.
            float attack=(p.Id*3%5)*.25f;
            float lane=(p.Id%2==0?1:-1)*Lerp(.34f,1.42f,attack);
            float target=Clamp(bend*Lerp(760,2_050,attack)+lane,-limit,limit);
            float eta=gap*Clamp(1-p.X*near,.84f,1.17f)/speed;
            bool jump=false;
            float approach=0;
            if(eta<2)
            {
                bool boom=line.Kind==Feature.Boom;
                bool air=line.Kind==Feature.Air;
                float aim=line.X+lane;
                if(boom)
                {
                    // A jump or a previous ramp can leave the boat unable to jump again.
                    // Clear the end of the barrier when the predicted landing comes too early.
                    float height=p.H+(p.Vy-13*eta)*eta;
                    bool skim=p.Cooldown>eta-.18f && height<1.9f;
                    if(skim) aim=line.X+(line.X>=0?-1:1)*(line.Radius+1);
                    else aim=Clamp(target,line.X-line.Radius+1,line.X+line.Radius-1);
                }
                if(air || boom)
                    jump=eta<(air?.49f:.44f) && p.Cooldown<=0 && p.H<=0 &&
                        (air || Abs(p.X+p.Side*.16f-line.X)<line.Radius+1.5f);
                float lateral=Abs(aim-p.X-p.Side*.18f);
                float lead=Clamp(.78f-.38f*attack+lateral/(17+5*attack),.82f-.26f*attack,1.8f-.28f*attack);
                approach=1-InverseLerp(lead-.24f,lead+.22f,eta);
                target=Lerp(target,aim,approach);
            }

            target=TrafficLine(p,target,approach,limit,attack);
            // Anticipate rudder lag and compensate for the loss of lateral grip in the air.
            float drift=near*p.V*p.V*.92f/(25*(p.H>.05f?4.6f:7.6f));
            float steer=(target-p.X-p.Side*.19f)*.223f+drift;
            bool sprint=Total-p.S<speed*2.4f;
            bool recharge=eta<.85f && line.Kind!=Feature.Ramp;
            bool sharp=Abs(apex)>.010f && Abs(steer)>.83f;
            bool spend=sprint || recharge || (!sharp && (p.Burst<=0 || p.V<74+20*attack));
            return new Controls {
                Throttle=true,Steer=Clamp(steer,-1,1),Jump=jump,
                Boost=p.V>29 && spend && (p.Boost || p.Energy>(sprint || recharge?4:17-10*attack))
            };
        }

        /// <summary>Follow a nearby wake on an open straight, then leave space for the pass.
        /// A relay partner shares gates without hull contact and never needs an avoidance manoeuvre.</summary>
        float TrafficLine(Pilot p,float target,float approach,float limit,float attack)
        {
            Pilot next=null;
            float distance=41;
            foreach(var other in Pilots)
            {
                float gap=other.S-p.S;
                if(gap<=0 || gap>=distance || other.Finish>0 || Abs(other.H-p.H)>1.6f ||
                    Mode==Mode.Relay && other.Id==MateOf(p.Id)) continue;
                if(Abs(other.X-p.X)>7) continue;
                next=other;
                distance=gap;
            }
            if(next==null) return target;
            float separation=p.X-next.X;
            if(distance>13)
            {
                if(Abs(target-p.X)<5 && Abs(separation)<5)
                    target=Lerp(target,next.X,(.86f-.65f*attack)*(1-approach));
            }
            else if(Abs(separation)<4.6f)
            {
                float side=Abs(separation)>.6f?Sign(separation):p.Id%2==0?-1:1;
                if(Abs(next.X+side*4.6f)>limit) side=-side;
                float pass=Clamp(next.X+side*4.6f,-limit,limit);
                if((target-pass)*side<0)
                    target=Lerp(target,pass,(1-.83f*approach)*InverseLerp(13,7,distance));
            }
            return target;
        }
    }
}
