using System;
using UnityEngine;

namespace Tidebreak.Net
{
    /// <summary>Only render state and public race statistics cross the spectator connection.
    /// Never serialize a run, player settings, story replies, room keys, inputs or ghost recordings.</summary>
    [Serializable]
    internal sealed class WatchSnapshot
    {
        internal const int Version=2;
        public string release;
        public string[] names;
        public int version,layout,course,heat,mode,source,tick,filled,bots,difficulty;
        public bool master;
        internal int Skill=>Wire.ReadSkill(difficulty,master);
        public bool started,paused,finished,challenges,presence;
        public float countdown;
        public int[] teamLinks;
        public Boat[] boats;
        public string error="";
        internal static string Request(string code)=>Version.ToString(System.Globalization.CultureInfo.InvariantCulture)+"@"+Wire.Prefix+code;

        [Serializable]
        internal struct Boat
        {
            public int id,skin,lap,next,stamps,score,gates,perfect,jumps,bumps;
            public float s,x,v,side,steer,h,vy,energy,burst,hit,draft,air,coast,finish,fill,strike,age;
            public bool boost,rolling,standIn;

            internal static Boat From(Pilot p)=>new Boat {
                id=p.Id,skin=p.Skin,lap=p.Lap,next=p.Next,stamps=p.Stamps,score=p.Score,
                gates=p.Gates,perfect=p.Perfect,jumps=p.Jumps,bumps=p.Bumps,s=p.S,x=p.X,v=p.V,
                side=p.Side,steer=p.Steer,h=p.H,vy=p.Vy,energy=p.Energy,burst=p.Burst,hit=p.Hit,
                draft=p.Draft,air=p.AirTime,coast=p.Coast,finish=p.Finish,fill=p.ChallengeFill,strike=p.Strike,age=p.StrikeAge,
                boost=p.Boost,rolling=p.Rolling,standIn=p.StandIn
            };

            internal void Apply(Pilot p)
            {
                p.Skin=skin;p.Lap=lap;p.Next=next;p.Stamps=stamps;p.Score=score;
                p.Gates=gates;p.Perfect=perfect;p.Jumps=jumps;p.Bumps=bumps;
                p.S=s;p.X=x;p.V=v;p.Side=side;p.Steer=steer;p.H=h;p.Vy=vy;p.Energy=energy;
                p.Burst=burst;p.Hit=hit;p.Draft=draft;p.AirTime=air;p.Coast=coast;
                p.Finish=finish;p.ChallengeFill=fill;p.Strike=strike;p.StrikeAge=age;p.Boost=boost;p.Rolling=rolling;
                p.StandIn=standIn;
            }

            internal bool Valid(int index,Course track,int laps,int ticks)
            {
                float total=track.Length*laps;
                int limit=track.Lines.Length*laps;
                return id==index && (uint)skin<6 && lap>=1 && lap<=laps && (uint)next<=limit &&
                    (uint)stamps<(1u<<CourseChallenge.Total) && (uint)score<=1_000_000 &&
                    (uint)gates<=limit && (uint)perfect<=gates && (uint)jumps<=ticks && (uint)bumps<=ticks &&
                    s>=0 && s<=total+.01f && Mathf.Abs(x)<=track.Width && v>=0 && v<=108 &&
                    Mathf.Abs(side)<256 && Mathf.Abs(steer)<=1 && h>=0 && h<30 && Mathf.Abs(vy)<100 &&
                    energy>=0 && energy<=100 && burst>=0 && burst<=2 && hit>=0 && hit<=1 &&
                    draft>=0 && draft<=1 && air>=0 && air<=5 && coast>=0 && coast<400 &&
                    finish>=0 && finish<=ticks*Race.Step+.01f && (finish==0 || s>=total-.01f) &&
                    fill>=0 && fill<=1 && Mathf.Abs(strike)<=1 && age>=0 && age<=3;
            }
        }

        internal static WatchSnapshot Capture(RegattaRun run,int course,int heat,bool pause)
        {
            var packet=new WatchSnapshot {presence=true,version=Version,release=Wire.Release,layout=Wire.Version,course=course,heat=heat};
            if(run==null) return packet;
            var race=run.Race;
            packet.names=race.Network?race.Roster?.Slots:null;
            packet.started=true;packet.paused=pause;packet.finished=race.Finished;
            packet.mode=(int)race.Mode;packet.source=race.LocalId;packet.tick=race.Ticks;
            packet.filled=race.Grid.Filled;packet.bots=race.Grid.Bots;
            packet.challenges=race.Challenges;packet.countdown=run.Countdown;
            packet.difficulty=Math.Min(race.Difficulty,Wire.Expert);packet.master=race.Difficulty==Race.Master;
            packet.teamLinks=(int[])race.TeamLinks.Clone();
            packet.boats=new Boat[race.Pilots.Length];
            for(int i=0;i<packet.boats.Length;i++) packet.boats[i]=Boat.From(race.Pilots[i]);
            return packet;
        }

        /// <summary>Check the full field, including compacted LAN grids and solo finishes with opponents still racing.</summary>
        internal bool Valid(Course track)
        {
            if(version!=Version || release!=Wire.Release || layout!=Wire.Version || course!=track.Id || heat<0 || tick<0 ||
               !(countdown>=0 && countdown<=3) || countdown>0 && tick>0 || Skill<0 ||
               (uint)mode>(int)Mode.Story || paused && finished) return false;
            int count=boats?.Length??0,teams=teamLinks?.Length??0;
            if(!started) return !master && !paused && !finished && !challenges && source==0 && tick==0 &&
                count==0 && teams==0 && filled==0 && bots==0 && countdown==0;
            var kind=(Mode)mode;
            bool relay=kind==Mode.Relay,lan=relay || kind==Mode.Versus;
            if((uint)source>=count || count>SeatGrid.Capacity ||
               challenges && (track.Challenges.Length==0 || kind==Mode.Story)) return false;
            var grid=new SeatGrid(filled,bots);
            if(lan)
            {
                if(!grid.Ready(relay) || grid.Count!=count || grid.IsBot(source)) return false;
            }
            else if(source!=0 || filled!=0 || bots!=0 ||
                count!=(kind==Mode.Story || kind==Mode.TimeTrial?1:SeatGrid.Capacity)) return false;
            if(teams!=(relay?count/2:0)) return false;
            for(int i=0;i<teams;i++) if((uint)teamLinks[i]>track.Lines.Length*Race.Laps) return false;
            bool all=true;
            for(int i=0;i<count;i++)
            {
                if(!boats[i].Valid(i,track,kind==Mode.Story?1:Race.Laps,tick)) return false;
                if(boats[i].standIn && (!relay || i==0 || i==source || grid.IsBot(i))) return false;
                all&=boats[i].finish>0;
            }
            return finished==(lan?all:boats[source].finish>0);
        }
    }
}

namespace Tidebreak
{
    public sealed partial class Race
    {
        /// <summary>Apply a validated view to a spectator-owned model. No simulation, events or recording.</summary>
        internal void ApplyWatch(Net.WatchSnapshot view)
        {
            for(int i=0;i<Pilots.Length;i++) view.boats[i].Apply(Pilots[i]);
            if(TeamCount>0) Array.Copy(view.teamLinks,TeamLinks,TeamCount);
            Challenges=view.challenges;
            Rank();Ticks=view.tick;Finished=view.finished;
        }
    }
}
