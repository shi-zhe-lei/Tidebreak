using System;
using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using static UnityEngine.Mathf;

namespace Tidebreak.Net
{
    /// <summary>One read-only poll at a time. Viewer presence never reserves a racing seat.</summary>
    internal sealed class WatchFeed : IDisposable
    {
        readonly string endpoint;
        byte[] request;
        Departure departure;
        UnityWebRequest pending;
        double received,sent,next;
        bool disposed,busy;
        internal WatchSnapshot Last {get;private set;}
        internal Race Race {get;private set;}
        internal Course Track {get;private set;}
        internal string Error {get;private set;}
        internal string RemoteRelease {get;private set;}="";
        internal int Ping {get;private set;}=-1;
        internal bool Connected=>!disposed && Last!=null && Error==null;
        internal bool Stalled(double now)=>now-received>.84;
        internal float Lead(double now)=>!Connected || Race==null || Last.paused || Last.finished ||
            Last.countdown>0 || Stalled(now)?0:Clamp((float)(now-received)+Max(0,Ping)*.0005f,.014f,.12f);

        /// <summary>Accept only the dedicated invitation on a literal private IPv4 and a game port.</summary>
        internal static bool Address(string text,out string endpoint,out string code)
        {
            endpoint=code="";
            if(string.IsNullOrWhiteSpace(text) || text.Length>128) return false;
            var url=text.Trim();
            if(url.StartsWith("http://",StringComparison.OrdinalIgnoreCase)) url=url.Substring(7);
            int colon=url.IndexOf(':'),mark=url.IndexOf("/?watch=",StringComparison.Ordinal);
            if(colon<1 || mark<=colon+1 || url.Length!=mark+14 || !Wire.IsLocal(url.Substring(0,colon)) ||
               !int.TryParse(url.Substring(colon+1,mark-colon-1),NumberStyles.None,
                    CultureInfo.InvariantCulture,out int port) || port<Wire.DefaultPort || port>=Wire.DefaultPort+10 ||
               mark-colon!=6 || !Wire.IsCode(url.Substring(mark+8))) return false;
            endpoint="http://"+url.Substring(0,mark)+"/watch";
            code=url.Substring(mark+8);
            return true;
        }

        internal WatchFeed(string url,double now)
        {
            received=now;
            if(!Address(url,out endpoint,out var code)) { Error="address";return; }
            request=Encoding.ASCII.GetBytes(WatchSnapshot.Request(code));
        }

        /// <summary>Validate before building a local model or publishing any part of a packet.</summary>
        internal void Accept(string json,double now)
        {
            if(disposed || Error!=null) return;
            if(string.IsNullOrEmpty(json) || json.Length>16_384) { Error="malformed";return; }
            var packet=new WatchSnapshot {course=-1,heat=-1,source=-1,mode=-1,tick=-1};
            try { JsonUtility.FromJsonOverwrite(json,packet); }
            catch(ArgumentException) { Error="malformed";return; }
            if(packet.error=="version" || string.IsNullOrEmpty(packet.error) &&
                (packet.version!=WatchSnapshot.Version || packet.layout!=Wire.Version || packet.release!=Wire.Release))
            { RemoteRelease=Wire.DisplayRelease(packet.release);Error="version";return; }
            if(packet.error=="busy") { busy=true;next=now+.36;return; }
            if(!string.IsNullOrEmpty(packet.error))
            {
                Error=packet.error is "code" or "closed"?packet.error:"malformed";
                return;
            }
            if((uint)packet.course>=CourseSpec.Count) { Error="malformed";return; }
            if(Last!=null && packet.heat<Last.heat) return;
            bool same=Last!=null && Last.started && packet.started && Last.heat==packet.heat;
            if(same && (packet.tick<Last.tick || Last.finished && !packet.finished)) return;
            if(same && (Last.course!=packet.course || Last.mode!=packet.mode || Last.source!=packet.source ||
                Last.filled!=packet.filled || Last.bots!=packet.bots || Last.difficulty!=packet.difficulty))
            { Error="malformed";return; }
            var track=Track!=null && Track.Id==packet.course?Track:new Course(packet.course);
            if(!packet.Valid(track)) { Error="malformed";return; }
            // Only start presence after a matching server confirms the first poll.
            if(packet.presence && departure==null)
            {
                string session=Encoding.ASCII.GetString(request)+"|"+Guid.NewGuid().ToString("N");
                request=Encoding.ASCII.GetBytes(session);
                departure=new Departure(endpoint,session+"|bye");
            }
            if(!packet.started) Race=null;
            else
            {
                if(!same)
                {
                    Race=new Race(track,(Mode)packet.mode,packet.boats[0].skin,packet.difficulty,
                        packet.boats.Length,packet.source,packet.challenges,new SeatGrid(packet.filled,packet.bots));
                    if(Race.Network) Race.Roster=new PilotNames(Race.Grid,packet.names);
                }
                Race.ApplyWatch(packet);
            }
            int ms=RoundToInt((float)(now-sent)*1_000);
            Ping=Ping<0?ms:RoundToInt(Lerp(Ping,ms,.23f));
            busy=false;received=now;Track=track;Last=packet;
        }

        /// <summary>Slow polling while stationary. An older host without /watch reports a version mismatch.</summary>
        internal void Poll(double now)
        {
            if(disposed || Error!=null) return;
            if(pending!=null && pending.isDone)
            {
                if(pending.responseCode==404 || pending.responseCode==405) Error="version";
                else if(pending.result!=UnityWebRequest.Result.Success) next=now+.28;
                else if(pending.downloadedBytes>16_384) Error="malformed";
                else Accept(pending.downloadHandler.text,now);
                pending.Dispose();pending=null;
            }
            if(Error!=null) return;
            if(now-received>(Last==null?5:8)) { Error=busy?"busy":"timeout";return; }
            if(pending!=null || now<next) return;
            sent=now;
            next=now+(Race!=null && !Last.paused && !Last.finished?.05:.24);
            pending=new UnityWebRequest(endpoint,"POST",new DownloadHandlerBuffer(),new UploadHandlerRaw(request));
            pending.SetRequestHeader("Content-Type","text/plain");
            pending.redirectLimit=0;
            pending.timeout=3;
            pending.SendWebRequest();
        }

        internal IEnumerator Leave()
        {
            var notice=departure;
            departure=null;
            Dispose();
            if(Error=="closed") notice?.Cancel();
            return Departure.Finish(notice);
        }

        public void Dispose()
        {
            departure?.Cancel();departure=null;
            disposed=true;
            if(pending==null) return;
            pending.Abort();pending.Dispose();pending=null;
        }
    }
}
