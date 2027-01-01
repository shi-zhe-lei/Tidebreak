using NUnit.Framework;
using UnityEngine;
using static Tidebreak.Geo;

namespace Tidebreak.Tests
{
    public class SightlineChecks
    {
        static void Wall(Geo batch,float z,float x=0,float bottom=0,float width=8,float height=6)
        {
            batch.Quad(V(x,bottom,z),V(x+width,bottom,z),V(x+width,bottom+height,z),V(x,bottom+height,z),default);
        }

        [Test]
        public void BothSidesOfAWallBlockOnlyInsideTheSegment()
        {
            var view=new Sightline();
            var batch=new Geo();
            Wall(batch,5);
            view.Add(batch);
            var eye=V(4,3,0);var target=V(4,3,10);
            Assert.IsTrue(view.Blocked(eye,target)); // Shared diagonal of two triangles.
            Assert.IsTrue(view.Blocked(target,eye));
            Assert.IsTrue(view.Blocked(V(2,1,0),V(2,1,10)));
            Assert.IsFalse(view.Blocked(eye,V(4,3,4)));
            Assert.IsFalse(view.Blocked(V(4,3,6),target));
            Assert.IsFalse(view.Blocked(eye,V(4,3,5)));
            Assert.IsFalse(view.Blocked(V(4,3,5),target));
            Assert.IsFalse(view.Blocked(eye,eye));
            Assert.IsFalse(view.Blocked(V(1,1,5),V(7,4,5)));
        }

        [Test]
        public void BridgeOpeningStaysClearWithinTheSameBatchBounds()
        {
            var view=new Sightline();
            var batch=new Geo();
            Wall(batch,10,-11);Wall(batch,10,3);Wall(batch,10,-3,6,6,2);
            view.Add(batch);
            Assert.IsFalse(view.Blocked(V(0,4,0),V(0,2,20)));
            Assert.IsTrue(view.Blocked(V(0,4,0),V(8,2,20)));
            Assert.IsTrue(view.Blocked(V(0,7,0),V(0,7,20)));
            Assert.IsFalse(view.Blocked(V(0,9,0),V(0,9,20)));
        }

        [Test]
        public void SmallSlenderSubmergedHighAndFadingGeometryIsIgnored()
        {
            var view=new Sightline();
            var batch=new Geo();
            Wall(batch,1,0,0,1,1);
            Wall(batch,2,0,0,.15f,80);
            Wall(batch,3,0,-10,8,9);
            Wall(batch,4,0,20);
            batch.Passage=true;Wall(batch,5);
            batch.Passage=false;Wall(batch,6,10,-4,10,60);
            view.Add(batch);
            Assert.IsFalse(view.Blocked(V(.08f,.5f,0),V(.08f,.5f,9)));
            Assert.IsFalse(view.Blocked(V(4,-4,0),V(4,-4,9)));
            Assert.IsFalse(view.Blocked(V(4,23,0),V(4,23,9)));
            Assert.IsTrue(view.Blocked(V(15,1,0),V(15,1,9)));
        }

        [Test]
        public void SectorAndChunkBoundariesSurviveMeshBufferReuse()
        {
            var view=new Sightline();
            var batch=new Geo();
            batch.Matrix=Matrix4x4.Translate(V(-2_600,0,-1_500));
            for(int i=0;i<33;i++) Wall(batch,0,10*i);
            view.Add(batch);
            batch.Clear();
            view.Add(batch);
            Wall(batch,29,5);view.Add(batch);
            batch.Clear();
            foreach(int i in new[]{0,15,16,31,32})
            {
                float x=-2_596+10*i;
                Assert.IsTrue(view.Blocked(V(x,3,-1_600),V(x,3,-1_400)));
                Assert.IsFalse(view.Blocked(V(x+5,3,-1_600),V(x+5,3,-1_400)));
            }
            Assert.IsTrue(view.Blocked(V(9,3,0),V(9,3,40)));
        }
    }
}
