using NUnit.Framework;
using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak.Tests
{
    public class BearingChecks
    {
        [TestCase(0,1,0,-1)]
        [TestCase(0,-5,0,1)]
        [TestCase(-3,-4,-.6f,.8f)]
        [TestCase(3,-4,.6f,.8f)]
        [TestCase(1,0,1,0)]
        public void HeadingIsIndependentOfPitchAndNeverMirrorsTheStern(float x,float z,float dx,float dy)
        {
            var expected=P(dx,dy);
            var delta=new Vector3(x,7,z);
            var turn=Quaternion.Euler(0,137,0);
            var axis=Bearing.Direction(turn*new Vector3(0,-.42f,.9f),turn*delta);
            Assert.Less((axis-expected).magnitude,.0001f);
        }

        [Test]
        public void HullVisibilityUsesTheMainCameraAndReadableSize()
        {
            bool Seen(float x,float y,float depth,bool marked=false)=>
                Bearing.InSight(new Vector3(x,y,depth),.13f,540,370,marked);
            Assert.IsTrue(Seen(.5f,.5f,20));
            Assert.IsTrue(Seen(.055f,.82f,3)); // A hull can be visible even when its name tag would clip.
            Assert.IsFalse(Seen(.5f,.5f,-10));
            Assert.IsFalse(Seen(.5f,.5f,.1f));
            Assert.IsFalse(Seen(1.03f,.5f,20));
            Assert.IsFalse(Seen(.5f,-.05f,20));
            Assert.IsFalse(Seen(.5f,.5f,380));
            Assert.IsFalse(Bearing.InSight(new Vector3(.5f,.5f,550),.13f,540,600,false));
            Assert.IsTrue(Seen(.012f,.5f,20));
            Assert.IsFalse(Seen(.012f,.5f,20,true));
        }

        [Test]
        public void BriefObstructionsDoNotBlinkButClosePassesWarnImmediately()
        {
            var state=new Contact();
            state.Observe(false,0,Vector2.right,52);
            state.Observe(true,.10f,Vector2.right,50);
            state.Observe(false,.16f,Vector2.right,49);
            Assert.IsFalse(state.Marked);
            state.Observe(true,.2f,Vector2.right,45);
            state.Observe(true,.3f,Vector2.right,43);
            Assert.IsTrue(state.Marked);
            state.Observe(false,.31f,Vector2.right,42);
            Assert.IsTrue(state.Marked);
            state.Observe(false,.39f,Vector2.right,40);
            Assert.IsFalse(state.Marked);
            state.Observe(true,.4f,Vector2.right,9);
            Assert.IsTrue(state.Marked);
            state.Observe(true,.5f,P(.7f,.715f),10);
            Assert.AreEqual(Border.Right,state.Edge);
            state.Observe(true,.6f,P(.4f,.91f),11);
            Assert.AreEqual(Border.Rear,state.Edge);
        }

        [TestCase(0.34f,"0.3 M")]
        [TestCase(9.94f,"9.9 M")]
        [TestCase(9.99f,"10 M")]
        [TestCase(47.6f,"48 M")]
        [TestCase(999.6f,"1.00 KM")]
        [TestCase(2_017f,"2.02 KM")]
        public void RangeUsesConsistentPrecisionAcrossUnitBoundaries(float metres,string expected)
        {
            var state=new Contact { Distance=metres };
            Assert.AreEqual(expected,state.DistanceText());
            Assert.AreSame(state.DistanceText(),state.DistanceText());
        }

        [Test]
        public void SmartKeepsTheClosestPerEdgeAndCountsOnlyOtherHiddenPilots()
        {
            var layout=new BearingLayout();
            layout.Boats[0].Observe(true,1,Vector2.up,37);
            layout.Boats[1].Observe(true,1,Vector2.up,35);
            layout.Boats[3].Observe(true,1,Vector2.right,28);
            layout.Boats[5].Observe(true,1,Vector2.up,2_450);
            int field=1|2|8|32;
            void Place(BearingMode mode)=>layout.Place(field,mode,1_600,900,false,false);
            Place(BearingMode.Smart);
            Assert.AreEqual(2|8,layout.Mask);
            Assert.AreEqual(2,layout.Extra[1]);
            Assert.AreEqual(0,layout.Extra[3]);
            layout.Boats[0].Distance=34.8f;
            Place(BearingMode.Smart);
            Assert.AreEqual(2|8,layout.Mask);
            layout.Boats[0].Distance=8;
            Place(BearingMode.Smart);
            Assert.AreEqual(1|8,layout.Mask);
            Place(BearingMode.All);
            Assert.AreEqual(field,layout.Mask);
            Assert.AreEqual(0,layout.Extra[0]);
            Place(BearingMode.Off);
            Assert.AreEqual(0,layout.Mask);
            layout.Reset();
            Assert.IsFalse(layout.Boats[0].Marked);
        }

        /// <summary>Inspect the same batched vertices used by the HUD, without entering Play Mode.</summary>
        [Test]
        public void AllMarkerStylesBuildInsideTheOverlay()
        {
            var owner=new GameObject("Bearing layout test");
            var ui=new Canvas2D(owner.transform);
            var renderer=owner.GetComponentInChildren<MeshRenderer>();
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            try
            {
                ui.Begin(1_260,900,Vector2.zero,false);
                var sample=new Contact();
                string[] names={"KAITO","P5","队友","ALLY","SORA"};
                for(int i=0;i<5;i++)
                {
                    float a=i*PI*.4f;
                    sample.Observe(true,1,P(Sin(a),-Cos(a)),new[]{38f,8.4f,1_310f,73f,129f}[i]);
                    Deck.BearingTag(ui,P(134+248*i,450),i==4?98:120,ref sample,names[i],i==2||i==3,i==0?4:0);
                }
                ui.End();
                Assert.Greater(mesh.vertexCount,400);
                foreach(var v in mesh.vertices)
                {
                    Assert.That(v.x,Is.InRange(0f,1f));
                    Assert.That(v.y,Is.InRange(.47f,.53f));
                }
                // Optional inspection in a batch editor. Only draw the instrument mesh, without a gameplay camera.
                string path=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_HUD");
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
            var target=RenderTexture.GetTemporary(2_520,1_800,0,RenderTextureFormat.ARGB32);
            var old=RenderTexture.active;
            var sample=new Texture2D(2_520,180,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;
                GL.Clear(true,true,new Color(.016f,.09f,.16f));
                Assert.IsTrue(material.SetPass(0));
                Graphics.DrawMeshNow(mesh,Matrix4x4.identity);
                sample.ReadPixels(new Rect(0,810,2_520,180),0,0);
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

        /// <summary>Worst case is five rivals on one side, touch input and the extended performance panel.</summary>
        [TestCase(1_260,900)]
        [TestCase(1_600,900)]
        [TestCase(2_200,900)]
        [TestCase(700,1_000)]
        [TestCase(700,1_244)]
        [TestCase(950,1_000)]
        public void EveryArrangementFitsTheAvailableRails(int w,int h)
        {
            var layout=new BearingLayout();
            var occupied=new Rect[5];
            var axes=new[]{Vector2.up,Vector2.down,Vector2.left,Vector2.right};
            for(int combo=0;combo<1_024;combo++)
            {
                for(int id=0;id<5;id++)
                {
                    var a=axes[(combo>>(2*id))&3];
                    layout.Boats[id].Observe(true,0,a,11+id);
                }
                for(int flags=0;flags<4;flags++)
                {
                    bool touch=(flags&1)==1,stats=(flags&2)==2,tall=h>w;
                    layout.Place(31,BearingMode.All,w,h,touch,stats);
                    if(layout.Mask!=31) Assert.Fail("Lost a contact.");
                    float by=h-(touch?(tall?388:265):106);
                    for(int i=0;i<5;i++)
                    {
                        var p=layout.Positions[i];
                        var rect=new Rect(p.x-layout.Width/2,p.y-21,layout.Width,44);
                        if(rect.xMin<0 || rect.yMin<97 || rect.xMax>w || rect.yMax>h ||
                           stats && rect.Overlaps(new Rect(18,157,240,313)) ||
                           !tall && rect.Overlaps(new Rect(20,by-105,210,182)) ||
                           rect.Overlaps(new Rect(w-348,by-104,335,146)) ||
                           touch && rect.Overlaps(new Rect(0,h-(tall?290:152),w,tall?290:152)))
                            Assert.Fail($"Overlap {rect} combo={combo} flags={flags}");
                        for(int j=0;j<i;j++) if(rect.Overlaps(occupied[j])) Assert.Fail($"Stacked {rect} {occupied[j]}");
                        occupied[i]=rect;
                    }
                }
            }
        }
    }
}
