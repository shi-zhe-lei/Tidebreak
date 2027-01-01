using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak.Net
{
    /// <summary>Versioned messages carry controls only. The host owns all distances, charge and scoring.</summary>
    [Serializable]
    public sealed class Request
    {
        public int version=Wire.Version;
        public string code,peer;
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
        public string error;
        public int seat,course,skin,slots,heat,mode,links,tick;
        public bool started,finished;
        public bool challenges; // Older v3 hosts omit this field. Guests then play without stamps.
        public Pilot[] boats;
        public float countdown;
    }

    public static class Wire
    {
        public const int Version=3;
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

        public static string Fail(string reason)=>"{\"error\":\""+reason+"\"}";
    }

    /// <summary>Single-threaded match coordinator, called on the host's Unity update thread.</summary>
    public sealed class Room
    {
        public const float Timeout=16;
        sealed class Guest
        {
            public string Key;
            public double Seen;
            public Controls Input;
            public int LastJump,LastSerial;
        }

        readonly List<Guest> guests=new(5);
        readonly Controls[] current=new Controls[6];
        public readonly string Code;
        public readonly Mode Event;
        public readonly Course Course;
        public readonly int Skin;
        public readonly bool Challenges;
        public int Seats=>guests.Count+1;
        public int MaxSeats=>Event==Mode.Relay?2:6;
        public int Heat {get;private set;}
        public RegattaRun Run {get;private set;}
        public string Alert {get;private set;}="";

        /// <summary>Lock the host's optional challenge setting for the entire room, including rematches.</summary>
        public Room(string code,Mode mode,Course course,int skin,bool challenges=true)
        {
            if(!Wire.IsCode(code) || (mode!=Mode.Relay && mode!=Mode.Versus)) throw new ArgumentException("Invalid room.");
            Code=code;Course=course;Skin=skin;Event=mode;
            Challenges=challenges && course.Challenges.Length!=0;
        }

        /// <summary>Start or replay only with live humans. Epochs reject commands still in flight from the last heat.</summary>
        public bool Start()
        {
            if(Seats<2 || (Run!=null && !Run.Race.Finished)) return false;
            Run=new RegattaRun(new Race(Course,Event,Skin,1,Seats,0,challenges:Challenges),false);
            Heat++;Alert="";
            Array.Clear(current,0,current.Length);
            foreach(var guest in guests) guest.Input=default;
            return true;
        }

        void Depart(int index)
        {
            if(Run!=null) { Run=null; Heat++; Alert="left"; }
            guests.RemoveAt(index);
        }

        /// <summary>No substitution by a bot on disconnect. Return everyone to the same live lobby.</summary>
        public void Update(double now,float dt,Controls input)
        {
            for(int i=guests.Count-1;i>=0;i--)
                if(now-guests[i].Seen>Timeout) Depart(i);
            if(Run==null || Run.Race.Finished) return;
            current[0]=input;
            for(int i=0;i<guests.Count;i++)
                current[i+1]=now-guests[i].Seen<.55 ? guests[i].Input : default;
            int before=Run.Race.Ticks;
            Run.Advance(dt,input,current);
            if(Run.Race.Ticks!=before) foreach(var guest in guests) guest.Input.Jump=false;
        }

        /// <summary>Parse a size-limited packet from the LAN listener; malformed data never reaches the integrator.</summary>
        public string Dispatch(string json,double now)
        {
            if(string.IsNullOrWhiteSpace(json) || json.Length>1_024) return Wire.Fail("malformed");
            Request packet;
            try { packet=JsonUtility.FromJson<Request>(json); }
            catch(ArgumentException) { return Wire.Fail("malformed"); }
            if(packet==null) return Wire.Fail("malformed");
            if(packet.version!=Wire.Version) return Wire.Fail("version");
            if(packet.code!=Code) return Wire.Fail("code");
            if(!Guid.TryParseExact(packet.peer,"N",out var token) || token==Guid.Empty) return Wire.Fail("malformed");
            int at=guests.FindIndex(g=>g.Key==packet.peer);
            if(packet.leave)
            {
                if(at>=0) Depart(at);
                return Wire.Fail("left");
            }
            if(at<0)
            {
                if(!packet.join) return Wire.Fail("expired");
                // v1.0 peers omit courseCount. Let them race the original cup without reserving an unusable seat.
                if(Course.Id>=(packet.courseCount==0 ? 3 : packet.courseCount)) return Wire.Fail("version");
                if(Run!=null) return Wire.Fail("started");
                if(Seats>=MaxSeats) return Wire.Fail("full");
                at=guests.Count;
                guests.Add(new Guest {Key=packet.peer,LastJump=packet.jumps});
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
            return JsonUtility.ToJson(new Snapshot {
                seat=at+1,course=Course.Id,skin=Skin,slots=Seats,heat=Heat,mode=(int)Event,
                challenges=Challenges,started=Run!=null,finished=match?.Finished??false,countdown=Run?.Countdown??3,
                boats=match?.Pilots,links=match?.Links??0,tick=match?.Ticks??0
            });
        }
    }
}
