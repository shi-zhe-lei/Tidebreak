using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static Tidebreak.Geo;

namespace Tidebreak.Tests
{
    /// <summary>Optional production hull comparison. No race controller, saved settings or player are needed.</summary>
    public class BoatFinishChecks
    {
        const int Width=1_600,Height=1_000;

        [Test]
        public void FinishHasTheExpectedShaderAndIndependentControls()
        {
            var shader=Resources.Load<Shader>("Lacquer");
            Assert.IsNotNull(shader);
            Assert.AreEqual("Tidebreak/Racing finish",shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var prefs=new Preferences{Quality=2};
            prefs.ChangeEffect((int)Effect.Hull);
            Assert.IsFalse(prefs.Enabled(Effect.Hull));
            Assert.IsTrue(prefs.Enabled(Effect.Finish));
            prefs.ChangeEffect((int)Effect.Finish);
            prefs.ChangeEffect((int)Effect.Hull);
            Assert.IsTrue(prefs.Enabled(Effect.Hull));
            Assert.IsFalse(prefs.Enabled(Effect.Finish));
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) return;
            var finish=Material("Lacquer");
            try {Assert.GreaterOrEqual(finish.FindPass("ShadowCaster"),0);}
            finally {Object.DestroyImmediate(finish);}
        }

        [Test]
        public void CaptureMatchingHangarViews()
        {
            string path=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_BOAT");
            if(string.IsNullOrEmpty(path)) return;
            Assert.AreNotEqual(GraphicsDeviceType.Null,SystemInfo.graphicsDeviceType);
            path=Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var globals=new Dictionary<string,Vector4>();
            foreach(string key in new[]{"_Horizon","_Zenith","_Shade","_SunTint","_SeaLight","_SeaDeep",
                "_SunVector","_Hull","_Stern","_Motion","_SurfaceTravel","_Lighting","_TideMirror","_Weather","_Ocean"})
                globals.Add(key,Shader.GetGlobalVector(key));
            var previous=RenderTexture.active;
            var noise=Shader.GetGlobalTexture("_BreakNoise");
            var mirror=Shader.GetGlobalTexture("_SeaMirror");
            int msaa=QualitySettings.antiAliasing;
            var scene=EditorSceneManager.NewPreviewScene();
            var root=new GameObject("Boat comparison");
            SceneManager.MoveGameObjectToScene(root,scene);
            var target=RenderTexture.GetTemporary(Width,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var image=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            var lens=new GameObject("Detail camera").AddComponent<Camera>();
            lens.enabled=false;
            lens.transform.SetParent(root.transform,false);
            lens.scene=scene;
            lens.targetTexture=target;
            lens.aspect=(float)Width/Height;
            var finish=Material("Lacquer");
            try
            {
                var prefs=new Preferences{Quality=2,GraphicsOverrides=0,GraphicsValues=0};
                var water=new Horizon(lens,prefs);
                water.SetScene(0);
                using var rig=new FlightRig(root.transform,finish);
                var boat=Attach(root.transform,rig.Hull(3),finish);
                const float time=2.6f;
                boat.transform.position=Vector3.up*(.64f+new Course(0).Wave(Vector3.zero,time));
                boat.transform.rotation=Quaternion.Euler(-1.4f,0,0);

                void Render(string suffix,Vector3 aim,Vector3 offset,float fov)
                {
                    lens.transform.SetPositionAndRotation(boat.transform.TransformPoint(aim+offset),
                        boat.transform.rotation*Quaternion.LookRotation(-offset));
                    lens.fieldOfView=fov;
                    rig.Pose(boat,time,0,0,0,true,fine:prefs.Enabled(Effect.Hull),lens:lens);
                    water.Frame(time,boat.transform,0,0,0,moored:true);
                    lens.Render();
                    RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,Width,Height),0,0);
                    image.Apply();
                    RenderTexture.active=previous;
                    string name=string.IsNullOrEmpty(suffix)?path:Path.ChangeExtension(path,suffix+"png");
                    File.WriteAllBytes(name,image.EncodeToPNG());
                }

                // Fix water time, lens, livery, lighting and all other effects across both passes.
                void Pair(string suffix)
                {
                    water.PreviewQuality(2);
                    Render(suffix,V(0,.66f,-.74f),V(7.62f,4.98f,-7.32f),36);
                    Render("engine."+suffix,V(1.13f,.72f,-3.47f),V(1.63f,.54f,-2.46f),36);
                    Render("duct."+suffix,V(1.62f,.64f,-.48f),V(2.21f,2.22f,1.43f),38);
                }

                foreach(string suffix in new[]{"before.",""})
                {
                    prefs.ChangeEffect((int)Effect.Hull);
                    prefs.ChangeEffect((int)Effect.Finish);
                    Pair(suffix);
                }
            }
            finally
            {
                RenderTexture.active=previous;
                lens.targetTexture=null;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
                if(QualitySettings.antiAliasing!=msaa) QualitySettings.antiAliasing=msaa;
                foreach(var pair in globals) Shader.SetGlobalVector(pair.Key,pair.Value);
                Shader.SetGlobalTexture("_BreakNoise",noise);
                Shader.SetGlobalTexture("_SeaMirror",mirror);
                // FlightRig already released its own meshes. Release only surviving preview resources.
                var owned=new HashSet<Object>{finish};
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>()) owned.Add(filter.sharedMesh);
                foreach(var draw in root.GetComponentsInChildren<MeshRenderer>()) owned.Add(draw.sharedMaterial);
                foreach(var volume in root.GetComponentsInChildren<Volume>())
                {
                    owned.Add(volume.profile);
                    foreach(var component in volume.profile.components) owned.Add(component);
                }
                EditorSceneManager.ClosePreviewScene(scene);
                foreach(var item in owned) if(item) Object.DestroyImmediate(item);
            }
        }
    }
}
