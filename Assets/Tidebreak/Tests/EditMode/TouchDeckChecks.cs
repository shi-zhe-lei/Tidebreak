using System.IO;
using NUnit.Framework;
using UnityEngine;
using static Tidebreak.Canvas2D;

namespace Tidebreak.Tests
{
    public class TouchDeckChecks
    {
        /// <summary>Render the speed slider, steering guide and course hint at the two layout limits.</summary>
        [TestCase(1_260,900,0)]
        [TestCase(700,1_244,0)]
        [TestCase(1_600,900,1)]
        [TestCase(700,1_000,1)]
        public void ThrottleStatesAndGesturesStayOnScreen(int w,int h,int language)
        {
            var root=new GameObject("Touch preview");
            var ui=new Canvas2D(root.transform);
            var deck=new Deck(ui,new Preferences { Language=language });
            var renderer=root.GetComponentInChildren<MeshRenderer>();
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            var pad=new TouchLayout(w,h);
            try
            {
                ui.Begin(w,h,Vector2.zero,false);
                var input=default(Controls);
                void Press(float up)
                {
                    deck.Drive.Reset();
                    deck.Drive.Begin(w,h);
                    deck.Drive.Finger(3,pad.Pedal,true);
                    deck.Drive.Finger(3,pad.Pedal-Vector2.up*up,false);
                    input=default;
                    deck.Drive.Apply(ref input);
                }

                if(!ui.Tall)
                {
                    ui.Rect(0,0,w,h,Ink);
                    ui.Text("TIDEBREAK    /    1.10.0",60,60,34,Lime,true,0,1);
                    ui.Text(deck.T("触屏操作","TOUCH CONTROLS"),w-60,60,26,Milk,false,1,2);
                    string[] captions=language==0?new[]{"松手巡航","按住前进","上推冲刺","下拉减速"}:
                        new[]{"RELEASE TO CRUISE","HOLD TO DRIVE","PUSH TO BOOST","PULL TO BRAKE"};
                    for(int i=0;i<4;i++)
                    {
                        float x=60+(w-100)*i/4f,span=(w-100)/4f-20;
                        ui.Postcard(0,x,95,span,350);
                        ui.Rect(x,95,span,350,A(Ink,68));
                        if(i>0) Press(i==1?0:i==2?pad.Travel:-pad.Travel);
                        deck.Pedal(P(x+span*.5f,270),pad.PedalRadius,pad.Travel,48,input.Boost);
                        ui.Text(captions[i],x+span*.5f,476,24,i==2?Lime:Milk,false,.5f,1,span-12);
                    }
                    ui.Postcard(3,0,509,w,h-509);
                }
                else ui.Postcard(0,0,0,w,h);
                ui.Fade(0,h-300,w,300,A(Ink,0),A(Ink,160),true);
                Press(0);
                deck.Drive.Finger(4,P(265,h-128),true);
                deck.Drive.Finger(4,P(201,h-128),false);
                deck.Drive.Apply(ref input);
                Deck.VenueStrip(ui,Deck.VenueBounds(w,h,true),language!=0,1,1,0,.64f,1,false);
                deck.TouchPad(60,false);
                ui.End();
                Assert.IsTrue(renderer.enabled);
                Assert.AreEqual(1,mesh.subMeshCount);
                foreach(var v in mesh.vertices)
                    if(v.x<0 || v.x>1 || v.y<0 || v.y>1) Assert.Fail($"Control outside screen {v}");
                string path=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_TOUCH");
                if(string.IsNullOrEmpty(path)) return;
                if(language==1 || ui.Tall)
                    path=Path.ChangeExtension(path,(ui.Tall?"portrait":"wide")+(language==1?".en":"")+".png");
                GhostHudChecks.Preview(path,renderer.sharedMaterial,mesh,w,h);
            }
            finally
            {
                Object.DestroyImmediate(renderer.sharedMaterial);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(root);
            }
        }
    }
}
