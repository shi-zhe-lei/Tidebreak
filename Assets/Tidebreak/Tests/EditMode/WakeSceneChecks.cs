using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak.Tests
{
    /// <summary>Optional offscreen capture of the production hull, water and spray without a player scene.</summary>
    public class WakeSceneChecks
    {
        const int Width=1_440,Height=810;
        enum Shot { Straight,Turn,Night }

        [Test]
        public void TakeoffStopsEmissionWithoutErasingExistingFoam()
        {
            var root=new GameObject("Contact test");
            var lens=root.AddComponent<Camera>();
            lens.enabled=false;
            lens.transform.position=V(0,4,-12);
            var hull=new GameObject("Runner").transform;
            var wake=new Wake(root.transform,lens);
            var renderer=root.GetComponentInChildren<MeshRenderer>();
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            try
            {
                void Draw(int tick,float height,bool moored=false)
                {
                    hull.position=V(0,.64f+height,tick);
                    wake.Begin(tick/48f,3);
                    if(!moored) wake.Ship(hull,48,height,0,0,true,false);
                    wake.End();
                }
                float LastFoamZ()
                {
                    var positions=mesh.vertices;
                    var uv=mesh.uv;
                    var colors=mesh.colors32;
                    float z=float.NegativeInfinity;
                    for(int i=0;i<uv.Length;i++)
                        if(uv[i].x>=4 && uv[i].x<=5 && colors[i].a>0)
                            z=Max(z,positions[i].z);
                    return z;
                }

                for(int i=0;i<=12;i++) Draw(i,0);
                Assert.Greater(LastFoamZ(),8);
                for(int i=13;i<=22;i++) Draw(i,2);
                Assert.That(LastFoamZ(),Is.InRange(11f,13f));
                for(int i=23;i<=70;i++) Draw(i,2);
                Assert.IsTrue(renderer.enabled,"The nozzles still emit in flight");
                foreach(var uv in mesh.uv) Assert.That(uv.x,Is.InRange(2f,3f));
                Draw(71,0,true);
                Assert.IsFalse(renderer.enabled,"Moored hulls have no jet or wake");
                wake.Reset(null);
                Draw(72,0);
                Assert.AreEqual(float.NegativeInfinity,LastFoamZ());
                wake.Begin(2,3);
                wake.Splash(V(2,9,5),1);
                wake.End();
                Assert.That(mesh.bounds.center.y,Is.EqualTo(0).Within(.05f),"Landing starts at the waterline");
            }
            finally
            {
                Object.DestroyImmediate(renderer.sharedMaterial);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(hull.gameObject);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void CaptureMovingWakes()
        {
            string path=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_WAKE");
            if(string.IsNullOrEmpty(path)) return;
            Assert.AreNotEqual(GraphicsDeviceType.Null,SystemInfo.graphicsDeviceType,
                "Wake samples require an editor graphics device.");
            path=Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Capture(path,Shot.Straight);
            Capture(Path.ChangeExtension(path,"turn.png"),Shot.Turn);
            Capture(Path.ChangeExtension(path,"night.png"),Shot.Night);
        }

        // Follow a straight or circular track. At four seconds both tracks cross the origin facing +Z.
        static void Capture(string path,Shot shot)
        {
            var globals=new Dictionary<string,Vector4>();
            foreach(string name in new[]{"_Horizon","_Zenith","_Shade","_SunTint","_SeaLight","_SeaDeep",
                "_SunVector","_Hull","_Stern","_Motion","_SurfaceTravel","_Lighting","_TideMirror","_Weather","_Ocean"})
                globals.Add(name,Shader.GetGlobalVector(name));
            int msaa=QualitySettings.antiAliasing;
            var noise=Shader.GetGlobalTexture("_BreakNoise");
            var previous=RenderTexture.active;
            var scene=EditorSceneManager.NewPreviewScene();
            var root=new GameObject("Wake capture");
            SceneManager.MoveGameObjectToScene(root,scene);
            var target=RenderTexture.GetTemporary(Width,Height,24,RenderTextureFormat.ARGB32);
            var image=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            var lens=new GameObject("Follow camera").AddComponent<Camera>();
            lens.enabled=false;
            lens.transform.SetParent(root.transform,false);
            lens.scene=scene;
            lens.targetTexture=target;
            lens.aspect=(float)Width/Height;
            Horizon ocean=null;
            try
            {
                bool turn=shot==Shot.Turn,night=shot==Shot.Night;
                var track=new Course(night?2:0);
                // Leave reflection quality at zero to avoid writing any project-wide URP settings.
                ocean=new Horizon(lens,new Preferences());
                ocean.SetScene(track.Id);
                var wake=new Wake(root.transform,lens);
                wake.Reset(track);
                var finish=Material("Lacquer");
                var hull=Attach(root.transform,Foil.Build(3),finish).transform;
                var rival=night?Attach(root.transform,Foil.Build(0),finish).transform:null;
                const float speed=72,radius=100;
                float steer=turn?.78f:0,boost=night?.75f:0;
                lens.fieldOfView=turn?57:62;
                for(int frame=0;frame<=(shot==Shot.Straight?61:60);frame++)
                {
                    float time=3+frame/60f,s=(time-4)*speed;
                    float angle=turn?s/radius:0;
                    var pos=turn?V(radius*(1-Cos(angle)),0,radius*Sin(angle)):V(0,0,s);
                    var heading=Quaternion.Euler(0,angle*Rad2Deg,0);
                    float wave=track.Wave(pos,time);
                    hull.SetPositionAndRotation(pos+Vector3.up*(.64f+wave),
                        heading*Quaternion.Euler(-1.36f,steer*5.7f,-steer*13.5f));
                    var eye=turn?V(-25,18,-31):night?V(-2,7,-15):V(0,5.3f,-12.5f);
                    var aim=turn?V(1,0,-15):V(0,1.59f,6.3f);
                    lens.transform.SetPositionAndRotation(pos+heading*eye+Vector3.up*(wave*.33f),
                        heading*Quaternion.LookRotation(aim-eye));
                    wake.Begin(time,3);
                    wake.Ship(hull,speed,0,steer,boost,true,false);
                    if(night)
                    {
                        var other=pos+V(10,0,32);
                        other.y=.64f+track.Wave(other,time);
                        rival.SetPositionAndRotation(other,Quaternion.Euler(-1.36f,0,0));
                        wake.Ship(rival,speed,0,0,0,false,false);
                    }
                    wake.End();
                    ocean.Frame(time,hull,0,speed,boost);
                    if(frame<60) continue;
                    lens.Render();
                    RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,Width,Height),0,0);
                    image.Apply();
                    RenderTexture.active=previous;
                    File.WriteAllBytes(frame==60?path:Path.ChangeExtension(path,"next.png"),image.EncodeToPNG());
                }
            }
            finally
            {
                ocean?.ReleaseEffects();
                RenderTexture.active=previous;
                lens.targetTexture=null;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
                foreach(var pair in globals) Shader.SetGlobalVector(pair.Key,pair.Value);
                Shader.SetGlobalTexture("_BreakNoise",noise);
                if(QualitySettings.antiAliasing!=msaa) QualitySettings.antiAliasing=msaa;
                // Runtime Dispose defers destruction. Only release resources owned by this preview here.
                var owned=new HashSet<Object>();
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
