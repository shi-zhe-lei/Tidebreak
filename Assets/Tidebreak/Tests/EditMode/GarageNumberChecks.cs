using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using static Tidebreak.Canvas2D;

namespace Tidebreak.Tests
{
    public class GarageNumberChecks
    {
        GameObject owner;
        Canvas2D ui;
        Mesh mesh;
        Material material;

        [SetUp]
        public void CreateCanvas()
        {
            owner=new GameObject("Hangar numerals");
            ui=new Canvas2D(owner.transform);
            var renderer=owner.GetComponentInChildren<MeshRenderer>();
            material=renderer.sharedMaterial;
            mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
        }

        [TearDown]
        public void ReleaseCanvas()
        {
            Object.DestroyImmediate(material);
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(owner);
        }

        [TestCase(700,1_244)]
        [TestCase(960,540)]
        [TestCase(2_560,1_600)]
        [TestCase(3_840,2_160)]
        public void OnlyTheTwoHullDigitsUseTheLargeMasks(int width,int height)
        {
            var prefs=new Preferences();
            var deck=new Deck(ui,prefs);
            for(int skin=0;skin<Livery.All.Length;skin++)
            {
                prefs.Skin=skin;
                prefs.Language=skin%2;
                ui.Begin(width,height,Vector2.zero,false);
                deck.Garage();
                ui.End();
                var vertices=mesh.vertices;
                var uv=mesh.uv;
                int count=0;
                for(int i=0;i<uv.Length;i++)
                {
                    if(uv[i].x>=0) continue;
                    Assert.That(uv[i].x,Is.GreaterThan(-1f));
                    Assert.That(uv[i].y,Is.InRange(0f,1f));
                    Assert.That(vertices[i].x*ui.W,Is.InRange(ui.Pad-12,ui.Pad+240));
                    Assert.That(vertices[i].y*ui.H,Is.InRange(140f,325f));
                    count++;
                }
                Assert.AreEqual(8,count,Livery.All[skin].English);
                Assert.AreEqual(1,mesh.subMeshCount);
            }
        }

        /// <summary>Compare both masks at the same pixel phase, without a player, camera or game scene.</summary>
        [TestCase(2_560,1_600,0x08243d)]
        [TestCase(3_840,2_160,0x38d8e6)]
        public void NewMaskPreservesInkAndNarrowsTheSoftEdge(int width,int height,int background)
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                Assert.Ignore("Requires an editor graphics device for atlas readback.");
            ui.Begin(width,height,Vector2.zero,false);
            int half=Mathf.RoundToInt(300*ui.Scale),rows=Mathf.RoundToInt(264*ui.Scale);
            float left=(width/2-half)/ui.Scale,top=(height/2-rows/2)/ui.Scale;
            ui.Rect(0,0,ui.W,ui.H,C(background));
            for(int side=0;side<2;side++)
            {
                float x=left+side*half/ui.Scale;
                ui.Text(side==0?"1.6.2":"1.6.3",x+150,top+32,23,side==0?Milk:Lime,true,.5f,1);
                ui.Text("36",x+150,top+154,230,Milk,true,.5f,-7,hullDigits:side==1);
            }
            ui.End();
            var target=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
            var old=RenderTexture.active;
            var sample=new Texture2D(2*half,rows,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;
                GL.Clear(true,true,Color.black);
                Assert.IsTrue(material.SetPass(0));
                Graphics.DrawMeshNow(mesh,Matrix4x4.identity);
                sample.ReadPixels(new Rect(width/2-half,height/2-rows/2,2*half,rows),0,0);
                sample.Apply();
                string path=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_DIGITS");
                if(width==2_560 && !string.IsNullOrEmpty(path))
                    System.IO.File.WriteAllBytes(path,sample.EncodeToPNG());

                // Skip the version labels. Count intermediate red values between the backdrop and white.
                var pixels=sample.GetPixels32();
                int[] ink=new int[2],edge=new int[2];
                for(int y=0;y<rows-54*ui.Scale;y++)
                    for(int x=0;x<2*half;x++)
                    {
                        byte red=pixels[y*2*half+x].r;
                        if(red>150) ink[x/half]++;
                        if(red>88 && red<221) edge[x/half]++;
                    }
                TestContext.WriteLine($"Ink {ink[0]} -> {ink[1]}, edge {edge[0]} -> {edge[1]}");
                Assert.Greater(ink[0],half*rows*.1f);
                Assert.That(ink[1],Is.EqualTo(ink[0]).Within(ink[0]*.04f));
                Assert.Greater(edge[1],0,"Preserve antialiasing");
                Assert.Less(edge[1],edge[0]*.65f);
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
