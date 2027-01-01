using System.Collections;
using System.Text;
using UnityEngine.Networking;

namespace Tidebreak.Net
{
    /// <summary>One terminal message per session. Only the matching session may clear the page-exit hook.</summary>
    internal sealed class Departure
    {
        readonly string url;
        string packet;
        internal static int Sending {get;private set;}

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void TideArmLeave(string url,string body);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern int TideEndLeave(string url,string body,int send);
#endif

        internal Departure(string endpoint,string body)
        {
            url=endpoint;
            packet=body;
#if UNITY_WEBGL && !UNITY_EDITOR
            TideArmLeave(url,packet);
#endif
        }

        internal void Cancel()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if(packet!=null) TideEndLeave(url,packet,0);
#endif
            packet=null;
        }

        /// <summary>The menu can return immediately. Native shutdown gives pending departures a bounded grace period.</summary>
        internal static IEnumerator Finish(Departure notice)
        {
            if(notice?.packet==null) yield break;
            string body=notice.packet,url=notice.url;
            notice.packet=null;
#if UNITY_WEBGL && !UNITY_EDITOR
            if(TideEndLeave(url,body,1)!=0) yield break;
#endif
            Sending++;
            try
            {
                using var req=new UnityWebRequest(url,"POST",new DownloadHandlerBuffer(),
                    new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)));
                req.SetRequestHeader("Content-Type","text/plain");
                req.redirectLimit=0;
                req.timeout=2;
                req.SendWebRequest();
                while(!req.isDone) yield return null;
            }
            finally { Sending--; }
        }
    }
}
