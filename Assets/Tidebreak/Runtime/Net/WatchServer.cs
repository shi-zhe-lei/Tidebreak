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
            Bad=Failure("malformed");
        static byte[] Failure(string error)=>Encoding.ASCII.GetBytes(Wire.Fail(error));
        readonly object gate=new();
        readonly Window[] sources=new Window[32];
        Window total;
        readonly string request;
        internal readonly string Code;
        volatile byte[] current=Busy;
        long demand;
        int heat=-1,course=-1,tick=-1;
        bool started,paused,finished,challenges;
        float countdown;
        double next,idle;

        internal WatchServer(string code)
        {
            if(!Wire.IsCode(code)) throw new ArgumentException("Expected a six-digit viewing code.",nameof(code));
            Code=code;
            request=WatchSnapshot.Request(code);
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

        /// <summary>The poll contains only a version and a code. There is no join, seat or input message.</summary>
        internal byte[] Read(IPAddress address,string body)
        {
            lock(gate)
            {
                long now=Stopwatch.GetTimestamp();
                if(!Admit(address,now)) return Busy;
                if(body!=request)
                {
                    int bar=body.IndexOf('|');
                    if(bar<1 || !Wire.IsCode(body.Substring(bar+1))) return Bad;
                    return body.EndsWith("|"+Code,StringComparison.Ordinal)?Old:WrongCode;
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
