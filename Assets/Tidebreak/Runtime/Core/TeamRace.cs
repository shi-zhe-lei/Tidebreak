using System;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    public sealed partial class Race
    {
        public readonly SeatGrid Grid;
        public readonly int[] TeamLinks;
        public int TeamCount=>TeamLinks.Length;
        public int Links=>TeamCount==0?0:TeamLinks[TeamOf(LocalId)];
        public int LinkTarget=>6+Track.Id*2;

        /// <summary>Simulation teams are compact. Display labels use Grid.Team to preserve the lobby letter.</summary>
        public int TeamOf(int id)=>Mode==Mode.Relay?id/2:-1;
        public int MateOf(int id)=>Mode==Mode.Relay?id^1:-1;
        public bool IsAlly(int id)=>Mode==Mode.Relay && id==MateOf(LocalId);
        /// <summary>The heat grid stays frozen. A relay pilot can hand the same boat to the host's AI.</summary>
        internal bool ComputerControlled(int index)=>Grid.IsBot(index) ||
            Mode==Mode.Relay && (uint)index<Pilots.Length && Pilots[index].StandIn;

        /// <summary>The team clock stops with the second finisher. Zero denotes an incomplete pair.</summary>
        public float TeamTime(int team)
        {
            float a=Pilots[2*team].Finish,b=Pilots[2*team+1].Finish;
            return a>0 && b>0?Max(a,b):0;
        }

        /// <summary>Qualified crews race the clock. Below target, each extra link takes precedence over time.</summary>
        public int TeamPlace(int team)
        {
            int place=1;
            int links=Min(TeamLinks[team],LinkTarget);
            float time=TeamTime(team);
            for(int i=0;i<TeamCount;i++)
            {
                int other=Min(TeamLinks[i],LinkTarget);
                if(other!=links) { if(other>links) place++; continue; }
                float finish=TeamTime(i);
                // The original seat order breaks exact ties so two crews never share a results row.
                if(finish==time ? i<team : finish>0 && (time<=0 || finish<time)) place++;
            }
            return place;
        }

        struct LinkGate
        {
            public int Visits;
            public double First;
        }
        readonly LinkGate[] linkGates;

        /// <summary>Next includes the lap. Compare fractional physics ticks so a four-second boundary stays exact.</summary>
        void Link(Pilot p,float fraction)
        {
            int team=TeamOf(p.Id);
            ref var gate=ref linkGates[team*Track.Lines.Length*Laps+p.Next];
            int bit=1<<(p.Id&1);
            if((gate.Visits&bit)!=0) return;
            double crossing=Ticks-1d+fraction;
            gate.Visits|=bit;
            if(gate.Visits!=3)
            {
                gate.First=crossing;
                var mate=Pilots[MateOf(p.Id)];
                mate.Energy=Min(100,mate.Energy+10);
                return;
            }
            if(Math.Abs(crossing-gate.First)>4*Frequency) return;
            int count=++TeamLinks[team];
            for(int i=team*2;i<team*2+2;i++)
            {
                var mate=Pilots[i];
                mate.Energy=Min(100,mate.Energy+22);
                mate.Score+=300;
                mate.Burst=1.15f;
                Notify(mate,Signal.Linked,count);
            }
        }

        /// <summary>Solo and host-owned bots read only the previous poses, never a human's commands.</summary>
        Controls BotGuide(Pilot p)
        {
            if(Mode!=Mode.Relay) return Difficulty==Master?MasterGuide(p):Guide(p,false);
            var mate=Pilots[MateOf(p.Id)];
            // In a bot pair one pilot chooses a racing line and the other concentrates on matching gates.
            bool lead=ComputerControlled(mate.Id) && p.Id<mate.Id;
            var input=Difficulty==Master?MasterGuide(p):Guide(p,!lead);
            if(mate.Finish>0 || p.Finish>0) return input;
            float ahead=p.S-mate.S;
            if(ahead>20)
            {
                input.Boost=false;
                if(ahead>42) input.Throttle=false;
                if(ahead>78)
                {
                    var line=Ahead(p,out float gap);
                    input.Brake=gap>Max(80,p.V*1.4f) || line.Kind==Feature.Gate;
                }
            }
            else if(ahead< -20) input.Boost=p.Energy>4 || p.Boost;
            return input;
        }
    }
}
