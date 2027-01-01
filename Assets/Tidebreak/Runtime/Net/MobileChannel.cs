#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;

namespace Tidebreak.Net
{
    /// <summary>Ephemeral single-phone link. Socket workers and the desktop only exchange bounded snapshots.</summary>
    internal sealed class MobileChannel
    {
        internal const int MaxFrame=128*1_024;
        const string Gone="gone|0|0|", Busy="busy|0|0|", Waiting="pending|0|0|";
        static int nextEpoch;
        readonly object gate=new();
        readonly Departures departures=new();
        readonly Func<double> clock;
        string token,code="",settings="",outgoing="";
        int epoch,presented,sequence,ack,departedEpoch;
        bool connected,preview,closed;
        byte[] frame;
        double deadline;

        internal MobileChannel(Func<double> seconds=null)
        {
            clock=seconds??(()=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency);
        }

        internal int Epoch { get { lock(gate) return epoch; } }
        /// <summary>Matches the last phone that explicitly said goodbye, excluding local revocation and timeouts.</summary>
        internal int DepartedEpoch { get { lock(gate) return departedEpoch; } }
        internal string Code { get { lock(gate) { presented=epoch;return code; } } }
        internal bool Pending { get { lock(gate) return token!=null && !connected; } }
        internal bool Connected { get { lock(gate) return connected; } }
        internal bool Preview
        {
            get { lock(gate) return preview; }
            set { lock(gate) SetPreview(epoch,value); }
        }
        internal string Settings { get { lock(gate) return settings; } }
        internal int Ack { get { lock(gate) return ack; } }

        void Reset()
        {
            token=null;
            code=settings=outgoing="";
            epoch=sequence=ack=0;
            connected=preview=false;
            frame=null;
        }

        void ExpireLocked()
        {
            if(token!=null && clock()>=deadline) Reset();
        }

        internal void Expire() { lock(gate) ExpireLocked(); }
        internal void Close() { lock(gate) { closed=true;Reset(); } }
        internal void Drop() { lock(gate) Drop(epoch); }
        internal bool Drop(int expected)
        {
            lock(gate)
            {
                if(token==null || epoch!=expected) return false;
                departures.Record(token,clock());
                Reset();
                return true;
            }
        }

        /// <summary>Confirm the request actually shown, even if a new phone arrived between frames.</summary>
        internal void Allow() { lock(gate) Allow(presented); }
        internal bool Allow(int expected)
        {
            lock(gate)
            {
                ExpireLocked();
                if(token==null || epoch!=expected || connected) return false;
                connected=true;
                return true;
            }
        }

        internal bool SetPreview(int expected,bool enabled)
        {
            lock(gate)
            {
                ExpireLocked();
                if(!connected || expected!=epoch) return false;
                preview=enabled;
                if(!enabled) frame=null;
                return true;
            }
        }

        internal int Send(string value) { lock(gate) return Send(epoch,value); }

        /// <summary>Only retain the latest command. A stale acknowledgement cannot clear its replacement.</summary>
        internal int Send(int expected,string value)
        {
            lock(gate)
            {
                ExpireLocked();
                if(!connected || epoch!=expected || string.IsNullOrEmpty(value) || !ValidSettings(value)) return 0;
                outgoing=value;
                sequence=sequence==int.MaxValue?1:sequence+1;
                return sequence;
            }
        }

        static bool ValidSettings(string text)
        {
            if(text.Length>512) return false;
            foreach(char c in text)
                if(!(c>='a' && c<='z' || c>='A' && c<='Z' || c>='0' && c<='9' ||
                    c=='_' || c==',' || c=='-' || c=='.')) return false;
            return true;
        }

        /// <summary>Only an explicit hello creates a request. Polls never reclaim a rejected or expired link.</summary>
        internal string Exchange(string packet)
        {
            var fields=packet.Split('|');
            if(fields.Length!=5 || !Departures.Token(fields[0]) || !Wire.IsCode(fields[1]) ||
               !ValidSettings(fields[4]) || fields[3].StartsWith("+",StringComparison.Ordinal) ||
               !int.TryParse(fields[3],NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int reply) ||
               fields[3]!=reply.ToString(CultureInfo.InvariantCulture)) return Gone;
            string op=fields[2];
            if(op!="hello" && op!="poll" && op!="bye") return Gone;
            lock(gate)
            {
                ExpireLocked();
                if(closed) return Gone;
                if(op=="bye")
                {
                    if(token==null || fields[0]==token && fields[1]==code)
                    {
                        departures.Record(fields[0],clock());
                        if(token!=null) { departedEpoch=epoch;Reset(); }
                    }
                    return Gone;
                }
                if(token==null)
                {
                    if(op!="hello" || departures.Recent(fields[0],clock())) return Gone;
                    token=fields[0];code=fields[1];
                    epoch=Interlocked.Increment(ref nextEpoch);
                }
                else if(fields[0]!=token || fields[1]!=code) return op=="hello"?Busy:Gone;
                deadline=clock()+15;
                settings=fields[4];
                if(!connected) return Waiting;
                if(outgoing.Length>0 && (reply==sequence || reply==-sequence))
                {
                    ack=reply;
                    outgoing="";
                }
                string seq=outgoing.Length==0?"0":sequence.ToString(CultureInfo.InvariantCulture);
                return (preview?"ok|1|":"ok|0|")+seq+"|"+outgoing;
            }
        }

        /// <summary>Only allow an active preview to allocate its JPEG buffer. Recheck after the network read.</summary>
        internal int FrameTicket(string id)
        {
            lock(gate)
            {
                ExpireLocked();
                return connected && preview && id==token?epoch:0;
            }
        }

        internal bool OfferFrame(int ticket,byte[] jpeg)
        {
            if(jpeg.Length<4 || jpeg.Length>MaxFrame || jpeg[0]!=255 || jpeg[1]!=216 ||
               jpeg[jpeg.Length-2]!=255 || jpeg[jpeg.Length-1]!=217) return false;
            lock(gate)
            {
                ExpireLocked();
                if(!connected || !preview || epoch!=ticket) return false;
                frame=jpeg;
                return true;
            }
        }

        internal byte[] TakeFrame()
        {
            lock(gate)
            {
                ExpireLocked();
                var latest=frame;
                frame=null;
                return latest;
            }
        }
    }
}
#endif
