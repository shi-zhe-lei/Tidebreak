#if UNITY_ANDROID
using System.Collections.Generic;
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace Tidebreak.Tools
{
    /// <summary>Apply the LAN permissions to the generated library, including incremental builds.</summary>
    internal sealed class AndroidManifest : IPostGenerateGradleAndroidProject, IPreprocessShaders
    {
        const string Android="http://schemas.android.com/apk/res/android";
        public int callbackOrder=>100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string filename=Path.Combine(path,"src","main","AndroidManifest.xml");
            var xml=new XmlDocument();
            xml.Load(filename);
            var manifest=xml.DocumentElement;
            var app=(XmlElement)manifest?.SelectSingleNode("application");
            if(app==null) throw new BuildFailedException("Android manifest has no application.");
            var ns=new XmlNamespaceManager(xml.NameTable);
            ns.AddNamespace("android",Android);
            foreach(string suffix in new[]{"INTERNET","ACCESS_NETWORK_STATE","ACCESS_WIFI_STATE","CHANGE_WIFI_MULTICAST_STATE"})
            {
                string permission="android.permission."+suffix;
                if(manifest.SelectSingleNode($"uses-permission[@android:name='{permission}']",ns)!=null) continue;
                var node=xml.CreateElement("uses-permission");
                node.SetAttribute("name",Android,permission);
                manifest.InsertBefore(node,app);
            }
            // A local room is reached directly at its LAN HTTP address.
            app.SetAttribute("usesCleartextTraffic",Android,"true");
            xml.Save(filename);
        }

        /// <summary>Resources folders are otherwise packed regardless of runtime call sites.</summary>
        public void OnProcessShader(Shader shader,ShaderSnippetData snippet,IList<ShaderCompilerData> data)
        {
            if(shader.name=="Tidebreak/MetalFX inputs") data.Clear();
        }
    }
}
#endif
