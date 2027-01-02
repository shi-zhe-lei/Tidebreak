using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using static UnityEngine.Mathf;

namespace Tidebreak.Net
{
    /// <summary>One in-flight control message, monotone jump edges and an authoritative snapshot stream.</summary>
    internal sealed class Follower : IDisposable
    {
        readonly Request command;
        readonly string endpoint,nickname;
        internal PilotNames Roster {get;private set;}
        internal string RemoteRelease {get;private set;}="";
        UnityWebRequest pending;
        Departure departure;
        double sent,received,next,joined;
        int heat=-1;
        public Snapshot Last {get;private set;}
        public RegattaRun Run {get;private set;}
        public Course Track {get;private set;}
        public int Ping {get;private set;}=-1;
        public string Error {get;private set;}
        public string Url {get;}
        public bool Connected=>Last!=null && Error==null;
        public bool Stalled(double now)=>now-received>.84;
        public float Lead(double now)=>Clamp((float)(now-received)+Max(Ping,0)*.0005f,.014f,.12f);

        public Follower(string url,double now,string nickname=null)
        {
            Url=url;
            joined=received=now;
            if(!Wire.Address(url,out endpoint,out string code)) { Error="address";return; }
            this.nickname=PilotNames.Clean(nickname);
            command=new Request {peer=Guid.NewGuid().ToString("N"),code=code,probe=true,courseCount=CourseSpec.Count};
        }

        UnityWebRequest Send()
        {
            departure??=new Departure(endpoint,JsonUtility.ToJson(new Request {
                peer=command.peer,code=command.code,leave=true
            }));
            command.serial++;
            var message=Encoding.UTF8.GetBytes(JsonUtility.ToJson(command));
            var request=new UnityWebRequest(endpoint,"POST",new DownloadHandlerBuffer(),new UploadHandlerRaw(message));
            request.SetRequestHeader("Content-Type","text/plain");
            request.redirectLimit=0;
            request.timeout=3;
            request.SendWebRequest();
            return request;
        }

        /// <summary>Reject mismatched versions and malformed seats before indexing any arrays.</summary>
        public static bool Valid(Snapshot snap)
        {
            if(snap==null || snap.version!=Wire.Version || snap.release!=Wire.Release || snap.seat<1 || snap.seat>=snap.slots ||
               snap.slots>SeatGrid.Capacity || snap.course<0 || snap.course>=CourseSpec.Count ||
               (uint)snap.skin>=6 || (uint)snap.difficulty>2 ||
               snap.tick<0 || snap.heat<0 || !(snap.countdown>=0 && snap.countdown<=3) ||
               (snap.challenges && snap.course==0)) return false;
            bool relay=snap.mode==(int)Mode.Relay;
            if(!relay && snap.mode!=(int)Mode.Versus) return false;
            var grid=snap.Grid;
            if(!grid.Valid || grid.Count!=snap.slots || grid.IsBot(snap.seat)) return false;
            int teams=snap.teamLinks?.Length??0;
            // The lobby may have empty slots and half teams. Each guest must still occupy a human seat.
            if(!snap.started) return !snap.finished && snap.tick==0 && snap.links==0 && teams==0 &&
                (snap.boats==null || snap.boats.Length==0);
            if(snap.aborted || snap.heat==0 || !grid.Ready(relay) || snap.boats==null || snap.boats.Length!=snap.slots ||
               teams!=(relay?snap.slots/2:0) || snap.links!=(relay?snap.teamLinks[snap.seat/2]:0)) return false;
            int limit=CourseSpec.List[snap.course].Lines.Length*Race.Laps;
            for(int team=0;team<teams;team++)
                if((uint)snap.teamLinks[team]>limit) return false;
            for(int i=0;i<snap.slots;i++)
            {
                var p=snap.boats[i];
                if(p==null || p.Id!=i || p.Skin<0 || p.Skin>5 || !(p.S>=0 && p.S<=26_000) ||
                    p.StandIn && (!relay || i==0 || i==snap.seat || grid.IsBot(i)) ||
                    (uint)p.Stamps>=(1u<<CourseChallenge.Total) || !(p.ChallengeFill>=0 && p.ChallengeFill<=1) ||
                    (!snap.challenges && (p.Stamps!=0 || p.ChallengeFill!=0)) ||
                    !(p.V>=0 && p.V<120) || !(Abs(p.X)<36) || !(Abs(p.Side)<256) ||
                    !(p.H>=0 && p.H<30) || !(Abs(p.Vy)<100) || p.Next<0 || p.Next>limit ||
                    !(p.Energy>=0 && p.Energy<=100 && Abs(p.Strike)<=1 && p.StrikeAge>=0 && p.StrikeAge<=3)) return false;
            }
            return true;
        }

        /// <summary>Apply the room's rules and authoritative per-seat progress regardless of local HUD choices.</summary>
        internal void Accept(string json,double now)
        {
            var packet=new Snapshot { version=0,release=null,difficulty=-1,bots=-1 };
            try { JsonUtility.FromJsonOverwrite(json,packet); }
            catch(ArgumentException) { Error="malformed";return; }
            if(packet.error=="version" || string.IsNullOrEmpty(packet.error) &&
                (packet.version!=Wire.Version || packet.release!=Wire.Release))
            { RemoteRelease=Wire.DisplayRelease(packet.release);Error="version";return; }
            if(!string.IsNullOrEmpty(packet.error)) { Error=packet.error;return; }
            if(packet.ready)
            {
                if(!command.probe) { Error="malformed";return; }
                command.probe=false;command.join=true;command.nickname=nickname;
                next=now;
                return;
            }
            if(packet.heat<heat) return;
            if(!Valid(packet)) { Error="malformed";return; }
            if(Last!=null)
            {
                if(Last.challenges!=packet.challenges || Last.mode!=packet.mode || Last.skin!=packet.skin ||
                   Last.course!=packet.course) { Error="malformed";return; }
                if(heat==packet.heat)
                {
                    if(Last.started!=packet.started) { Error="malformed";return; }
                    // Joining, swapping, and leaving can change the dense id while waiting, even with the same masks.
                    if(packet.started)
                    {
                        if(packet.tick<Last.tick) return;
                        if(Last.seat!=packet.seat || Last.filled!=packet.filled || Last.bots!=packet.bots ||
                           Last.difficulty!=packet.difficulty || Last.finished && !packet.finished)
                        { Error="malformed";return; }
                    }
                }
            }
            var track=Track??new Course(packet.course);
            if(packet.started)
                foreach(var boat in packet.boats)
                    if(boat.S>track.Length*Race.Laps+.1f) { Error="malformed";return; }
            int ms=RoundToInt((float)(now-sent)*1_000);
            Ping=Ping<0 ? ms : RoundToInt(Lerp(Ping,ms,.23f));
            received=now;command.probe=command.join=false;command.nickname=null;
            if(!packet.started || heat!=packet.heat || Run==null)
                Roster=new PilotNames(packet.Grid,packet.names);
            Last=packet; Track=track;
            command.heat=packet.heat;
            if(!packet.started) Run=null;
            else
            {
                if(heat!=packet.heat || Run==null)
                {
                    Run=new RegattaRun(new Race(Track,(Mode)packet.mode,packet.skin,packet.difficulty,packet.slots,packet.seat,
                        challenges:packet.challenges,grid:packet.Grid),false);
                    Run.Race.Roster=Roster;
                }
                int before=CeilToInt(Run.Countdown);
                Run.Countdown=packet.countdown;
                if(before!=CeilToInt(Run.Countdown)) Run.Beep?.Invoke(CeilToInt(Run.Countdown));
                Run.Race.Receive(packet.boats,packet.tick,packet.links,packet.finished,packet.teamLinks);
            }
            heat=packet.heat;
        }

        /// <summary>New steering replaces stale steering. Retain a jump even between successive HTTP responses.</summary>
        public void Poll(double now,float dt,Controls input)
        {
            if(Error!=null) return;
            if(input.Jump && Run!=null && Run.Countdown<=0) command.jumps++;
            if(pending!=null && pending.isDone)
            {
                if(pending.result==UnityWebRequest.Result.Success && pending.downloadedBytes<=32_768)
                    Accept(pending.downloadHandler.text,now);
                else next=now+.28;
                pending.Dispose();pending=null;
            }
            if(Error==null && (now-received>8 || Last==null && now-joined>5)) Error="timeout";
            if(Error!=null) return;
            Run?.Capture(dt);
            if(pending!=null || now<next) return;
            command.axis=RoundToInt(Clamp(input.Steer,-1,1)*100);
            command.buttons=(input.Throttle?1:0)|(input.Brake?2:0)|(input.Boost?4:0);
            sent=now;
            next=now+(Run==null || Run.Race.Finished?.24:.025);
            pending=Send();
        }

        /// <summary>Cancel the outstanding poll, then send one best-effort departure.</summary>
        public IEnumerator Leave()
        {
            var notice=departure;
            departure=null;
            Dispose();
            // The host may have reserved a seat before the first reply arrived.
            if(Error=="closed") notice?.Cancel();
            return Departure.Finish(notice);
        }

        public void Dispose()
        {
            departure?.Cancel();departure=null;
            if(pending==null) return;
            pending.Abort(); pending.Dispose(); pending=null;
        }
    }
}
