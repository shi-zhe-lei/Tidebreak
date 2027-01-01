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
    /// <summary>Exercise actual menu hit boxes and optional offscreen views without starting a race.</summary>
    public class GraphicsChecks
    {
        static string PathFor(string suffix)
        {
            string path=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_GRAPHICS");
            if(string.IsNullOrEmpty(path)) return null;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            return string.IsNullOrEmpty(suffix)?path:Path.ChangeExtension(path,suffix+".png");
        }

        [Test]
        public void LeanGridMatchesTheExtentAndCentreOfTheFullGrid()
        {
            var low=Horizon.OceanGrid(76);
            var high=Horizon.OceanGrid(116);
            try
            {
                Assert.Less(low.vertexCount,high.vertexCount*.45f);
                Assert.Less((low.vertices[0]-high.vertices[0]).magnitude,.01f);
                Assert.AreEqual(Vector3.zero,low.vertices[low.vertexCount/2]);
                Assert.AreEqual(high.bounds,low.bounds);
            }
            finally { Object.DestroyImmediate(low);Object.DestroyImmediate(high); }
        }

        [TestCase("Sea")]
        [TestCase("Sky")]
        [TestCase("Surface")]
        [TestCase("Lacquer")]
        public void ImportLightAndWaterShaders(string key)
        {
            var shader=Resources.Load<Shader>(key);
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader),key);
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) return;
            var material=Material(key);
            try
            {
                Assert.IsTrue(shader.isSupported);
                if(key=="Surface" || key=="Lacquer") Assert.GreaterOrEqual(material.FindPass("ShadowCaster"),0);
                if(key=="Sea") Assert.That(material.renderQueue,Is.InRange(2_501,2_999));
            }
            finally { Object.DestroyImmediate(material); }
        }

        [TestCase(1_600,900,0)]
        [TestCase(700,1_000,1)]
        public void AdvancedGridAndResetAreReachable(int width,int height,int language)
        {
            var root=new GameObject("Graphics panel");
            var ui=new Canvas2D(root.transform);
            var prefs=new Preferences { Quality=2,Language=language };
            var renderer=root.GetComponentInChildren<MeshRenderer>();
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            try
            {
                float w=Mathf.Min(826,width-Mathf.Max(34,width*.054f)*1.48f);
                float dx=(w-98)*.25f+6;
                for(int i=0;i<=(int)Effect.Count;i++)
                {
                    var deck=new Deck(ui,prefs){Tab=3};
                    float x=width*.5f+((i&1)==0?-dx:dx);
                    float y=(height-734)*.5f+256+i/2*51;
                    ui.Begin(width,height,new Vector2(x,height-y),true);
                    ui.Postcard(0,0,0,width,height);
                    deck.Settings();
                    ui.End();
                    Assert.AreEqual(Op.Tune,deck.Command);
                    Assert.AreEqual(i+1,deck.Value);
                    prefs.ChangeEffect(i);
                }
                Assert.Zero(prefs.GraphicsOverrides);
                var sample=new Deck(ui,prefs){Tab=3,Row=(int)Effect.Reflection};
                prefs.ChangeEffect((int)Effect.Bloom);
                prefs.ChangeEffect((int)Effect.Adaptive);
                ui.Begin(width,height,Vector2.zero,false);
                ui.Postcard(0,0,0,width,height);
                sample.Settings();
                ui.End();
                foreach(var v in mesh.vertices)
                    if(v.x<0 || v.x>1 || v.y<0 || v.y>1) Assert.Fail($"Menu outside window {v}");
                string path=PathFor(language==0?"":"portrait.en");
                if(path!=null) GhostHudChecks.Preview(path,renderer.sharedMaterial,mesh,width,height);
            }
            finally
            {
                Object.DestroyImmediate(renderer.sharedMaterial);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase(0,.023f)]
        [TestCase(1,.038f)]
        [TestCase(2,.013f)]
        [TestCase(3,.024f)]
        [TestCase(4,.031f)]
        [TestCase(5,.017f)]
        public void CourseWithWeatherAndReflection(int id,float fraction)
        {
            var path=PathFor("course"+id);
            if(path==null) return;
            Assert.AreNotEqual(GraphicsDeviceType.Null,SystemInfo.graphicsDeviceType);
            const int width=1_440,height=810;
            var globals=new Dictionary<string,Vector4>();
            foreach(string key in new[]{"_Horizon","_Zenith","_Shade","_SunTint","_SeaLight","_SeaDeep",
                "_SunVector","_Hull","_Stern","_Motion","_SurfaceTravel","_Lighting","_TideMirror","_Weather","_Ocean"})
                globals.Add(key,Shader.GetGlobalVector(key));
            int msaa=QualitySettings.antiAliasing;
            var noise=Shader.GetGlobalTexture("_BreakNoise");
            var reflection=Shader.GetGlobalTexture("_SeaMirror");
            var previous=RenderTexture.active;
            var scene=EditorSceneManager.NewPreviewScene();
            var root=new GameObject("Coastal light preview");
            SceneManager.MoveGameObjectToScene(root,scene);
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            var lens=new GameObject("View").AddComponent<Camera>();
            lens.enabled=false;
            lens.transform.SetParent(root.transform,false);
            lens.scene=scene;
            lens.targetTexture=target;
            lens.aspect=(float)width/height;
            lens.fieldOfView=64;
            var prefs=new Preferences {Quality=3};
            Horizon ocean=null;
            try
            {
                var track=new Course(id);
                ocean=new Horizon(lens,prefs);
                ocean.SetScene(id);
                var coast=new Coast(root.transform,track,Material("Surface"),false);
                const float time=5.4f;
                coast.Tick(time);
                var frame=track.Frame(fraction*track.Length);
                var craft=Attach(root.transform,Foil.Build(3),Material("Lacquer")).transform;
                craft.SetPositionAndRotation(frame.Pos+Vector3.up*(.62f+track.Wave(frame.Pos,time)),frame.Rotation);
                lens.transform.SetPositionAndRotation(craft.position+frame.Rotation*new Vector3(-2.6f,3.35f,-8.8f),
                    frame.Rotation*Quaternion.Euler(9,7,0));
                void Shot(string file,bool mirror)
                {
                    ocean.PreviewQuality(3,mirror);
                    ocean.Frame(time,craft,0,32,.12f);
                    Assert.AreEqual(mirror,ocean.MirrorWidth>0);
                    ocean.CaptureReflection();
                    lens.Render();
                    RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,width,height),0,0);
                    image.Apply();
                    RenderTexture.active=previous;
                    File.WriteAllBytes(file,image.EncodeToPNG());
                }
                Shot(path,true);
                if(id==0 || id==2)
                {
                    prefs.GraphicsOverrides=(1<<(int)Effect.Count)-1;
                    prefs.GraphicsValues=0;
                    Shot(PathFor("course"+id+".off"),false);
                }
            }
            finally
            {
                if(ocean!=null) ocean.PreviewQuality(3);
                RenderTexture.active=previous;
                lens.targetTexture=null;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
                foreach(var pair in globals) Shader.SetGlobalVector(pair.Key,pair.Value);
                Shader.SetGlobalTexture("_BreakNoise",noise);
                Shader.SetGlobalTexture("_SeaMirror",reflection);
                if(QualitySettings.antiAliasing!=msaa) QualitySettings.antiAliasing=msaa;
                var owned=new HashSet<Object>();
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true)) owned.Add(filter.sharedMesh);
                foreach(var draw in root.GetComponentsInChildren<MeshRenderer>(true)) owned.Add(draw.sharedMaterial);
                foreach(var volume in root.GetComponentsInChildren<Volume>(true))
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
