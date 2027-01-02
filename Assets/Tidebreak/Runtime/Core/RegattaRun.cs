using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>Persists only unassisted solo records. Cup points are scoped to a three-race sitting.</summary>
    public sealed class Tour
    {
        public readonly int[] Scores=new int[6], Order={0,1,2,3,4,5};
        public int Leg { get; private set; }
        public int First {get; private set;}
        public bool Exhibited { get; private set; }
        // Both cups start on the selected course and stay inside its own set of three.
        public int Venue=>First-First%CourseSpec.CupSize+(First+Leg)%CourseSpec.CupSize;
        public int Position=>Array.IndexOf(Order,0)+1;
        bool posted;

        public void Start(int course)
        {
            First=course; Leg=0;posted=Exhibited=false;
            for(int i=0;i<6;i++) {Scores[i]=0; Order[i]=i;}
        }
        public void Next() { if(posted && Leg<CourseSpec.CupSize-1) {posted=false; Leg++;} }
        public void Add(Race r)
        {
            if(posted || !r.Finished || r.Mode!=Mode.Cup) return;
            posted=true; Exhibited|=r.Assisted;
            foreach(var p in r.Pilots) Scores[p.Id]+=Race.Points[p.Place-1];
            // The latest finish breaks an overall tie.
            Array.Sort(Order,(a,b)=>Scores[a]!=Scores[b]?Scores[b]-Scores[a]:r.Pilots[a].Place-r.Pilots[b].Place);
        }
    }

    /// <summary>Accumulates input edges until consumed by a tick. Pause never advances the model clock.</summary>
    public sealed class RegattaRun
    {
        public readonly Race Race;
        public readonly Story Story;
        public readonly Replay Ghost;
        readonly GhostRecords records;
        public readonly bool DemoGhost;
        public bool UpdatedGhost {get;private set;}
        public float GhostNotice;
        public float Countdown=3;
        public float Lead, Notice, Impact, Flash, SignalValue;
        public bool Auto, Record, Posted, NewStampBest;
        public float StampNotice;
        public Action Stamp;
        int stampMask;
        public Signal Cue;
        public Action<Signal> Event;
        public Action<int> Beep;
        public Action<int> Listen;
        double elapsed;
        bool jumped;
        public float Time=>Race.Time+Lead;

        public RegattaRun(Race race,bool loadPersonal=true) : this(race,loadPersonal?GhostRecords.Local:null) {}

        // Keep a fixed opponent for the entire heat. A new recording only competes from the next start.
        internal RegattaRun(Race race,GhostRecords records)
        {
            Race=race;this.records=records;
            if(race.Mode==Mode.Story) Story=new Story(race.Track);
            if(records!=null && GhostRecords.Allowed(race.Mode))
            {
                Ghost=records.Load(race.Mode,race.Track);
                if(Ghost==null)
                {
                    Ghost=ReferenceGhost.Load(race.Track);
                    DemoGhost=Ghost!=null;
                }
            }
        }

        /// <summary>Account for a countdown edge once, even when an unusually slow frame crosses it.</summary>
        public void Advance(float dt,Controls input,Controls[] crew=null)
        {
            if(Race.Finished) return;
            GhostNotice=Max(0,GhostNotice-dt);
            float budget=dt;
            if(Countdown>0)
            {
                float remaining=Countdown;
                int before=CeilToInt(Countdown);
                Countdown=Max(0,Countdown-dt);
                if(CeilToInt(Countdown)!=before) Beep?.Invoke(CeilToInt(Countdown));
                if(Countdown>0) return;
                budget=Max(0,dt-remaining);
            }
            jumped|=input.Jump;
            elapsed+=budget;
            while(elapsed>=Race.Step-1e-9 && !Race.Finished)
            {
                input.Jump=jumped; jumped=false;
                // The host drives seat zero through the crew array, even between two 120 Hz ticks.
                if(Race.Network && input.Jump && crew!=null && crew.Length>0) crew[0].Jump=true;
                Race.Tick(input,Auto,crew);
                if(crew!=null) for(int i=0;i<crew.Length;i++) crew[i].Jump=false;
                if(Story!=null && Story.Listen(Race.Me,input)) Listen?.Invoke(Story.Chapter);
                elapsed-=Race.Step;
            }
            Lead=Clamp((float)elapsed,0,Race.Step);
            Capture(dt);
        }

        public void Capture(float dt)
        {
            Notice=Max(0,Notice-dt); Impact=Max(0,Impact-2.6f*dt);Flash=Max(0,Flash-2.81f*dt);
            Story?.Advance(dt);
            StampNotice=Max(0,StampNotice-dt);
            // Read the local seat's mask so LAN snapshots and local ticks share the same one-shot feedback.
            if((Race.Me.Stamps&~stampMask)!=0)
            {
                StampNotice=1.3f;
                Stamp?.Invoke();
            }
            stampMask=Race.Me.Stamps;
            while(Race.Events.Count!=0)
            {
                var item=Race.Events.Dequeue(); Event?.Invoke(item.Type);
                // A hull tap gives sound and a directional flash without replacing a gate or lap prompt.
                if(item.Type is Signal.Impact or Signal.Rail or Signal.Contact) Impact=Clamp01(item.Value);
                if(item.Type is Signal.Boost or Signal.Jump or Signal.Splash or Signal.Contact) continue;
                Cue=item.Type;SignalValue=item.Value;
                if(Cue==Signal.Gate||Cue==Signal.Perfect||Cue==Signal.Linked||Cue==Signal.Air) Flash=1;
                Notice=Cue==Signal.Miss?0:Cue==Signal.LastLap?2.5f:1.22f;
            }
        }

        /// <summary>Only compare times for the same layout and competition pool.</summary>
        public static string RecordKey(Mode mode,int stage)=>
            "tb.pb.v2."+(mode==Mode.TimeTrial?"solo.":"race.")+GhostRecords.LayoutKey(stage);

        /// <summary>Only the single crossing writes a record. Exhibition and LAN results cannot overwrite ghosts.</summary>
        public void Post(Tour cup,bool save=true)
        {
            if(Posted||!Race.Finished) return;
            Posted=true;
            if(Race.Mode==Mode.Cup) cup.Add(Race);
            if(!save || Race.Network || Race.Assisted || Story!=null) return;
            Record=(records??GhostRecords.Local).Post(Race,out bool updated);
            UpdatedGhost=updated;
        }
    }
}
