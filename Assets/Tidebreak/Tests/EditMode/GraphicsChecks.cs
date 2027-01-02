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

        [Test]
        public void ChartKeepsSixNativePostcardsWithoutPowerOfTwoResampling()
        {
            var chart=Resources.Load<Texture2D>("Coasts");
            Assert.IsNotNull(chart);
            Assert.AreEqual(2*512,chart.width);
            Assert.AreEqual(3*256,chart.height);
            Assert.Greater(chart.mipmapCount,1);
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
                float panel=Mathf.Min(826,width-Mathf.Max(34,width*.054f)*1.48f);
                float span=panel-86,cell=(span-10)*.5f;
                float x0=(width-panel)*.5f+43,y0=(height-734)*.5f;
                var visited=new bool[(int)Effect.Count];
                void Press(int group,float x,float y,Op command,int value)
                {
                    var deck=new Deck(ui,prefs){Tab=3};
                    deck.SelectGroup(group);
                    ui.Begin(width,height,new Vector2(x,height-y),true);
                    ui.Postcard(0,0,0,width,height);
                    deck.Settings();
                    ui.End();
                    Assert.AreEqual(command,deck.Command,$"Panel {group} / {value}");
                    Assert.AreEqual(value,deck.Value);
                }
                for(int group=0;group<Deck.Categories.Length;group++)
                {
                    Press(0,x0+span*(group+.5f)/Deck.Categories.Length,y0+249,Op.Display,3+group);
                    var rows=Deck.Categories[group];
                    for(int i=0;i<rows.Length;i++)
                    {
                        int id=(int)rows[i];
                        visited[id]=true;
                        float x=x0+(i%2)*(cell+10),y=y0+306+i/2*55;
                        Press(group,x+cell*.50f,y,Op.Guide,id);
                        Press(group,x+cell*.91f,y,Op.Tune,id+1);
                        prefs.ChangeEffect(id,1);
                        Press(group,x+cell*.60f,y,Op.Tune,-id-1);
                        prefs.ChangeEffect(id,-1);
                        prefs.GraphicsLevels[id]=Preferences.MaxLevel(rows[i])+1;
                    }
                    if((rows.Length&1)!=0)
                    {
                        float last=y0+306+(rows.Length-1)/2*55;
                        Press(group,x0+(cell+10)+cell*.9f,last,Op.None,0);
                    }
                    var sample=new Deck(ui,prefs){Tab=3};
                    sample.SelectGroup(group);
                    ui.Begin(width,height,Vector2.zero,false);
                    ui.Postcard(0,0,0,width,height);
                    sample.Settings();
                    ui.End();
                    foreach(var v in mesh.vertices)
                        if(v.x<0 || v.x>1 || v.y<0 || v.y>1) Assert.Fail($"Group {group} outside window {v}");
                    string suffix=language==0?"":"portrait.en";
                    if(group>0) suffix=language==0?"group"+group:suffix+".group"+group;
                    string path=PathFor(suffix);
                    if(path!=null) GhostHudChecks.Preview(path,renderer.sharedMaterial,mesh,width,height);
                    Press(group,x0+33,y0+574,Op.Tune,(int)Effect.Count+1);
                    prefs.ChangeEffect((int)Effect.Count);
                    Assert.Zero(prefs.GraphicsOverrides);
                    foreach(var e in rows) Assert.IsFalse(prefs.Pinned(e));
                }
                int controls=0;
                for(int i=0;i<visited.Length;i++)
                {
                    Assert.AreEqual(Preferences.Selectable((Effect)i,Preferences.Android),visited[i]);
                    if(visited[i]) controls++;
                }
                prefs.GraphicsLevels[(int)Effect.Upscale]=7;
                prefs.GraphicsLevels[(int)Effect.FrameGeneration]=2;
                var guide=new Deck(ui,prefs){Tab=3};
                guide.OpenGuide((int)Deck.Categories[0][0]);
                var explained=new HashSet<string>();
                for(int i=0;i<controls;i++)
                {
                    int row=guide.Row;
                    Assert.IsTrue(guide.Reading);
                    Assert.IsTrue(visited[row]);
                    visited[row]=false;
                    Assert.IsTrue(explained.Add(guide.Explain((Effect)row,false)));
                    Assert.IsTrue(explained.Add(guide.Explain((Effect)row,true)));
                    ui.Begin(width,height,Vector2.zero,false);
                    ui.Postcard(0,0,0,width,height);
                    guide.Settings();
                    ui.End();
                    if(row==(int)Effect.Finish || row==(int)Effect.Upscale || row==(int)Effect.FrameGeneration)
                    {
                        string shot=PathFor("help-"+(Effect)row+(language==0?"":".en"));
                        if(shot!=null) GhostHudChecks.Preview(shot,renderer.sharedMaterial,mesh,width,height);
                    }
                    if(row==(int)Effect.Upscale)
                    {
                        prefs.ChangeEffect(row,1);
                        Assert.AreEqual(7,prefs.Level(Effect.Upscale));
                        Assert.IsTrue(explained.Add(guide.Explain(Effect.Upscale,false)));
                        Assert.IsTrue(explained.Add(guide.Explain(Effect.Upscale,true)));
                        ui.Begin(width,height,Vector2.zero,false);
                        ui.Postcard(0,0,0,width,height);
                        guide.Settings();
                        ui.End();
                        foreach(var v in mesh.vertices)
                            if(v.x<0 || v.x>1 || v.y<0 || v.y>1) Assert.Fail($"Temporal guide outside window {v}");
                        string shot=PathFor("help-Upscale-Temporal"+(language==0?"":".en"));
                        if(shot!=null) GhostHudChecks.Preview(shot,renderer.sharedMaterial,mesh,width,height);
                        // Exercise both layouts without changing the system clipboard.
                        var pointer=new Vector2(x0+span-90,height-y0-538);
                        ui.Begin(width,height,pointer,true);
                        guide.Settings();
                        ui.End();
                        Assert.AreEqual(Op.None,guide.Command);
                        try
                        {
                            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                                new System.Text.RegularExpressions.Regex("TIDEBREAK_METALFX.*code=59"));
                            MetalBridge.Fail(MetalBridge.Temporal,59,"test");
                            ui.Begin(width,height,pointer,true);
                            ui.Postcard(0,0,0,width,height);
                            guide.Settings();
                            ui.End();
                            Assert.AreEqual(Op.CopyMetal,guide.Command);
                            string failed=PathFor("help-MetalFault"+(language==0?"":".en"));
                            if(failed!=null) GhostHudChecks.Preview(failed,renderer.sharedMaterial,mesh,width,height);
                        }
                        finally { MetalBridge.Retry(MetalBridge.Temporal); }
                        prefs.ChangeEffect(row,-1);
                    }
                    guide.BrowseGuide(1);
                }
                Assert.AreEqual((int)Deck.Categories[0][0],guide.Row);
                guide.BrowseGuide(-1);
                Assert.AreEqual(Deck.Categories.Length-1,guide.Group);
                guide.CloseGuide();
                Assert.IsFalse(guide.Reading);
            }
            finally
            {
                Object.DestroyImmediate(renderer.sharedMaterial);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(root);
            }
        }


        [TestCase(700,1_000,false,0)]
        [TestCase(700,1_456,false,1)]
        [TestCase(1_260,900,false,1)]
        [TestCase(900,1_000,true,1)]
        [TestCase(1_600,900,true,0)]
        public void TouchSettingsKeepTargetsSeparateAndRetainTheSelectedPage(int width,int height,bool tablet,int language)
        {
            var root=new GameObject("Touch settings");
            var ui=new Canvas2D(root.transform);
            var options=new Preferences {Language=language,Refresh=120};
            var deck=new Deck(ui,options,true);
            try
            {
                void Draw(Vector2? click=null,Mode mode=Mode.Sprint)
                {
                    deck.Begin(Vector2.zero,false);
                    ui.SetTouchLayout(true,tablet);
                    var at=click??Vector2.zero;
                    ui.Begin(width,height,new Vector2(at.x,height-at.y),click.HasValue);
                    deck.Settings(mode);
                    ui.End();
                }
                void Hit(Vector2 point,Op command,int value=0)
                {
                    Draw(point);
                    Assert.AreEqual(command,deck.Command);
                    Assert.AreEqual(value,deck.Value);
                }
                Draw();
                var display=deck.touchOptions;
                Hit(display.TabBox(4).center,Op.About,4);
                Hit(display.TabBox(3).center,Op.Display,3);
                Hit(display.Done.center,Op.Back);
                Hit(display.RowBox(2).center,Op.Tune,3);
                Hit(display.Note.center,Op.None);
                deck.Tab=1;
                Draw();
                var sound=deck.touchOptions.RowBox(1);
                Hit(new Vector2(sound.xMax-14,sound.y+14),Op.Tune,2);
                Hit(new Vector2(sound.xMax-Mathf.Min(436,sound.width*.48f)+14,sound.yMax-14),Op.Tune,-2);

                deck.Tab=2;deck.Row=7;
                Draw();
                var ghost=deck.touchOptions.RowBox(7);
                Draw(ghost.center,Mode.Versus);
                Assert.AreEqual(Op.None,deck.Command);
                Hit(new Vector2(ghost.x+17,ghost.center.y),Op.Tune,8);

                deck.Tab=3;deck.SelectGroup(1);
                Draw();
                var first=deck.touchOptions;
                Hit(first.Reset.center,Op.Tune,(int)Effect.Count+1);
                Hit(first.GroupBox(7).center,Op.Display,10);
                var entries=Deck.Categories[1];
                for(int page=0;page<first.Pages;page++)
                {
                    Draw();
                    var layout=deck.touchOptions;
                    Assert.AreEqual(page,layout.Page);
                    var targets=new List<Rect>();
                    for(int n=0;n<5;n++) targets.Add(layout.TabBox(n));
                    for(int n=0;n<8;n++) targets.Add(layout.GroupBox(n));
                    targets.Add(layout.Reset);
                    targets.Add(layout.Done);
                    if(layout.Pages>1) {targets.Add(layout.PageBox(0));targets.Add(layout.PageBox(1));}
                    for(int n=0;n<entries.Length;n++)
                    {
                        var item=layout.RowBox(n);
                        if(n/layout.PerPage!=page) { Assert.Zero(item.width);continue; }
                        targets.Add(item);
                    }
                    for(int n=0;n<targets.Count;n++)
                    {
                        var box=targets[n];
                        Assert.GreaterOrEqual(box.width,ui.TapSize);
                        Assert.GreaterOrEqual(box.height,ui.TapSize);
                        Assert.IsTrue(box.xMin>=0 && box.yMin>=0 && box.xMax<=ui.W && box.yMax<=ui.H);
                        for(int j=0;j<n;j++) Assert.IsFalse(box.Overlaps(targets[j]),$"Touch targets {n} and {j} overlap");
                    }
                    if(page+1<first.Pages) Hit(layout.PageBox(1).center,Op.None);
                }
                int last=entries.Length-1;
                var tail=deck.touchOptions.RowBox(last);
                Hit(new Vector2(tail.xMax-12,tail.center.y),Op.Tune,(int)entries[last]+1);
                Hit(new Vector2(tail.x+13,tail.center.y),Op.Guide,(int)entries[last]);
                deck.OpenGuide(deck.Value);
                float top=(height-Mathf.Min(height-24,1_186))*.5f;
                Hit(new Vector2(width*.5f,top+203),Op.Tune,(int)entries[last]+1);
                deck.CloseGuide();
                Draw();
                Assert.AreEqual(first.Pages-1,deck.touchOptions.Page);
                if(first.Pages>1)
                {
                    Hit(deck.touchOptions.PageBox(1).center,Op.None);
                    Draw();
                    Assert.Zero(deck.touchOptions.Page);
                }
            }
            finally
            {
                Object.DestroyImmediate(ui.InkMaterial);
                Object.DestroyImmediate(ui.Batch);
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
                var coast=new Coast(root.transform,track,Material("Surface"),false);
                ocean.SetScene(id,coast.Banks);
                if(SystemInfo.SupportsTextureFormat(TextureFormat.R8))
                {
                    Assert.IsTrue(ocean.HasShoreField);
                    prefs.GraphicsLevels[(int)Effect.ShoreFoam]=1;
                    ocean.PreviewQuality(3);
                    Assert.IsTrue(ocean.HasShoreField,"Shallows still use the waterline");
                    prefs.GraphicsLevels[(int)Effect.Transparency]=1;
                    ocean.PreviewQuality(3);
                    Assert.IsFalse(ocean.HasShoreField);
                    prefs.GraphicsLevels[(int)Effect.ShoreFoam]=0;
                    ocean.PreviewQuality(3);
                    Assert.IsTrue(ocean.HasShoreField,"Shore foam works on opaque water");
                    prefs.GraphicsLevels[(int)Effect.Transparency]=0;
                }
                const float time=5.4f;
                coast.Tick(time);
                var frame=track.Frame(fraction*track.Length);
                var finish=Material("Lacquer");
                using var rig=new FlightRig(root.transform,finish);
                var craft=Attach(root.transform,Foil.Build(3),finish).transform;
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
                    for(int i=0;i<(int)Effect.Count;i++) prefs.GraphicsLevels[i]=1;
                    Shot(PathFor("course"+id+".off"),false);
                }
            }
            finally
            {
                if(ocean!=null) ocean.PreviewQuality(3);
                ocean?.ReleaseEffects();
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
