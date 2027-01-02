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
            SaveLauncher(path);
        }

        /// <summary>Replace Unity's generated launcher layers on every Gradle export, including incremental builds.</summary>
        static void SaveLauncher(string library)
        {
            string root=Path.GetFullPath(Path.Combine(library,"..","launcher","src","main","res"));
            if(!Directory.Exists(root)) throw new BuildFailedException("Missing Android launcher resources.");
            void Write(string folder,string file,string text)
            {
                string dir=Path.Combine(root,folder);
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir,file),text);
            }

            // The launcher masks a 108 dp layer. All sail tips stay inside the central 66 dp circle.
            const string sails=@"
  <path android:fillColor=""#e1ff41"" android:pathData=""M25.5,66 L60,31 L48.5,65.5 Z""/>
  <path android:fillColor=""#fafff5"" android:pathData=""M53,66 L62.5,36 L75,60.5 L63,66 Z""/>
  <path android:fillColor=""#60efff"" android:pathData=""M31,69.5 L63,69.5 L83,61 L71,75 Z""/>
  <path android:fillColor=""#23bdde"" android:pathData=""M31,69.5 L63,69.5 L71,75 Z""/>";
            const string sea=@"
  <path android:fillColor=""#0d395a"" android:pathData=""M0,0 H108 V108 H0 Z""/>
  <path android:fillColor=""#0a2b4a"" android:pathData=""M0,53 L108,34 V108 H0 Z""/>
  <path android:fillColor=""#061c36"" android:pathData=""M0,81 L108,57 V108 H0 Z""/>
  <path android:fillColor=""#092c4b"" android:pathData=""M0,90 L108,66 V108 H0 Z""/>";
            string Vector(string body)=>$@"<vector xmlns:android=""{Android}"" android:width=""108dp"" android:height=""108dp""
    android:viewportWidth=""108"" android:viewportHeight=""108"">{body}
</vector>";
            string Adaptive(bool themed)=>$@"<adaptive-icon xmlns:android=""{Android}"">
  <background android:drawable=""@drawable/tide_sea""/>
  <foreground android:drawable=""@drawable/tide_sails""/>
  "+(themed?@"<monochrome android:drawable=""@drawable/tide_sails""/>":"")+"\n</adaptive-icon>";
            Write("drawable","tide_sails.xml",Vector(sails));
            Write("drawable","tide_sea.xml",Vector(sea));
            Write("mipmap-anydpi-v26","app_icon.xml",Adaptive(false));
            Write("mipmap-anydpi-v33","app_icon.xml",Adaptive(true));
            Write("mipmap-anydpi","app_icon.xml",Vector(sea+@"<group android:pivotX=""54"" android:pivotY=""54""
                android:scaleX=""1.34"" android:scaleY=""1.34"">"+sails+"</group>"));
            // Only the engine-generated bitmaps in the Gradle output can shadow our vectors.
            foreach(string density in new[]{"ldpi","mdpi","hdpi","xhdpi","xxhdpi","xxxhdpi"})
                foreach(string png in new[]{"app_icon.png","ic_launcher_background.png","ic_launcher_foreground.png"})
                    File.Delete(Path.Combine(root,"mipmap-"+density,png));
            Debug.Log("TIDEBREAK_ANDROID_ICON sails, sea, monochrome and legacy");
        }

        /// <summary>Resources folders are otherwise packed regardless of runtime call sites.</summary>
        public void OnProcessShader(Shader shader,ShaderSnippetData snippet,IList<ShaderCompilerData> data)
        {
            if(shader.name=="Tidebreak/MetalFX inputs") data.Clear();
        }
    }
}
#endif
