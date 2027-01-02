using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Tidebreak.Net;
using Object=UnityEngine.Object;

namespace Tidebreak.Tests
{
    public class TouchMenuChecks
    {
        [TestCase(2_400,1_080,460,0,false)]
        [TestCase(1_920,1_080,420,360,false)]
        [TestCase(1_920,1_080,420,240,true)]
        [TestCase(1_280,800,210,210,true)]
        [TestCase(2_048,1_536,0,0,true)]
        [TestCase(2_400,1_080,0,0,false)]
        public void LayoutUsesDensityBeforeAspect(int w,int h,int dpi,int system,bool large)
        {
            Assert.AreEqual(large,TouchMetrics.Large(w,h,dpi,system));
            Assert.AreEqual(large,TouchMetrics.Large(h,w,dpi,system));
        }

        [Test]
        public void BlankSpaceCanEnlargeHitsWithoutStealingAnAdjacentControl()
        {
            var root=new GameObject("Nearest touch");
            var ui=new Canvas2D(root.transform);
            try
            {
                ui.SetTouchLayout(true,false);
                void Begin(float x,bool press)=>ui.Begin(1_600,900,new Vector2(x,780),press);
                void Map()
                {
                    ui.Click(40,100,40,40);
                    ui.ExactClick(84,100,40,40);
                    ui.Click(134,100,40,40);
                }
                Begin(0,false);Map();
                Begin(86,true);
                Assert.IsFalse(ui.Click(40,100,40,40));
                Assert.IsTrue(ui.ExactClick(84,100,40,40));
                Assert.IsFalse(ui.Click(84,100,40,40));
                Begin(0,false);Map();
                Begin(28,true);
                Assert.IsTrue(ui.Click(40,100,40,40));
                Begin(0,false);Map();
                Begin(129,true);
                Assert.IsFalse(ui.Click(40,100,40,40));
                Assert.IsFalse(ui.ExactClick(84,100,40,40));
                Assert.IsTrue(ui.Click(134,100,40,40));
                Begin(0,false);Map();
                ui.Begin(1_300,900,new Vector2(28,780),true);
                Assert.IsFalse(ui.Click(40,100,40,40));
                ui.SetTouchLayout(false,false);
                Begin(0,false);Map();
                Begin(28,true);
                Assert.IsFalse(ui.Click(40,100,40,40));
            }
            finally { Release(ui,root); }
        }

        static void Release(Canvas2D ui,GameObject root)
        {
            Object.DestroyImmediate(ui.InkMaterial);
            Object.DestroyImmediate(ui.Batch);
            Object.DestroyImmediate(root);
        }

        // Exercise actual overlay meshes at native, fractional and tablet scales.
        [TestCase(812,375,false,0)]
        [TestCase(960,432,false,1)]
        [TestCase(1_024,768,true,0)]
        [TestCase(1_280,800,true,1)]
        [TestCase(390,844,false,0)]
        [TestCase(768,1_024,true,1)]
        [TestCase(740,713,false,0)]
        public void MenuTargetsFollowLayoutAndAllPagesStayOnScreen(int width,int height,bool tablet,int language)
        {
            var root=new GameObject("Touch portraits");
            var ui=new Canvas2D(root.transform);
            var options=new Preferences {Language=language,Chapter=1};
            var deck=new Deck(ui,options,android:true);
            string folder=Environment.GetEnvironmentVariable("TIDEBREAK_TOUCH_SAMPLES");
            try
            {
                var tracks=new Course[CourseSpec.Count];
                for(int i=0;i<tracks.Length;i++) tracks[i]=new Course(i);
                var run=new RegattaRun(new Race(tracks[0]),false);
                var clip=new FinishReplay(1,0);
                ui.SetTouchLayout(true,tablet);
                ui.Begin(width,height,Vector2.zero,false);
                float w=ui.W,h=ui.H,pad=ui.Pad,tap=ui.TapSize,scale=ui.Scale;
                bool tall=ui.Tall;
                void Draw(string id,Action draw,Op expected=Op.None,float x=0,float y=0)
                {
                    deck.Begin(Vector2.zero,false);
                    ui.SetTouchLayout(true,tablet);
                    ui.Begin(width,height,new Vector2(x*scale,(h-y)*scale),expected!=Op.None);
                    ui.Postcard(0,0,0,w,h);
                    draw();
                    ui.End();
                    Assert.AreEqual(expected,deck.Command,id);
                    foreach(var v in ui.Batch.vertices)
                        if(v.x<-.001f || v.x>1.001f || v.y<-.001f || v.y>1.001f) Assert.Fail($"{id} outside: {v}");
                    if(string.IsNullOrEmpty(folder) || expected!=Op.None) return;
                    Directory.CreateDirectory(folder);
                    GhostHudChecks.Preview(Path.Combine(folder,$"{width}-{id}.png"),ui.InkMaterial,ui.Batch,width,height);
                }
                void Home()=>deck.Home(tracks[3],0,"01:45.786");
                Draw("home",Home);
                Draw("settings",Home,Op.Settings,w-pad-tap*.5f,70);
                Draw("previous",Home,Op.PreviousCourse,w-pad-(tap+7)*1.5f,h-104);
                Draw("next",Home,Op.NextCourse,w-pad-(tap+7)*.5f,h-104);
                Draw("chart",Home,Op.Atlas,w-pad-2*tap-78,h-104);
                Draw("hangar",Home,Op.Hangar,pad+(tall?w-2*pad-16:Mathf.Min(tablet?501:568,w*.416f))*.75f,h-(tall?233:83));
                Draw("atlas",()=>deck.Atlas(tracks));
                Draw("garage",deck.Garage);
                float line=h-(tall?(tablet?70:84)+66:42)-(tablet?70:84);
                float band=Mathf.Min(w-2*pad,tablet?562:676);
                for(int i=0;i<6;i++)
                {
                    Draw("colour",deck.Garage,Op.Pick,pad+band*(i+.5f)/6,line+30);
                    Assert.AreEqual(i,deck.Value);
                    Assert.Zero(deck.HangarTurn(18,true));
                }
                for(int i=0;i<4;i++)
                {
                    Draw("view",deck.Garage,Op.Inspect,pad+band*(i+.5f)/4,line-58);
                    Assert.AreEqual(i,deck.Value);
                }
                Draw("events",deck.EventList);
                Draw("pause",()=>deck.Paused(false,run,true));
                Draw("manual",()=>deck.Manual(true));
                Draw("story",()=>deck.Briefing(0));
                Draw("listen",()=>deck.Epilogue(null,"",false,0));
                Draw("result",()=>deck.Result(run,new Tour(),false));
                Draw("replay",()=>deck.ShowReplay(clip));
                Draw("seek",()=>deck.ShowReplay(clip),Op.Seek,w*.45f,h-82);
                Draw("controls",()=>deck.TouchPad(62,false));
                Draw("lan",()=>deck.Local(tracks[0],"127.0.0.1",false,"","",false,"",Array.Empty<Listing>(),false,false,false,LanRole.Choose));
                Draw("host",()=>deck.Local(tracks[0],"127.0.0.1",false,"","",false,"",Array.Empty<Listing>(),false,false,false,LanRole.Host));
                Draw("join",()=>deck.Local(tracks[0],"127.0.0.1",false,"","",false,"",Array.Empty<Listing>(),false,false,false,LanRole.Join));
                for(int tab=0;tab<5;tab++)
                {
                    deck.Tab=tab;
                    Draw("options"+tab,()=>deck.Settings());
                }
            }
            finally { Release(ui,root); }
        }
    }
}
