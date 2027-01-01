using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace Tidebreak.Tools
{
    /// <summary>Describe the opt-in room traffic and refresh the Mac signature over the final property list.</summary>
    static class LocalNetworkNotice
    {
        [PostProcessBuild(500)]
        static void IncludePurpose(BuildTarget target,string output)
        {
            if(target!=BuildTarget.StandaloneOSX) return;
            string plist=Path.Combine(output,"Contents","Info.plist");
            if(!File.Exists(plist)) return;
            string xml=File.ReadAllText(plist);
            if(xml.Contains("<key>NSLocalNetworkUsageDescription</key>")) return;
            int at=xml.LastIndexOf("</dict>",StringComparison.Ordinal);
            if(at<0) throw new InvalidDataException("Expected an XML Info.plist.");
            const string note="<key>NSLocalNetworkUsageDescription</key>\n"+
                "<string>局域网用于搜索房间、对战、手机单机分享和观战。 Find rooms, race, share the game with phones and spectate on your local network.</string>\n";
            File.WriteAllText(plist,xml.Insert(at,note),new UTF8Encoding(false));
#if UNITY_STANDALONE_OSX
            UnityEditor.OSXStandalone.MacOSCodeSigning.CodeSignAppBundle(output);
            Debug.Log("TIDEBREAK_MAC Refreshed bundle signature after local network usage notice");
#else
            throw new InvalidOperationException("Switch to the macOS build target before building the app.");
#endif
        }
    }
}
