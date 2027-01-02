using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>
    /// Keep six seconds of poses for every boat, ending when this pilot crosses the line.
    /// An early finisher on a LAN can wait for the last guest without losing their own finish.
    /// </summary>
    internal sealed class FinishReplay
    {
        internal const float Duration=6;
        const int Stride=2;
        const int Capacity=(int)Duration*Race.Frequency/Stride+4;
        readonly struct Pose
        {
            readonly float s,x,v,side,steer,h,vy,burst,air,strike,age,energy;
            readonly int skin,serial;
            readonly Signal signal;
            readonly bool boost,rolling;

            public Pose(Pilot p,bool local)
            {
                s=p.S+(local?0:p.Coast); x=p.X; v=p.V; side=p.Side; steer=p.Steer;
                h=p.H; vy=p.Vy; burst=p.Burst; air=p.AirTime; skin=p.Skin;
                strike=p.Strike;age=p.StrikeAge;energy=p.Energy;
                serial=p.EventSerial; signal=p.LastEvent; boost=p.Boost; rolling=p.Rolling;
            }

            /// <summary>Interpolate positions and velocities, but keep event edges discrete.</summary>
            public void Show(Pilot actor,in Pose next,float a)
            {
                actor.S=Lerp(s,next.s,a);actor.X=Lerp(x,next.x,a);actor.V=Lerp(v,next.v,a);
                actor.Energy=Lerp(energy,next.energy,a);
                actor.Side=Lerp(side,next.side,a);actor.Steer=Lerp(steer,next.steer,a);
                actor.H=Lerp(h,next.h,a);actor.Vy=Lerp(vy,next.vy,a);actor.Burst=Lerp(burst,next.burst,a);
                actor.AirTime=rolling==next.rolling?Lerp(air,next.air,a):a<1?air:next.air;
                actor.Skin=skin;actor.Boost=a<1?boost:next.boost;actor.Rolling=a<1?rolling:next.rolling;
                actor.Strike=a<1?strike:next.strike;
                actor.StrikeAge=strike==next.strike && age<=next.age?Lerp(age,next.age,a):a<1?age:next.age;
                actor.EventSerial=a<1?serial:next.serial;actor.LastEvent=a<1?signal:next.signal;
            }
        }

        readonly Pose[] poses;
        readonly int[] ticks=new int[Capacity];
        readonly int focus;
        int first,count;
        bool sealedAtFinish;
        public readonly Pilot[] Boats;
        public Pilot Me=>Boats[focus];
        public float Time {get;private set;}
        public float Clock {get;private set;}
        public float Crossing {get;private set;}
        public bool Ready=>sealedAtFinish && count>1 && Crossing-ticks[first]*Race.Step>=Duration-.001f;
        public bool Paused,Chase;

        public FinishReplay(int boats,int local)
        {
            focus=local;
            poses=new Pose[boats*Capacity];
            Boats=new Pilot[boats];
            for(int i=0;i<boats;i++) Boats[i]=new Pilot(i,0);
        }

        int Slot(int index)=>(first+index)%Capacity;

        /// <summary>Hosts sample at 60 Hz. Guests record the authoritative ticks they receive, without resimulating.</summary>
        public void Record(Race race)
        {
            if(sealedAtFinish) return;
            bool finish=race.Me.Finish>0;
            int tick=race.Ticks;
            if(count>0 && tick-ticks[Slot(count-1)]<(finish?1:Stride)) return;
            if(count==Capacity) {first=Slot(1);count--;}
            int at=Slot(count++);
            if(finish)
            {
                sealedAtFinish=true;
                Crossing=race.Me.Finish;
                tick=Min(tick,CeilToInt(Crossing*Race.Frequency));
            }
            ticks[at]=tick;
            for(int i=0;i<Boats.Length;i++) poses[at*Boats.Length+i]=new Pose(race.Pilots[i],i==focus);
        }

        public void Restart(bool steady)
        {
            Paused=false;Chase=steady;Seek(0);
        }

        /// <summary>Scrub with a binary search over the circular timeline. Live pilots are never touched.</summary>
        public void Seek(float elapsed)
        {
            if(!Ready) return;
            Clock=Clamp(elapsed,0,Duration);
            Time=Crossing-(Duration-Clock);
            float tick=Time*Race.Frequency;
            int a=0,b=count-1;
            while(b-a>1)
            {
                int middle=(a+b)/2;
                if(ticks[Slot(middle)]<=tick) a=middle;
                else b=middle;
            }
            int left=Slot(a),right=Slot(b);
            float blend=Clock>=Duration?1:InverseLerp(ticks[left],ticks[right],tick);
            for(int i=0;i<Boats.Length;i++)
                poses[left*Boats.Length+i].Show(Boats[i],poses[right*Boats.Length+i],blend);
        }
    }
}
