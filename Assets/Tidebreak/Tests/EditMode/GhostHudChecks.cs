using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class GhostHudChecks
    {
        sealed class EmptyProfile : GhostRecords
        {
            protected override string ReadLine(string key)=>"";
            protected override float ReadTime(string key)=>0;
        }

        [Test]
        public void GapUsesTheSameDistanceAndNamesTheLeadingPilot()
        {
            var tape=new Replay();
            for(int i=0;i<4;i++) tape.Record(new Pilot(0,0){S=i*6});
            float ahead=Deck.GhostDelta(tape,15,.17f);
            float behind=Deck.GhostDelta(tape,9,.42f);
            Assert.AreEqual("领先 0.08 秒",Deck.GhostGap(false,ahead));
            Assert.AreEqual("BEHIND 0.27 S",Deck.GhostGap(true,behind));
            Assert.AreEqual("持平",Deck.GhostGap(false,-.003f));
        }

        [TestCase(1_260,900,0)]
        [TestCase(1_600,900,1)]
        [TestCase(700,1_000,0)]
        [TestCase(700,1_244,1)]
        public void EventAndPauseSwitchesWorkAndHudFitsTheCentre(int width,int height,int language)
        {
            var owner=new GameObject("Ghost instruments");
            var ui=new Canvas2D(owner.transform);
            var options=new Preferences{RaceGhost=true,Language=language};
            var renderer=owner.GetComponentInChildren<MeshRenderer>();
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            try
            {
                var run=new RegattaRun(new Race(new Course(1)),new EmptyProfile());
                Assert.IsTrue(run.DemoGhost);
                var deck=new Deck(ui,options);
                void Begin(float y,bool click=true)=>ui.Begin(width,height,new Vector2(width/2f,height/2f-y),click);
                Begin(579+28-374);
                ui.Postcard(1,0,0,ui.W,ui.H);
                deck.EventList();
                ui.End();
                Assert.AreEqual(Op.Ghost,deck.Command);
                var path=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_GHOST");
                if(width==1_260 && !string.IsNullOrEmpty(path)) Preview(path,renderer.sharedMaterial,mesh);
                Begin(416+28-305);
                deck=new Deck(ui,options);
                deck.Paused(false,run);
                Assert.AreEqual(Op.Ghost,deck.Command);
                Begin(246+7*46-367);
                deck=new Deck(ui,options){Tab=2};
                deck.Settings(Mode.Sprint);
                Assert.AreEqual(Op.Tune,deck.Command);
                Assert.AreEqual(8,deck.Value);
                Begin(0,false);
                run.Countdown=0;
                run.Advance(.12f,default);
                deck.GhostHud(run,new CourseRail(ui.W,ui.H-76),new TouchLayout(ui.W,ui.H).Edge);
                ui.End();
                Assert.IsTrue(renderer.enabled);
                bool tall=height>width;
                foreach(var v in mesh.vertices)
                {
                    float x=v.x*ui.W,y=v.y*ui.H;
                    bool label=tall?x>=ui.Mid-82 && x<=ui.Mid+82 && y>96 && y<151:
                        x>155 && x<ui.Mid-145 && y>74 && y<108;
                    bool marker=x>ui.W-39 && x<ui.W-12 && y>180 && y<ui.H-52;
                    if(!label && !marker)
                        Assert.Fail($"Ghost HUD out of bounds at {x}, {y}");
                }
                Begin(0,false);
                options.ToggleGhost(Mode.Sprint);
                deck.GhostHud(run,new CourseRail(ui.W,ui.H-76),new TouchLayout(ui.W,ui.H).Edge);
                ui.End();
                Assert.IsFalse(renderer.enabled);
            }
            finally
            {
                Object.DestroyImmediate(renderer.sharedMaterial);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(owner);
            }
        }

        // Render a UI mesh over an atlas still, without a game scene.
        internal static void Preview(string path,Material material,Mesh mesh,int width=1_260,int height=900)
        {
            var target=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
            var old=RenderTexture.active;
            var sample=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;
                GL.Clear(true,true,Color.black);
                Assert.IsTrue(material.SetPass(0));
                Graphics.DrawMeshNow(mesh,Matrix4x4.identity);
                sample.ReadPixels(new Rect(0,0,width,height),0,0);
                sample.Apply();
                System.IO.File.WriteAllBytes(path,sample.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(sample);
            }
        }
    }
}
