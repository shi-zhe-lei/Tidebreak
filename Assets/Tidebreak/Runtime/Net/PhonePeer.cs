using System;
using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Tidebreak.Net;

namespace Tidebreak
{
    /// <summary>Opt-in link from a mobile solo tab to the same server. This never owns the race clock.</summary>
    internal sealed class PhonePeer : IDisposable
    {
        readonly string origin;
        string token;
        int requestId,answer;
        bool first;
        double next;
        UnityWebRequest poll;
        internal bool Active=>token!=null;
        internal bool Linked {get;private set;}
        internal bool Sharing {get;private set;}
        internal char Change {get;private set;}
        internal MobileProfile Offer {get;private set;}
        internal string Code {get;private set;}
        internal string Message {get;private set;}="";
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void TideMobileFrame(string token);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void TideMobileStop();
#endif
        PhonePeer(string address) { origin=address; }

        /// <summary>Ordinary invites, standalone HTML and arbitrary web servers cannot create this peer.</summary>
        internal static PhonePeer From(string url)
        {
            if(!Uri.TryCreate(url,UriKind.Absolute,out var uri) || uri.Scheme!="http" ||
               uri.UserInfo!="" || uri.Fragment!="" || uri.AbsolutePath!="/" || uri.Query!="?m" ||
               !Wire.IsLocal(uri.Host) || uri.Port<Wire.DefaultPort || uri.Port>Wire.DefaultPort+9) return null;
            return new PhonePeer(uri.GetLeftPart(UriPartial.Authority));
        }

        internal void Pair()
        {
            if(Active) return;
            var id=Guid.NewGuid();
            token=id.ToString("N");
            Code=((uint)id.GetHashCode()%1_000_000).ToString("D6",CultureInfo.InvariantCulture);
            requestId=answer=0;first=true;next=0;Message="";
        }

        UnityWebRequest Post(string op,string profile)
        {
            var body=Encoding.ASCII.GetBytes(token+"|"+Code+"|"+op+"|"+answer.ToString(CultureInfo.InvariantCulture)+"|"+profile);
            var req=new UnityWebRequest(origin+"/mobile","POST",new DownloadHandlerBuffer(),new UploadHandlerRaw(body));
            req.SetRequestHeader("Content-Type","text/plain");
            req.redirectLimit=0;req.timeout=4;
            req.SendWebRequest();
            return req;
        }

        /// <summary>One control request in flight. Losing the desktop never pauses or terminates local play.</summary>
        internal void Tick(double now,Preferences prefs)
        {
            if(!Active) return;
            if(poll!=null)
            {
                if(!poll.isDone) return;
                string result=poll.result==UnityWebRequest.Result.Success && poll.downloadedBytes<=640?
                    poll.downloadHandler.text:"";
                poll.Dispose();poll=null;
                Receive(result);
                next=now+.75;
                return;
            }
            if(now<next) return;
            // Never send settings with the pairing request. Wait for approval on the computer first.
            poll=Post(first?"hello":"poll",Linked?MobileProfile.Pack(prefs):"");
            first=false;
        }

        internal void Receive(string reply)
        {
            if(!Active) return;
            var fields=reply.Split('|');
            if(fields.Length!=4 || fields[1]!="0" && fields[1]!="1" ||
                !int.TryParse(fields[2],NumberStyles.None,CultureInfo.InvariantCulture,out int seq))
            { Close("offline");return; }
            if(fields[0]=="pending" && !Linked) return;
            if(fields[0]!="ok") {Close(fields[0]=="busy"?"busy":"gone");return;}
            Linked=true;
            if(Sharing && fields[1]=="0") StopFrames();
            Sharing=fields[1]=="1";
            if(seq<=0 || seq<=requestId) return;
            requestId=seq;
            Change=fields[3].Length>0?fields[3][0]:' ';
            if("QVMP".IndexOf(Change)<0 || !MobileProfile.TryRead(fields[3].Substring(1),out var accepted)) {answer=-seq;Offer=null;return;}
            Offer=accepted;
        }

        internal void Apply(Preferences prefs)
        {
            if(!Linked || Offer==null) return;
            if(Change=='Q') prefs.Quality=Offer.Quality;
            else if(Change=='V') prefs.View=Offer.View;
            else if(Change=='M') prefs.Muted=Offer.Muted;
            else Offer.Apply(prefs);
        }

        internal void Resolve(bool accept)
        {
            if(!Linked || Offer==null) return;
            answer=accept?requestId:-requestId;
            Offer=null;next=0;
        }

        /// <summary>Read the drawn game canvas before the browser composites the frame. Never request screen access.</summary>
        internal IEnumerator Transmit()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string session=token;
            var end=new WaitForEndOfFrame();
            double nextFrame=0;
            while(Active && session==token)
            {
                yield return end;
                double now=Time.realtimeSinceStartupAsDouble;
                if(!Sharing || token!=session || !Application.isFocused || now<nextFrame) continue;
                TideMobileFrame(token);
                nextFrame=now+.25;
            }
#else
            yield break;
#endif
        }

#if UNITY_STANDALONE && !UNITY_EDITOR
        internal IEnumerator SampleFrame(byte[] jpeg)
        {
            var bytes=new byte[32+jpeg.Length];
            Encoding.ASCII.GetBytes(token,0,32,bytes,0);
            Buffer.BlockCopy(jpeg,0,bytes,32,jpeg.Length);
            using var req=new UnityWebRequest(origin+"/frame","POST",new DownloadHandlerBuffer(),new UploadHandlerRaw(bytes));
            req.redirectLimit=0;req.timeout=4;
            req.SetRequestHeader("Content-Type","application/octet-stream");
            yield return req.SendWebRequest();
            if(req.responseCode!=200) throw new InvalidOperationException("Preview upload failed: "+req.responseCode);
        }
#endif
        void StopFrames()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if(Sharing) TideMobileStop();
#endif
            Sharing=false;
        }

        void Close(string reason)
        {
            StopFrames();
            if(poll!=null) {poll.Abort();poll.Dispose();poll=null;}
            token=null;Linked=false;Code="";Message=reason;Offer=null;
        }

        internal IEnumerator Leave()
        {
            if(!Active) yield break;
            using var bye=Post("bye","");
            Close("");
            while(!bye.isDone) yield return null;
        }
        public void Dispose()=>Close("");
    }
}
