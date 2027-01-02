#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Tidebreak.Net
{
    /// <summary>Read-only publication. A worker never touches Unity, the host's simulation or a spectator seat.</summary>
    internal sealed class WatchServer
    {
        static readonly byte[] Busy=Failure("busy"),WrongCode=Failure("code"),Old=Failure("version"),
            Bad=Failure("malformed"),Left=Failure("left"),Closed=Failure("closed");
        static byte[] Failure(string error)=>Encoding.ASCII.GetBytes(Wire.Fail(error));
        readonly object gate=new();
        readonly Window[] sources=new Window[32];
        readonly string[] viewers=new string[32];
        readonly double[] expiry=new double[32];
        readonly Departures departures=new();
        readonly Func<double> clock;
        double anonymousUntil;
        bool closed;
        Window total;
        readonly string request;
        internal readonly string Code;
        volatile byte[] current=Busy;
        long demand;
        int heat=-1,course=-1,tick=-1;
        bool started,paused,finished,challenges;
        float countdown;
        double next,idle;

        internal WatchServer(string code,Func<double> seconds=null)
        {
            if(!Wire.IsCode(code)) throw new ArgumentException("Expected a six-digit viewing code.",nameof(code));
            Code=code;
            request=WatchSnapshot.Request(code);
            clock=seconds??(()=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency);
        }

        /// <summary>Each viewer gets its own random identity, even when several share one IP address.</summary>
        internal int Viewers
        {
            get
            {
                lock(gate)
                {
                    double now=clock();
                    int count=0;
                    for(int i=0;i<viewers.Length;i++)
                        if(viewers[i]!=null && expiry[i]>now) count++;
                    return count;
                }
            }
        }

        /// <summary>Viewers in their first poll have no identity. They still need time to receive a terminal reply.</summary>
        internal bool Close()
        {
            lock(gate)
            {
                bool linger=anonymousUntil>clock() || Viewers>0;
                closed=true;
                Array.Clear(viewers,0,viewers.Length);
                current=Closed;
                return linger;
            }
        }

        /// <summary>Keep the per-source budget bounded even when many phones come and go.</summary>
        struct Window
        {
            public IPAddress Address;
            public long End;
            int count;
            public bool Admit(long now,int limit)
            {
                if(now>=End) { End=now+Stopwatch.Frequency;count=0; }
                if(count>=limit) return false;
                count++;
                return true;
            }
        }

        bool Admit(IPAddress address,long now)
        {
            int index=-1;
            for(int i=0;i<sources.Length;i++)
            {
                if(address.Equals(sources[i].Address)) { index=i;break; }
                if(index<0 && sources[i].End<=now) index=i;
            }
            if(index<0) return false;
            sources[index].Address=address;
            return sources[index].Admit(now,48) && total.Admit(now,160);
        }

        /// <summary>Require the exact viewer protocol and release before accepting polls, presence or departures.
        /// No endpoint here can reserve a seat or forward control input.</summary>
        internal byte[] Read(IPAddress address,string body)
        {
            lock(gate)
            {
                if(closed) return Closed;
                long now=Stopwatch.GetTimestamp();
                if(!Admit(address,now)) return Busy;
                double seconds=clock();
                if(body==request) anonymousUntil=seconds+8;
                else
                {
                    string[] fields=body.Split('|');
                    if(fields.Length<2 || fields.Length>4 || fields[0].Length==0 ||
                        !Wire.IsCode(fields[1]) || fields.Length>=3 && !Departures.Token(fields[2]) ||
                        fields.Length==4 && fields[3]!="bye") return Bad;
                    if(fields[1]!=Code) return WrongCode;
                    if(fields.Length==2 || !body.StartsWith(request+"|",StringComparison.Ordinal)) return Old;
                    string id=fields[2];
                    int index=Array.IndexOf(viewers,id);
                    if(fields.Length==4)
                    {
                        departures.Record(id,seconds);
                        if(index>=0) viewers[index]=null;
                        return Left;
                    }
                    if(index<0)
                    {
                        if(departures.Recent(id,seconds)) return Left;
                        for(int i=0;i<viewers.Length;i++)
                            if(viewers[i]==null || expiry[i]<=seconds) { index=i;break; }
                        if(index<0) return Busy;
                        viewers[index]=id;
                    }
                    expiry[index]=seconds+8;
                }
                Interlocked.Exchange(ref demand,now+Stopwatch.Frequency);
                return current;
            }
        }

        /// <summary>Phase changes are immediate. Moving frames cost at most 20 encodes/s across all viewers.
        /// Without polls retain one recent sample per second. Frozen and waiting scenes reuse their last frame.</summary>
        internal void Publish(RegattaRun run,Course venue,int number,bool pause,double now)
        {
            var race=run?.Race;
            int id=race?.Track.Id??venue?.Id??0;
            bool live=race!=null,done=race?.Finished??false,halted=live && !done && pause;
            bool changed=heat!=number || course!=id || started!=live || paused!=halted || finished!=done ||
                         challenges!=(race?.Challenges??false);
            if(!changed && (!live || now<next || tick==race.Ticks && countdown==run.Countdown ||
                now<idle && Interlocked.Read(ref demand)<Stopwatch.GetTimestamp())) return;
            var state=WatchSnapshot.Capture(run,id,number,halted);
            current=Encoding.UTF8.GetBytes(JsonUtility.ToJson(state));
            heat=number;course=id;started=live;finished=done;paused=halted;
            challenges=state.challenges;tick=state.tick;countdown=state.countdown;
            next=now+.05;idle=now+1;
        }
    }
}
#endif
