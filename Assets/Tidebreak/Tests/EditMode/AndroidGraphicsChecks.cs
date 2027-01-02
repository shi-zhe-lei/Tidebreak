using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class AndroidGraphicsChecks
    {
        // Read the actual mobile menu vertices. A top-right settings tap must hit the
        // same round control on either side of a camera cutout and on wider tablets.
        [TestCase(2_400,1_080,113,0,34)]
        [TestCase(2_400,1_080,0,113,34)]
        [TestCase(1_920,1_080,0,0,0)]
        [TestCase(2_048,1_536,32,32,48)]
        public void LandscapeMenuAndFingerUseTheSamePixels(int width,int height,int left,int right,int bottom)
        {
            var owner=new GameObject("Landscape alignment");
            var ui=new Canvas2D(owner.transform);
            try
            {
                var safe=new Rect(left,bottom,width-left-right,height-bottom);
                float scale=Mathf.Min(safe.width/1_260f,safe.height/900f);
                float pad=Canvas2D.Padding(safe.width/scale);
                bool tablet=height>=1_536;
                ui.SetTouchLayout(true,tablet);
                var centre=new Vector2(safe.xMax-(pad+ui.TapSize*.5f)*scale,safe.yMax-70*scale);
                var deck=new Deck(ui,new Preferences(),android:true);
                var track=new Course(0);
                ui.Begin(width,height,centre,true,safe);
                Assert.IsFalse(ui.Tall);
                deck.Home(track,0,"");
                ui.End();
                Assert.AreEqual(Op.Settings,deck.Command);
                var radius=(tablet?32:41)*scale;
                int edges=0;
                var bounds=new Bounds(centre,Vector3.zero);
                foreach(var vertex in ui.Batch.vertices)
                {
                    var pixel=new Vector2(vertex.x*width,(1-vertex.y)*height);
                    if(Mathf.Abs(Vector2.Distance(pixel,centre)-radius)>.1f) continue;
                    bounds.Encapsulate(pixel);
                    edges++;
                }
                Assert.GreaterOrEqual(edges,32);
                Assert.That(bounds.size.x,Is.EqualTo(radius*2).Within(.4f));
                Assert.That(bounds.size.y,Is.EqualTo(radius*2).Within(.4f));

                var samples=System.Environment.GetEnvironmentVariable("TIDEBREAK_LANDSCAPE_SAMPLES");
                if(!string.IsNullOrEmpty(samples))
                    GhostHudChecks.Preview(System.IO.Path.Combine(samples,$"home-{width}-{left}.png"),
                        ui.InkMaterial,ui.Batch,width,height);
                var start=new Vector2(safe.xMin+(pad+120)*scale,safe.yMin+(tablet?268:302)*scale);
                deck.Begin(Vector2.zero,false);
                ui.SetTouchLayout(true,tablet);
                ui.Begin(width,height,start,true,safe);
                deck.Home(track,0,"");
                ui.End();
                Assert.AreEqual(Op.Start,deck.Command);
            }
            finally
            {
                Object.DestroyImmediate(ui.InkMaterial);
                Object.DestroyImmediate(ui.Batch);
                Object.DestroyImmediate(owner);
            }
        }

        [TestCase(0,0,0,false,0,0)]
        [TestCase(3_500,8,45,true,2_400_000,0)]
        [TestCase(6_000,8,45,true,2_400_000,1)]
        [TestCase(8_000,8,45,false,2_400_000,1)]
        [TestCase(8_000,8,45,true,6_000_000,1)]
        [TestCase(8_000,8,45,true,2_400_000,2)]
        public void FirstLaunchUsesMemoryGraphicsAndPixels(int ram,int cores,int shader,bool vulkan,long pixels,int preset)
        {
            Assert.That(AndroidGraphics.FirstPreset(ram,cores,shader,vulkan,pixels),Is.EqualTo(preset));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void MobileBudgetsLeaveHudAndImpactFeedbackOn(int quality)
        {
            for(Effect e=0;e<Effect.Count;e++)
            {
                int level=AndroidGraphics.Baseline(e,quality);
                Assert.That(level,Is.InRange(0,Preferences.MaxLevel(e)),e.ToString());
                Assert.That(Preferences.AndroidLevel(e,level),Is.EqualTo(level),e.ToString());
            }
            foreach(var e in new[]{Effect.NativeHud,Effect.Wear,Effect.Smoke})
                Assert.That(AndroidGraphics.Baseline(e,quality),Is.EqualTo(1));
            if(quality<3) Assert.That(AndroidGraphics.Baseline(Effect.Reflection,quality),Is.Zero);
            Assert.That(AndroidGraphics.Ceiling(quality,0,0),Is.InRange(.45f,1f));
            Assert.That(AndroidGraphics.Ceiling(quality,3200,1800),
                Is.InRange(.45f,AndroidGraphics.Ceiling(quality,1920,1080)));
        }
    }
}
