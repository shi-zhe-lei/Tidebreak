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

        [TestCase("Laminate",2_048,1_024)]
        [TestCase("LaminateDetail",2_048,1_024)]
        [TestCase("LaminateMask",2_048,1_024)]
        [TestCase("SprayFilm",512,512)]
        public void MultiChannelDataUsesLinearSamplingAndPreservesAlpha(string name,int w,int h)
        {
            var map=Resources.Load<Texture2D>(name);
            Assert.IsNotNull(map);
            string path=AssetDatabase.GetAssetPath(map);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            Assert.IsTrue(importer.mipmapEnabled);
            Assert.IsFalse(importer.alphaIsTransparency);
            Assert.IsFalse(importer.sRGBTexture);
            Assert.AreEqual(TextureWrapMode.Repeat,importer.wrapMode);
            importer.GetSourceTextureWidthAndHeight(out int width,out int height);
            Assert.AreEqual(w,width);
            Assert.AreEqual(h,height);
            Assert.IsTrue(importer.DoesSourceTextureHaveAlpha());
        }

        [TestCase("Exhaust")] [TestCase("Glaze")]
        public void WetGlassAndPlumesHaveAValidShader(string key)
        {
            var shader=Resources.Load<Shader>(key);
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
        }

        [Test]
        public void InspectionRigRespondsToSteeringLoadAndReducedMotion()
        {
            var root=new GameObject("Flight rig contract");
            var finish=Material("Lacquer");
            var eye=root.AddComponent<Camera>();
            eye.enabled=false;
            eye.transform.position=Vector3.back*9;
            var boat=new GameObject("Boat").AddComponent<MeshRenderer>();
            var prefs=new Preferences{Quality=3};
            prefs.GraphicsLevels[(int)Effect.Hull]=4;
            prefs.GraphicsLevels[(int)Effect.Heat]=2;
            // Old saves may still carry explicit off values for impact feedback.
            prefs.GraphicsLevels[(int)Effect.Wear]=1;
            prefs.GraphicsLevels[(int)Effect.Smoke]=1;
            prefs.GraphicsLevels[(int)Effect.Wet]=1;
            prefs.GraphicsLevels[(int)Effect.GlassDrops]=2;
            try
            {
                using var rig=new FlightRig(root.transform,finish);
                rig.Hull(3);
                void Pose(float t,float steer,float power,bool quiet=false)=>
                    rig.Pose(boat,t,62,steer,power,quiet,fine:prefs.Enabled(Effect.Hull),lens:eye,
                        options:prefs,landing:.76f,impact:.8f);
                Pose(0,0,0);
                var group=boat.transform.Find("Flight surfaces");
                var moving=group.Find("Hydraulics");
                var actuator=moving.Find("Trim actuator");
                var collar=moving.Find("Vectoring petals");
                var angle=collar.localRotation;
                float length=actuator.localScale.z;
                Pose(.2f,-.7f,1);
                Assert.Greater(Quaternion.Angle(angle,collar.localRotation),3);
                Assert.Greater(Mathf.Abs(length-actuator.localScale.z),.005f);
                var smoke=group.Find("Thermal wake").GetComponent<MeshRenderer>();
                Assert.IsTrue(smoke.enabled);
                var block=new MaterialPropertyBlock();
                boat.GetPropertyBlock(block);
                Assert.AreEqual(0,block.GetVector("_HullState").x);
                Assert.Greater(block.GetVector("_HullState").z,0);
                var canopy=group.Find("Laminated canopy").GetComponent<MeshRenderer>();
                Assert.Greater(canopy.sharedMaterial.GetVector("_GlassFilm").x,.5f);
                Pose(.3f,.2f,1,true);
                Assert.IsTrue(smoke.enabled,"Reduced motion retains a quieter smoke cue");
                var exhaust=smoke.sharedMaterial.GetVector("_Exhaust");
                Assert.AreEqual(0,exhaust.x,"Heat distortion is disabled under reduced motion");
                Assert.That(exhaust.y,Is.InRange(.01f,.55f));
                prefs.GraphicsLevels[(int)Effect.Hull]=1;
                Pose(.4f,0,0,true);
                Assert.IsTrue(smoke.enabled,"Hull detail does not govern collision smoke");
                Assert.IsFalse(moving.gameObject.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(boat.gameObject);
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(finish);
            }
        }

        [Test]
        public void CaptureMatchingHangarViews()
        {
            string live=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_BOAT_LIVE");
            string path=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_BOAT")??live;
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
            Horizon water=null;
            try
            {
                var prefs=new Preferences{Quality=2,GraphicsOverrides=0,GraphicsValues=0};
                water=new Horizon(lens,prefs);
                water.SetScene(0);
                using var rig=new FlightRig(root.transform,finish);
                var boat=Attach(root.transform,rig.Hull(3),finish);
                const float time=2.6f;
                boat.transform.position=Vector3.up*(.64f+new Course(0).Wave(Vector3.zero,time));
                boat.transform.rotation=Quaternion.Euler(-1.4f,0,0);

                void Render(string suffix,Vector3 aim,Vector3 offset,float fov,bool cockpit=false,
                            float speed=0,float boost=0,float impact=0)
                {
                    lens.transform.SetPositionAndRotation(boat.transform.TransformPoint(aim+offset),
                        boat.transform.rotation*Quaternion.LookRotation(-offset));
                    lens.fieldOfView=fov;
                    var pilot=new Pilot(0,3){X=5,Bumps=impact>0?3:0};
                    rig.Pose(boat,time,speed,.24f*boost,boost,speed==0,cockpit,fine:prefs.Enabled(Effect.Hull),
                        lens:lens,options:prefs,pilot:pilot,landing:speed>0?.91f:0,impact:impact,reset:true);
                    water.Frame(time,boat.transform,0,speed,boost,moored:speed==0);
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
                    int tier=suffix==""?4:1;
                    prefs.GraphicsLevels[(int)Effect.Hull]=tier;
                    prefs.GraphicsLevels[(int)Effect.Finish]=tier;
                    Pair(suffix);
                }
                if(!string.IsNullOrEmpty(live))
                {
                    path=Path.GetFullPath(live);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    foreach(var e in new[]{Effect.Wet,Effect.Heat,Effect.GlassDrops})
                        prefs.GraphicsLevels[(int)e]=Preferences.MaxLevel(e)+1;
                    water.PreviewQuality(2);
                    var aft=V(.62f,.53f,-3.56f);
                    var eye=V(3.61f,1.34f,-5.57f);
                    Render("heat.",aft,eye,38,speed:74,boost:1);
                    Render("hit.",aft,eye,38,speed:58,impact:.88f);
                    Render("chip.",V(1.94f,.21f,-.33f),V(3.29f,1.82f,-1.42f),36,speed:58,impact:.88f);
                    var seat=V(0,1.337f,-.274f);
                    var gaze=Quaternion.Euler(5.6f,0,0)*Fwd;
                    Render("canopy.",seat+gaze,-gaze,76,true,speed:63,impact:.85f);
                }
            }
            finally
            {
                water?.ReleaseEffects();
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
