using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    public enum Mode { Sprint, Cup, TimeTrial, Versus, Relay, Story }
    public enum Signal { Jump, Splash, Ramp, Miss, Perfect, Gate, Air, Skim, Vault, Impact, Rail, LastLap, Finish, Boost, Linked }
    public readonly struct RaceEvent
    {
        public readonly Signal Type;
        public readonly float Value;
        public RaceEvent(Signal type,float value=0) { Type=type; Value=value; }
    }

    /// <summary>Only steering is analogue. Jump means an edge, never an auto-repeat.</summary>
    public struct Controls
    {
        public float Steer;
        public bool Throttle, Brake, Jump, Boost;
    }

    /// <summary>Progress is unwrapped distance along the centre. X is the offset to starboard.</summary>
    [Serializable]
    public sealed class Pilot
    {
        public int Id, Skin;
        public int Stamps;
        public float ChallengeFill;
        public float S, X, V, Side, Steer, H, Vy, Energy=40, Burst, Cooldown, Draft, Stun, Hit;
        public float Top, FirstLap, Finish, AirTime, BoostTime, WakeTime, Coast;
        public int Lap=1, Place, Chain, MaxChain, Score, Gates, Perfect, Jumps, Bumps, Next, Dodges;
        public bool Boost, Rolling;
        public int EventSerial;
        public Signal LastEvent;
        public float EventValue;
        [NonSerialized] internal Controls Plan;

        public Pilot(int id,int skin)
        {
            Id=id; Skin=skin;
            X=id switch {1=>5, 2=>-5, 3=>9, 4=>-9, _=>0};
            S=id switch {1 or 2=>9, 3 or 4=>17, 5=>25, _=>0};
        }
    }

    /// <summary>Fixed-clock race. Neither the camera nor the HUD can advance it.</summary>
    public sealed class Race
    {
        public const int Frequency=120, Laps=2;
        public const float Step=1f/Frequency;
        public static readonly int[] Points={12,9,7,5,3,1};
        public static readonly string[] Names={"YOU","SORA","FINN","NOVA","JUNO","KAITO"};
        static readonly float[] Skill={.798f,.896f,.988f};
        static readonly float[] Attitude={0,.009f,-.024f,.024f,-.009f,-.044f};
        public readonly Course Track;
        public readonly Mode Mode;
        public readonly int Difficulty, LocalId;
        public readonly Pilot[] Pilots, Order;
        public readonly Queue<RaceEvent> Events=new(16);
        public readonly Replay Tape=new();
        internal readonly FinishReplay Recap;
        public int Ticks { get; private set; }
        public float Time=>Ticks*Step;
        public Pilot Me=>Pilots[LocalId];
        public int LapCount=>Mode==Mode.Story?1:Laps;
        public float Total=>Track.Length*LapCount;
        public bool Network=>Mode==Mode.Versus || Mode==Mode.Relay;
        public bool Finished { get; private set; }
        public bool Assisted { get; private set; }
        public bool Challenges { get; private set; }
        public int Links { get; private set; }
        public int LinkTarget=>6+Track.Id*2;
        readonly float[] linkTimes;
        readonly int[] visitors;

        /// <summary>Offline uses a staggered grid. A LAN match starts human crews abreast.</summary>
        public Race(Course track,Mode mode=Mode.Sprint,int skin=0,int difficulty=1,int humans=2,int local=0,bool challenges=true)
        {
            Track=track; Mode=mode; Difficulty=Clamp(difficulty,0,2); LocalId=local;
            Challenges=challenges && track.Challenges.Length>0 && mode!=Mode.Story;
            Pilots=new Pilot[Network ? (mode==Mode.Relay ? 2 : Clamp(humans,2,6)) : mode==Mode.TimeTrial || mode==Mode.Story ? 1 : 6];
            for(int i=0;i<Pilots.Length;i++)
            {
                var p=Pilots[i]=new Pilot(i,(skin+i)%6);
                if(Network) { p.S=0; p.X=(i-(Pilots.Length-1)*.5f)*4.35f; }
            }
            linkTimes=new float[track.Lines.Length*Laps]; visitors=new int[linkTimes.Length];
            Order=(Pilot[])Pilots.Clone();
            Rank(); Tape.Record(Me);
            if(mode!=Mode.Story)
            {
                Recap=new FinishReplay(Pilots.Length,LocalId);
                Recap.Record(this);
            }
        }

        /// <summary>Local pauses can hide optional events. A multiplayer heat takes its rules from the lobby.</summary>
        internal void SetChallenges(bool enabled)
        {
            if(Network) return;
            Challenges=enabled && Track.Challenges.Length>0 && Mode!=Mode.Story;
            if(!Challenges) foreach(var p in Pilots) p.ChallengeFill=0;
        }

        /// <summary>Find the next encounter and its unwrapped distance across the lap seam.</summary>
        public Line Ahead(Pilot p,out float gap)
        {
            var lines=Track.Lines;
            var line=lines[p.Next%lines.Length];
            gap=(p.Next/lines.Length)*Track.Length+line.S-p.S;
            if(p.Next>=lines.Length*LapCount) gap=float.PositiveInfinity;
            return line;
        }

        /// <summary>Preview bends and the next line. Exhibition mode uses the same actuators as a human.</summary>
        public Controls Guide(Pilot p,bool assist)
        {
            var line=Ahead(p,out float gap);
            float error=assist?0:Sin(2.74f*p.Next+5.27f*p.Id);
            int ai=p.Id==0?3:p.Id;
            float bend=Track.Frame(p.S+25).Bend;
            float target=Clamp(bend*720,-7,7)+Sin(Time*.94f+ai*1.8f)*2.7f;
            bool jump=false;
            if (gap<Max(80,p.V*1.9f))
            {
                if (line.Kind==Feature.Boom)
                {
                    bool canJump=assist||error<.38f;
                    float sign=line.X==0?(ai%2==0?-1:1):-Sign(line.X);
                    target=canJump?line.X*.5f:line.X+sign*(line.Radius+3);
                    jump=canJump && gap<p.V*.52f && Abs(line.X-p.X)<line.Radius+1;
                }
                else
                {
                    target=line.X+(assist?0:Sin(p.Id*67+p.Next*17)*2.1f);
                    if (!assist && error>.62f) target=Clamp(-target*.9f+3*error,-10,10);
                    jump=line.Kind==Feature.Air && gap<p.V*.48f && (assist||error<.74f);
                }
            }
            target=Clamp(target,-Track.Width+2.7f,Track.Width-2.7f);
            return new Controls {
                Steer=Clamp((target-p.X-p.Side*.18f)*.175f+p.V*p.V*bend*.0045f,-1,1),
                Throttle=true, Jump=jump,
                Boost=assist ? p.Energy>14 || p.Boost : Sin(Time*.95f+ai*3)>.3f && (p.Energy>24||p.Boost)
            };
        }

        void Notify(Pilot p,Signal type,float value=0)
        {
            if(p.Id==LocalId) Events.Enqueue(new RaceEvent(type,value));
            p.EventSerial++; p.LastEvent=type; p.EventValue=value;
        }

        /// <summary>Finish times take precedence. Insertion sort keeps the small leaderboard allocation-free.</summary>
        void Rank()
        {
            static bool Leads(Pilot a,Pilot b)
            {
                if (a.Finish>0 && b.Finish>0) return a.Finish<b.Finish;
                if (a.Finish>0) return true;
                if (b.Finish>0) return false;
                return a.S>b.S || (a.S==b.S && a.Id<b.Id);
            }
            for(int i=1;i<Order.Length;i++)
            {
                var p=Order[i]; int j=i;
                while(j>0 && Leads(p,Order[j-1])) { Order[j]=Order[j-1]; j--; }
                Order[j]=p;
            }
            for(int i=0;i<Order.Length;i++) Order[i].Place=i+1;
        }

        void Hurt(Pilot p,bool wall)
        {
            if(p.Stun>0 || p.Finish>0) return;
            p.Stun=wall ? .68f : 1.1f; p.Hit=.38f; p.Bumps++; p.Chain=0; p.Burst=0;
            p.V*=wall ? .8f : .56f; p.Energy=Max(0,p.Energy-(wall?5:13));
            p.Boost=false;
            Notify(p,wall?Signal.Rail:Signal.Impact);
        }

        /// <summary>Each unique gate has a four-second window per lap, shared only by this pair.</summary>
        void Link(Pilot p)
        {
            if(Mode!=Mode.Relay) return;
            int k=p.Next;
            if(visitors[k]==0)
            {
                visitors[k]=p.Id+1; linkTimes[k]=Time;
                var other=Pilots[1-p.Id];
                other.Energy=Min(100,other.Energy+10);
            }
            else if(visitors[k]!=p.Id+1 && Time-linkTimes[k]<=4)
            {
                Links++;
                foreach(var mate in Pilots)
                {
                    mate.Energy=Min(100,mate.Energy+22); mate.Score+=300;
                    mate.Burst=1.15f;
                    Notify(mate,Signal.Linked,Links);
                }
            }
        }

        /// <summary>Resolve contact at the interpolated crossing, never a nearest-frame proximity test.</summary>
        void Cross(Pilot p,Line line,float x,float h)
        {
            // The listening route keeps only the blue markers. There is no compulsory jump.
            if(Mode==Mode.Story && line.Kind!=Feature.Gate) return;
            float dx=Abs(x-line.X);
            bool inside=dx<=line.Radius;
            if (line.Kind==Feature.Boom)
            {
                if(inside && h<1.68f) Hurt(p,false);
                else if(inside || dx<line.Radius+1.9f)
                {
                    p.Energy=Min(100,p.Energy+16); p.Dodges++; p.Score+=175;
                    Notify(p,inside?Signal.Vault:Signal.Skim,175);
                }
                return;
            }
            if (line.Kind==Feature.Ramp)
            {
                if(inside && h<1.5f)
                {
                    p.Vy=18; p.H=1.35f; p.Cooldown=1.46f; p.Rolling=true; p.Jumps++;
                    p.Burst=.8f; p.Energy=Min(100,p.Energy+14); p.Score+=250;
                    Notify(p,Signal.Ramp,250);
                }
                return;
            }
            bool air=line.Kind==Feature.Air;
            if(inside && (air?h>=2.2f:h<5.5f))
            {
                bool clean=dx<=1.95f;
                p.Gates++; p.Chain++; p.MaxChain=Max(p.Chain,p.MaxChain);
                if(clean) p.Perfect++;
                int score=(air?400:clean?200:100)+Min(8,p.Chain-1)*25;
                p.Score+=score; p.Energy=Min(100,p.Energy+(air?40:clean?30:21));
                p.Burst=air?1.1f:clean ? .62f : .36f;
                Notify(p,air?Signal.Air:clean?Signal.Perfect:Signal.Gate,score);
                Link(p);
            }
            else { p.Chain=0; Notify(p,Signal.Miss); }
        }

        /// <summary>Forces are in track space. Inside lines save distance, banked turns cost lateral grip.</summary>
        void Drive(Pilot p)
        {
            const float dt=Step;
            if(p.Finish>0)
            {
                p.V=Max(0,p.V-16*dt); p.Coast+=p.V*dt;
                p.H=Max(0,p.H-7*dt); p.Steer*=.94f; p.Rolling=false;
                return;
            }
            var u=p.Plan;
            float start=p.S,x0=p.X,h0=p.H;
            var turn=Track.Frame(p.S).Bend;
            p.Cooldown=Max(0,p.Cooldown-dt); p.Hit=Max(0,p.Hit-dt); p.Stun=Max(0,p.Stun-dt);
            p.Burst=Max(0,p.Burst-dt);
            bool wake=false;
            foreach(var other in Pilots)
            {
                float gap=other.S-p.S;
                if(other.Finish==0 && gap>3 && gap<42 && Abs(other.X-p.X)<3.8f && p.H<1 && p.V>25)
                    wake=true;
            }
            p.Draft=Clamp01(p.Draft+(wake ? 2.4f : -3.4f)*dt);
            if(wake) p.WakeTime+=dt;
            float steering=Clamp(u.Steer,-1,1);
            p.Steer=Lerp(p.Steer,steering,1-Exp(-dt*(Abs(steering)>.01f?12:16)));
            bool boosting=u.Boost && !u.Brake && p.Energy>(p.Boost ? .25f : 4) && p.Hit<=0;
            if(boosting && !p.Boost) Notify(p,Signal.Boost);
            p.Boost=boosting;
            if (boosting) { p.Energy=Max(0,p.Energy-27*dt); p.BoostTime+=dt; }
            else p.Energy=Min(100,p.Energy+dt*(p.Draft*8+(p.H<.5f?1.6f:0)));

            // Opponents never read the player's speed or teleport to catch up.
            float governor=!Network && p.Id!=0 ?
                Skill[Difficulty]+Attitude[p.Id]+Sin(Time*.64f+p.Id*3)*.022f : 1;
            float cruise=(u.Brake?28:u.Throttle?67:53)*governor;
            float speed=cruise+(p.Boost?25:0)+(p.Burst>0?13:0)+p.Draft*3.5f
                -Min(.18f,Abs(turn)*5)*Max(0,p.V-24)-Abs(p.Steer)*2;
            float dv=(speed-p.V)*(p.V<32 ? .86f : u.Brake ? 2.8f : p.Boost||p.Burst>0 ? 2.1f : 1.12f);
            p.V=Clamp(p.V+Clamp(dv,-52,p.Hit>0?4:36)*dt,0,108);
            p.Top=Max(p.Top,p.V);
            float drift=turn*p.V*p.V*(u.Brake ? .36f : .92f);
            p.Side+=((p.Steer*(u.Brake?28:25)*Min(1,.37f+p.V/31)-p.Side)*(p.H>.05f?4.6f:7.6f)-drift)*dt;
            p.X+=p.Side*dt;
            float rail=Track.Width-1.22f;
            if(Abs(p.X)>rail)
            {
                p.X=Sign(p.X)*rail;
                if(Abs(p.Side)>3.5f) Hurt(p,true);
                p.Side=-Sign(p.X)*Max(5,Abs(p.Side)*.52f);
            }
            if (u.Jump && p.H<=0 && p.Cooldown<=0 && p.V>8)
            {
                p.Vy=14.2f; p.Cooldown=1.05f; p.Jumps++; Notify(p,Signal.Jump);
            }
            if(p.H>0 || p.Vy>0)
            {
                p.AirTime+=dt;
                p.H+=p.Vy*dt-13*dt*dt; p.Vy-=26*dt;
                if(p.H<=0)
                {
                    p.H=0; p.Vy=0; p.Rolling=false; Notify(p,Signal.Splash,p.AirTime); p.AirTime=0;
                }
            }
            p.S+=p.V*dt/Clamp(1-p.X*turn,.84f,1.17f);
            while(p.Next<Track.Lines.Length*LapCount)
            {
                var row=Ahead(p,out float remaining);
                if(remaining>0) break;
                float f=Clamp01(1+remaining/Max(.0001f,p.S-start));
                Cross(p,row,Lerp(x0,p.X,f),Lerp(h0,p.H,f));
                p.Next++;
            }
            if(Challenges && (Network || p.Id==LocalId)) CourseChallenge.Observe(Track,p,start,x0,h0);
            if(p.S>=p.Lap*Track.Length)
            {
                float time=Time-dt+dt*(p.Lap*Track.Length-start)/(p.S-start);
                if(p.Lap==LapCount)
                {
                    p.Finish=time; p.S=Total; p.Boost=false; Notify(p,Signal.Finish);
                }
                else { p.FirstLap=time; p.Lap++; Notify(p,Signal.LastLap,time); }
            }
        }

        /// <summary>Soft side contacts cost position. Crewmates can line up through the same narrow gate.</summary>
        void Contacts()
        {
            if(Mode==Mode.Relay) return;
            for(int i=0;i<Pilots.Length;i++) for(int j=0;j<i;j++)
            {
                var a=Pilots[i]; var b=Pilots[j];
                if(a.Finish>0||b.Finish>0||Abs(a.H-b.H)>1.6f||Abs(a.S-b.S)>4.3f) continue;
                float gap=a.X-b.X;
                if(Abs(gap)>=3.9f) continue;
                float shove=Sign(gap)*Min(.18f,(3.9f-Abs(gap))*.23f);
                float edge=Track.Width-1.22f;
                a.X=Clamp(a.X+shove,-edge,edge); b.X=Clamp(b.X-shove,-edge,edge);
                a.Side+=shove*1.3f; b.Side-=shove*1.3f;
            }
        }

        /// <summary>One 120 Hz tick. In a room only the host calls this method.</summary>
        public void Tick(Controls input=default,bool assist=false,Controls[] crew=null)
        {
            if(Finished) return;
            if(Network && (crew==null || crew.Length<Pilots.Length))
                throw new ArgumentException("Missing crew controls.",nameof(crew));
            Ticks++;
            if(!Network && assist) Assisted=true;
            foreach(var p in Pilots)
                p.Plan=Network ? crew[p.Id] : p.Id>0 ? Guide(p,false) : assist ? Guide(p,true) : input;
            foreach(var p in Pilots) Drive(p);
            Contacts(); Rank();
            if(!Network && (Ticks%12==0 || Me.Finish>0)) Tape.Record(Me);
            Finished=Network ? Order[Order.Length-1].Finish>0 : Me.Finish>0;
            Recap?.Record(this);
        }

        /// <summary>Apply a full authority snapshot. Drop stale packets and play each feedback cue at most once.</summary>
        public void Receive(Pilot[] snapshot,int tick,int links,bool ended)
        {
            if(!Network || tick<Ticks || snapshot==null || snapshot.Length!=Pilots.Length) return;
            for(int i=0;i<snapshot.Length;i++)
                if(snapshot[i]==null || snapshot[i].Id!=i || snapshot[i].Skin<0 || snapshot[i].Skin>5) return;
            int serial=Me.EventSerial;
            for(int i=0;i<snapshot.Length;i++) Order[i]=Pilots[i]=snapshot[i];
            Rank(); Ticks=tick; Links=links; Finished=ended;
            Recap?.Record(this);
            if(Me.EventSerial>serial) Events.Enqueue(new RaceEvent(Me.LastEvent,Me.EventValue));
        }
    }
}
