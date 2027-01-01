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
        readonly string endpoint;
        UnityWebRequest pending;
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

        public Follower(string url,double now)
        {
            Url=url;
            joined=received=now;
            if(!Wire.Address(url,out endpoint,out string code)) { Error="address";return; }
            command=new Request {peer=Guid.NewGuid().ToString("N"),code=code,join=true,courseCount=CourseSpec.Count};
        }

        UnityWebRequest Send()
        {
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
            if(snap==null || snap.version!=Wire.Version || snap.seat<1 || snap.seat>=snap.slots ||
               snap.slots>6 || snap.course<0 || snap.course>=CourseSpec.Count || snap.skin<0 || snap.skin>5 ||
               snap.tick<0 || snap.heat<0 || !(snap.countdown>=0 && snap.countdown<=3) ||
               (snap.challenges && snap.course==0) ||
               !(snap.mode==(int)Mode.Versus || snap.mode==(int)Mode.Relay && snap.slots==2)) return false;
            if(!snap.started) return !snap.finished && (snap.boats==null || snap.boats.Length==0);
            if(snap.boats==null || snap.boats.Length!=snap.slots) return false;
            for(int i=0;i<snap.slots;i++)
            {
                var p=snap.boats[i];
                if(p==null || p.Id!=i || p.Skin<0 || p.Skin>5 || !(p.S>=0 && p.S<=26_000) ||
                    (uint)p.Stamps>=(1u<<CourseChallenge.Total) || !(p.ChallengeFill>=0 && p.ChallengeFill<=1) ||
                    (!snap.challenges && (p.Stamps!=0 || p.ChallengeFill!=0)) ||
                    !(p.V>=0 && p.V<120) || !(Abs(p.X)<36) || !(Abs(p.Side)<256) ||
                    !(p.H>=0 && p.H<30) || !(Abs(p.Vy)<100) || p.Next<0 || p.Next>512 ||
                    !(p.Energy>=0 && p.Energy<=100)) return false;
            }
            return true;
        }

        /// <summary>Apply the room's rules and authoritative per-seat progress regardless of local HUD choices.</summary>
        internal void Accept(string json,double now)
        {
            Snapshot packet;
            try { packet=JsonUtility.FromJson<Snapshot>(json); }
            catch(ArgumentException) { Error="malformed";return; }
            if(packet!=null && !string.IsNullOrEmpty(packet.error)) { Error=packet.error;return; }
            if(!Valid(packet)) { Error="version";return; }
            if(packet.heat<heat) return;
            if(Last!=null && Last.challenges!=packet.challenges) { Error="malformed";return; }
            int ms=RoundToInt((float)(now-sent)*1_000);
            Ping=Ping<0 ? ms : RoundToInt(Lerp(Ping,ms,.23f));
            received=now; command.join=false;
            Last=packet;
            if(Track==null || Track.Id!=packet.course) Track=new Course(packet.course);
            if(packet.started)
                foreach(var boat in packet.boats)
                    if(boat.S>Track.Length*Race.Laps+.1f || boat.Next>Track.Lines.Length*Race.Laps)
                    { Error="malformed";return; }
            command.heat=packet.heat;
            if(!packet.started) Run=null;
            else
            {
                if(heat!=packet.heat || Run==null)
                    Run=new RegattaRun(new Race(Track,(Mode)packet.mode,packet.skin,1,packet.slots,packet.seat,
                        challenges:packet.challenges),false);
                int before=CeilToInt(Run.Countdown);
                Run.Countdown=packet.countdown;
                if(before!=CeilToInt(Run.Countdown)) Run.Beep?.Invoke(CeilToInt(Run.Countdown));
                Run.Race.Receive(packet.boats,packet.tick,packet.links,packet.finished);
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
            if(now-received>8 || (Last==null && now-joined>5)) Error="timeout";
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
            Dispose();
            // A host can already have reserved the last seat before the first snapshot reaches us.
            if(command==null || command.serial==0) yield break;
            command.leave=true;command.join=false;
            using var goodbye=Send();
            while(!goodbye.isDone) yield return null;
        }

        public void Dispose()
        {
            if(pending==null) return;
            pending.Abort(); pending.Dispose(); pending=null;
        }
    }
}
