using NUnit.Framework;
using UnityEngine;
using static Tidebreak.Canvas2D;

namespace Tidebreak.Tests
{
    public class VenueHudChecks
    {
        /// <summary>Check the real control clusters, bearing rail, hints and telemetry at minimum logical sizes.</summary>
        [TestCase(1_260,900)]
        [TestCase(1_600,900)]
        [TestCase(2_200,900)]
        [TestCase(700,1_000)]
        [TestCase(700,1_244)]
        [TestCase(950,1_000)]
        public void PromptFitsBetweenControls(int w,int h)
        {
            bool tall=h>w;
            foreach(bool touch in new[]{true,false})
            {
                var box=Deck.VenueBounds(w,h,touch);
                float rear=h-(touch?(tall?323:189):33);
                Assert.That(box.width,Is.GreaterThanOrEqualTo(360));
                Assert.IsFalse(box.Overlaps(new Rect(0,rear-24,w,48)));
                Assert.IsFalse(box.Overlaps(new Rect(18,157,240,313)));
                if(touch)
                {
                    int reserved=tall?158:440;
                    Assert.That(box.xMin,Is.GreaterThan(reserved));
                    Assert.That(box.xMax,Is.LessThan(w-reserved));
                }
                else
                {
                    Assert.IsFalse(box.Overlaps(new Rect(0,h-105,w,48)));
                    Assert.IsFalse(box.Overlaps(new Rect(w-348,h-210,335,146)));
                }
            }
        }

        /// <summary>Use the live instrument and the atlas stills. No player, controller or game camera is needed.</summary>
        [Test]
        public void BilingualSignalsFitInsideTheCanvas()
        {
            var owner=new GameObject("Course event overlays");
            var ui=new Canvas2D(owner.transform);
            var renderer=owner.GetComponentInChildren<MeshRenderer>();
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            try
            {
                ui.Begin(1_260,900,Vector2.zero,false);
                ui.Rect(0,0,1_260,900,Ink);
                ui.Text("TIDEBREAK",42,53,51,Lime,true,0,1.5f);
                ui.Text("海域特色",304,53,30,Milk,false,0,3);
                ui.Text("COURSE EVENTS     /     1.4",1_215,53,23,Ice,true,1,2);
                for(int id=1;id<CourseSpec.Count;id++)
                {
                    var track=CourseSpec.List[id];
                    float y=103+(id-1)*147;
                    var color=Deck.VenueInk(id);
                    ui.Postcard(id,40,y,1_180,134);
                    ui.Fade(40,y,1_180,134,C(0x031128,145),C(0x031128,36));
                    ui.Rect(40,y,6,134,color);
                    ui.Text(track.Chinese,75,y+48,35,Milk,false,0,1.8f);
                    ui.Text(track.English.ToUpperInvariant(),76,y+89,22,color,true,0,2.5f);
                    int gap=id==1?117:id==4?79:0;
                    float fill=id==5?.5f:id==3?.8f:.62f;
                    for(int i=0;i<2;i++)
                        Deck.VenueStrip(ui,new Rect(380+i*419,y+41,392,52),i==1,id,1,gap,fill,id-1,false);
                }
                ui.Text("设置   /   驾驶   /   海域特色",40,862,18,Ice,false,0,.95f);
                ui.Text("SETTINGS   /   PILOT   /   COURSE EVENTS",1_220,862,18,Ice,true,1,1.1f);
                ui.End();
                Assert.Greater(mesh.vertexCount,1_000);
                foreach(var v in mesh.vertices)
                {
                    Assert.That(v.x,Is.InRange(0f,1f));
                    Assert.That(v.y,Is.InRange(0f,1f));
                }
                string path=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_VENUES");
                if(!string.IsNullOrEmpty(path)) Preview(path,renderer.sharedMaterial,mesh);
            }
            finally
            {
                Object.DestroyImmediate(renderer.sharedMaterial);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(owner);
            }
        }

        static void Preview(string path,Material material,Mesh mesh)
        {
            var target=RenderTexture.GetTemporary(1_260,900,0,RenderTextureFormat.ARGB32);
            var old=RenderTexture.active;
            var sample=new Texture2D(1_260,900,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;
                GL.Clear(true,true,Color.black);
                Assert.IsTrue(material.SetPass(0));
                Graphics.DrawMeshNow(mesh,Matrix4x4.identity);
                sample.ReadPixels(new Rect(0,0,1_260,900),0,0);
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
