using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak.Net
{
    /// <summary>Versioned messages carry controls only. The host owns all distances, charge and scoring.</summary>
    [Serializable]
    public sealed class Request
    {
        public int version=Wire.Version;
        public string release=Wire.Release;
        public string code,peer,nickname;
        public bool probe;
        public int serial,heat,axis,buttons,jumps,courseCount;
        public bool join,leave;
        public Controls Decode(bool jump)=>new Controls {
            Steer=Clamp(axis,-100,100)*.01f,Throttle=(buttons&1)!=0,
            Brake=(buttons&2)!=0,Boost=(buttons&4)!=0,Jump=jump
        };
    }

    [Serializable]
    public sealed class Snapshot
    {
        public int version=Wire.Version;
        public string release=Wire.Release;
        public string error;
        public string[] names;
        public bool ready;
        public int seat,course,skin,slots,heat,mode,links,tick;
        public int filled,bots,difficulty;
        public bool master;
        internal int Skill=>Wire.ReadSkill(difficulty,master);
        public int[] teamLinks;
        public bool started,finished,challenges,aborted,departed;
        public SeatGrid Grid=>new(filled,bots);
        public Pilot[] boats;
        public float countdown;
    }

    public static class Wire
    {
        // The protocol protects packet shape. The release also covers changes in courses, physics and assets.
        public const int Version=6;
        public const string Release="1.13.0";
        internal const string Prefix=Release+"|";
        internal static readonly System.Version Build=new System.Version(Release);

        /// <summary>Only show canonical numeric releases supplied by other machines.</summary>
        internal static string DisplayRelease(string value)
        {
            if(string.IsNullOrEmpty(value) || value.Length>11 || !System.Version.TryParse(value,out var parsed)
                || parsed.Build<0 || parsed.Revision>=0 || parsed.ToString()!=value) return "";
            return value;
        }
        // Earlier 1.13.0 clients reject levels above Expert. They render the same host-owned boats
        // using the base label. New clients require a consistent base label and optional flag.
        internal const int Expert=Race.Master-1;
        internal static int ReadSkill(int level,bool master)
        {
            if((uint)level>Expert || master && level!=Expert) return -1;
            return master?Race.Master:level;
        }

        public const int DefaultPort=37_691;

        /// <summary>Only literal private IPv4 addresses, plus loopback fixtures. No arbitrary web destinations.</summary>
        public static bool IsLocal(string value)
        {
            if(string.IsNullOrEmpty(value)) return false;
            string[] a=value.Split('.');
            if(a.Length!=4) return false;
            foreach(string part in a)
                if(!byte.TryParse(part,out byte n) || n.ToString()!=part) return false;
            int x=int.Parse(a[0]),y=int.Parse(a[1]);
            return x==10 || (x==192 && y==168) || (x==172 && y>=16 && y<=31) || value=="127.0.0.1";
        }

        public static bool IsCode(string id)
        {
            if(id==null || id.Length!=6) return false;
            foreach(char c in id) if(c<'0'||c>'9') return false;
            return true;
        }

        /// <summary>Accept the room URL copied from the host or its short IPv4:port/code form.</summary>
        public static bool Address(string text,out string endpoint,out string code)
        {
            endpoint=code="";
            if(string.IsNullOrWhiteSpace(text) || text.Length>256) return false;
            string s=text.Trim();
            if(!s.StartsWith("http://",StringComparison.OrdinalIgnoreCase)) s="http://"+s;
            if(!Uri.TryCreate(s,UriKind.Absolute,out var uri) || uri.Scheme!="http" || uri.UserInfo!="" ||
               uri.Fragment!="" || !IsLocal(uri.Host) || uri.Port<DefaultPort || uri.Port>DefaultPort+9) return false;
            string key=uri.Query.StartsWith("?join=",StringComparison.Ordinal)?uri.Query.Substring(6):uri.AbsolutePath.Trim('/');
            if(!IsCode(key)) return false;
            endpoint="http://"+uri.Host+":"+uri.Port+"/sync";code=key;return true;
        }

        public static string Fail(string reason)=>reason=="version"?
            "{\"error\":\"version\",\"release\":\""+Release+"\"}":"{\"error\":\""+reason+"\"}";
    }

    /// <summary>A leave can outrun a cancelled join on another socket. Identities are random per attempt.
    /// Keep only a small, short-lived ring per service under its existing synchronization.</summary>
    internal sealed class Departures
    {
        readonly string[] ids=new string[32];
        readonly double[] until=new double[32];
        int cursor;

        internal void Record(string id,double now)
        {
            ids[cursor]=id;
            until[cursor]=now+8;
            cursor=(cursor+1)%ids.Length;
        }

        internal bool Recent(string id,double now)
        {
            for(int i=0;i<ids.Length;i++)
                if(until[i]>now && ids[i]==id) return true;
            return false;
        }

        internal static bool Token(string id)
        {
            if(id.Length!=32) return false;
            foreach(char c in id)
                if(!(c>='0' && c<='9' || c>='a' && c<='f')) return false;
            return true;
        }
    }

    /// <summary>Single-threaded match coordinator, called on the host's Unity update thread.</summary>
    public sealed class Room
    {
        public const float Timeout=16;
        internal const double ResultGrace=1.5;
        sealed class Guest
        {
            public string Key,Name;
            public double Seen;
            public Controls Input;
            public int LastJump,LastSerial;
        }

        // The physical slot follows the guest across lobby updates. Only simulation arrays use dense ids.
        readonly Guest[] guests=new Guest[SeatGrid.Capacity];
        readonly Controls[] current=new Controls[SeatGrid.Capacity];
        readonly Departures departures=new();
        int bots,standIns;
        int pendingResults;
        double resultDeadline,noticeUntil;
        public readonly string Code;
        public readonly Mode Event;
        public readonly Course Course;
        public readonly int Skin;
        public readonly bool Challenges;
        public int Difficulty {get;private set;}=1;
        public SeatGrid Grid
        {
            get
            {
                int filled=1|bots|standIns;
                for(int slot=1;slot<guests.Length;slot++)
                    if(guests[slot]!=null) filled|=1<<slot;
                return new SeatGrid(filled,bots|standIns);
            }
        }
        readonly string hostName;
        internal PilotNames Roster {get;private set;}

        void UpdateNames()
        {
            var names=new string[SeatGrid.Capacity];
            names[0]=hostName;
            for(int slot=1;slot<guests.Length;slot++) names[slot]=guests[slot]?.Name;
            Roster=new PilotNames(Grid,names);
        }

        public int Seats=>Grid.Count;
        internal bool HasGuests=>(Grid.Filled&~(bots|standIns|1))!=0;
        public int MaxSeats=>guests.Length;
        /// <summary>Keep a terminal snapshot available to each guest before changing heats.</summary>
        public bool CanReconfigure=>Run!=null && Run.Race.Finished && pendingResults==0;
        public bool CanStart=>(Run==null || CanReconfigure && Grid.Filled==Run.Race.Grid.Filled) &&
            Grid.Ready(Event==Mode.Relay);
        public int Heat {get;private set;}
        public RegattaRun Run {get;private set;}
        public string Alert {get;private set;}="";

        /// <summary>Lock the host's optional challenge setting for the entire room, including rematches.</summary>
        public Room(string code,Mode mode,Course course,int skin,bool challenges=true,string hostName=null)
        {
            if(!Wire.IsCode(code) || (mode!=Mode.Relay && mode!=Mode.Versus)) throw new ArgumentException("Invalid room.");
            Code=code;Course=course;Skin=skin;Event=mode;
            Challenges=challenges && course.Challenges.Length!=0;
            this.hostName=PilotNames.Clean(hostName);
            UpdateNames();
        }

        bool Editable(int slot)=>Run==null && slot>0 && slot<MaxSeats;

        /// <summary>Toggle an empty or computer slot. Human seats cannot be overwritten.</summary>
        public bool ToggleBot(int slot)
        {
            if(!Editable(slot) || guests[slot]!=null) return false;
            bots^=1<<slot;
            return true;
        }

        /// <summary>Move the guest identity and its input sequence together, including swaps between two humans.</summary>
        public bool Swap(int a,int b)
        {
            if(!Editable(a) || !Editable(b) || a==b) return false;
            bool different=((bots>>a)&1)!=((bots>>b)&1);
            if(!different && guests[a]==null && guests[b]==null) return false;
            if(different) bots^=(1<<a)|(1<<b);
            (guests[a],guests[b])=(guests[b],guests[a]);
            UpdateNames();
            return true;
        }

        /// <summary>Complete half teams first. A second press may add full computer teams.</summary>
        public bool FillBots()
        {
            if(Run!=null) return false;
            var grid=Grid;
            int missing=Event==Mode.Relay && grid.Missing!=0?grid.Missing:SeatGrid.All&~grid.Filled;
            bots|=missing;
            return missing!=0;
        }

        /// <summary>Leave every connected human in their chosen physical slot.</summary>
        public bool ClearBots()
        {
            if(Run!=null || bots==0) return false;
            bots=0;
            return true;
        }

        public void SetDifficulty(int skill)
        {
            if(Run==null) Difficulty=Clamp(skill,0,Race.Master);
        }

        /// <summary>Freeze the lineup for this heat. A direct rematch keeps the same people and computers.</summary>
        public bool Start()
        {
            if(!CanStart) return false;
            var grid=Grid;
            Run=new RegattaRun(new Race(Course,Event,Skin,Difficulty,grid.Count,0,challenges:Challenges,grid:grid),false);
            Run.Race.Roster=Roster;
            Heat++;Alert="";
            pendingResults=grid.Filled&~(grid.Bots|1);
            Array.Clear(current,0,current.Length);
            foreach(var guest in guests) if(guest!=null) guest.Input=default;
            return true;
        }

        /// <summary>Unlock the roster after a finish without disconnecting guests or abandoning a live heat.</summary>
        public bool ReturnToLobby()
        {
            if(!CanReconfigure) return false;
            // Direct rematches retain the substitutes. Editing the roster releases only their slots.
            standIns=0;
            Run=null;Heat++;Alert="";
            return true;
        }

        void Depart(int slot)
        {
            // A pilot who leaves the results screen must not erase the finish for a slower peer.
            if(Run!=null && !Run.Race.Finished)
            {
                if(Event==Mode.Relay)
                {
                    // Keep dense pilot ids, pair links, countdown and the original network grid unchanged.
                    // Only unfinished boats need steering. A finisher retains their identity and time.
                    int index=Run.Race.Grid.Index(slot);
                    var pilot=Run.Race.Pilots[index];
                    if(pilot.Finish<=0) pilot.StandIn=true;
                    current[index]=default;
                    standIns|=1<<slot;
                }
                else { Run=null; Heat++; Alert="left"; }
            }
            pendingResults&=~(1<<slot);
            guests[slot]=null;
            UpdateNames();
        }

        /// <summary>Only humans time out. The fixed-step host simulation generates all computer inputs.</summary>
        public void Update(double now,float dt,Controls input)
        {
            if(Alert=="departed" && now>=noticeUntil) Alert="";
            for(int i=1;i<MaxSeats;i++)
                if(guests[i]!=null && now-guests[i].Seen>Timeout) Depart(i);
            if(Run==null) return;
            if(Run.Race.Finished)
            {
                if(now>=resultDeadline) pendingResults=0;
                if(CanReconfigure && Grid.Filled!=Run.Race.Grid.Filled) ReturnToLobby();
                return;
            }
            current[0]=input;
            for(int slot=1;slot<MaxSeats;slot++)
            {
                var guest=guests[slot];
                if(guest!=null)
                    current[Run.Race.Grid.Index(slot)]=now-guest.Seen<.55?guest.Input:default;
            }
            int before=Run.Race.Ticks;
            Run.Advance(dt,input,current);
            if(Run.Race.Finished) resultDeadline=now+ResultGrace;
            if(Run.Race.Ticks!=before) foreach(var guest in guests) if(guest!=null) guest.Input.Jump=false;
        }

        /// <summary>Parse a size-limited packet from the LAN listener; malformed data never reaches the integrator.</summary>
        public string Dispatch(string json,double now)
        {
            if(string.IsNullOrWhiteSpace(json) || json.Length>1_024) return Wire.Fail("malformed");
            var packet=new Request { version=0,release=null };
            try { JsonUtility.FromJsonOverwrite(json,packet); }
            catch(ArgumentException) { return Wire.Fail("malformed"); }
            if(packet.version!=Wire.Version || packet.release!=Wire.Release) return Wire.Fail("version");
            if(packet.code!=Code) return Wire.Fail("code");
            if(!Guid.TryParseExact(packet.peer,"N",out var token) || token==Guid.Empty) return Wire.Fail("malformed");
            // Confirm a matching room before the client sends its nickname. This reserves no seat.
            if(packet.probe) return JsonUtility.ToJson(new Snapshot { ready=true });
            int at=Array.FindIndex(guests,g=>g!=null && g.Key==packet.peer);
            if(packet.leave)
            {
                departures.Record(packet.peer,now);
                if(at>=0)
                {
                    if(Run==null) { Alert="departed";noticeUntil=now+3; }
                    Depart(at);
                }
                return Wire.Fail("left");
            }
            if(at<0)
            {
                if(departures.Recent(packet.peer,now)) return Wire.Fail("left");
                if(!packet.join) return Wire.Fail("expired");
                // An unreported course count only covers the original three courses.
                if(Course.Id>=(packet.courseCount==0 ? 3 : packet.courseCount)) return Wire.Fail("version");
                if(Run!=null) return Wire.Fail("started");
                var available=Grid;
                if(available.Count>=MaxSeats) return Wire.Fail("full");
                at=1;
                while(available.Occupied(at)) at++;
                guests[at]=new Guest {Key=packet.peer,LastJump=packet.jumps,Name=PilotNames.Clean(packet.nickname)};
                UpdateNames();
            }
            var guest=guests[at];
            guest.Seen=now;
            if(packet.serial>guest.LastSerial && packet.heat==Heat)
            {
                guest.LastSerial=packet.serial;
                bool jump=guest.Input.Jump||packet.jumps>guest.LastJump;
                guest.LastJump=Max(guest.LastJump,packet.jumps);
                guest.Input=packet.Decode(jump);
            }
            var match=Run?.Race;
            var grid=match?.Grid??Grid;
            int seat=grid.Index(at);
            string reply=JsonUtility.ToJson(new Snapshot {
                names=(match?.Roster??Roster).Slots,seat=seat,course=Course.Id,skin=Skin,slots=grid.Count,heat=Heat,mode=(int)Event,
                filled=grid.Filled,bots=grid.Bots,difficulty=Min(Difficulty,Wire.Expert),master=Difficulty==Race.Master,
                aborted=Alert=="left",departed=Alert=="departed",
                challenges=Challenges,started=Run!=null,finished=match?.Finished??false,countdown=Run?.Countdown??3,
                boats=match?.Pilots,teamLinks=match?.TeamLinks,tick=match?.Ticks??0,
                links=match!=null && Event==Mode.Relay?match.TeamLinks[match.TeamOf(seat)]:0
            });
            // Dispatch produces the response for this physical seat. The protocol has no delivery acknowledgement.
            if(match!=null && match.Finished) pendingResults&=~(1<<at);
            return reply;
        }
    }
}
