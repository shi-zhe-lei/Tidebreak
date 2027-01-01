using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class CourseChecks
    {
        [Test]
        public void HangarDragDoesNotTurnTheSurroundingSea()
        {
            var current=new Vector2(114,-293);
            for(int i=0;i<2_000;i++)
            {
                var heading=Quaternion.Euler(2,i*11,0)*Vector3.forward;
                Assert.AreEqual(current,Flotilla.SurfaceTravel(current,heading,1/60f,true));
            }
            var moving=Flotilla.SurfaceTravel(current,Vector3.back,.125f,false);
            Assert.AreEqual(current+Vector2.down,moving);
            var wrapped=Flotilla.SurfaceTravel(new Vector2(499.75f,0),Vector3.right,.125f,false);
            Assert.AreEqual(-499.25f,wrapped.x,.001f);
        }

#if UNITY_EDITOR_WIN
        [TestCase(0u,0u,WindowsDisplay.Mode.Unsupported)]
        [TestCase(17u,0u,WindowsDisplay.Mode.Off)]
        [TestCase(49u,0u,WindowsDisplay.Mode.Limited)]
        [TestCase(25u,0u,WindowsDisplay.Mode.Limited)]
        [TestCase(67u,1u,WindowsDisplay.Mode.Unsupported)]
        [TestCase(51u,2u,WindowsDisplay.Mode.Hdr)]
        public void DistinguishHdrFromWideColor(uint flags,uint mode,object expected)
        {
            Assert.AreEqual(expected,WindowsDisplay.Decode(flags,mode));
        }
#endif

        /// <summary>Keep the scoring rhythm clear of jumps and give a full-width approach after each recharge.</summary>
        [TestCase(1,28,40)]
        [TestCase(2,34,48)]
        public void ClassicSignalsFollowGatesAndStayClearOfTheNextMark(int id,int marks,int links)
        {
            var course=new Course(id);
            Assert.AreEqual(marks,course.Lines.Length);
            int scoring=0;
            foreach(var line in course.Lines)
                if(line.Kind==Feature.Gate || line.Kind==Feature.Air) scoring++;
            Assert.AreEqual(links,scoring*Race.Laps);
            foreach(var zone in course.Challenges)
            {
                int gate=System.Array.FindLastIndex(course.Lines,l=>l.S<zone.Start);
                Assert.That(gate,Is.InRange(0,marks-2));
                Assert.AreEqual(Feature.Gate,course.Lines[gate].Kind);
                Assert.AreEqual(32,zone.Start-course.Lines[gate].S);
                Assert.GreaterOrEqual(course.Lines[gate+1].S-zone.End,30);
            }
        }

        [Test]
        public void ShorelineIgnoresDryMeshesAndCombinesOverlappingWaterlines()
        {
            var field=new Shoreline(new Course(0),true);
            Assert.IsTrue(field.Intersects(new Bounds(Vector3.zero,Vector3.one)));
            Assert.IsFalse(field.Intersects(new Bounds(Vector3.up,Vector3.one)));
            Assert.IsFalse(field.Intersects(new Bounds(Vector3.down,Vector3.one)));
            Assert.IsFalse(field.Intersects(new Bounds(Vector3.left*900,Vector3.one)));
            var g=new Geo();
            var a=new Vector3(-8,-1,0);
            var b=new Vector3(8,-1,0);
            g.Tri(a,b,Vector3.up,Color.white);
            g.Tri(a,b,Vector3.down,Color.white);
            field.Trace(g);
            Assert.AreEqual(1,field.Segments);
            var first=field.Raster();
            var uv=field.Transform;
            int centre=Mathf.FloorToInt(uv.w*field.Height)*field.Width+Mathf.FloorToInt(uv.z*field.Width);
            Assert.AreEqual(255,first[centre]);
            Assert.That(first[centre+8*field.Width],Is.InRange(1,254));
            Assert.AreEqual(0,first[centre+21*field.Width]);
            field.Trace(g);
            Assert.IsTrue(System.Linq.Enumerable.SequenceEqual(first,field.Raster()));
        }

        /// <summary>Probe the actual scenery at water level and through the space above a jumping pilot.</summary>
        [TestCase(0,"Hillside quarter","Fishing harbour")]
        [TestCase(1,"Sun collector","Lava delta")]
        [TestCase(2,"Blue ice vault 17","Polar observatories")]
        [TestCase(3,"Harbour radar","Dock basin 2")]
        [TestCase(4,"Bamboo water wheel","Cascade 0")]
        [TestCase(5,"Signal towers","Night gardens")]
        public void NewCrossingsKeepTheWholeRaceChannelOpen(int id,string crossing,string landmark)
        {
            var track=new Course(id);
            var root=new GameObject("Clearance");
            try
            {
                var coast=new Coast(root.transform,track,null,false);
                coast.Tick(4);
                var scenery=root.transform.GetChild(0);
                Assert.IsNotNull(scenery.Find(crossing));
                Assert.IsNotNull(scenery.Find(landmark));
                var shore=coast.Banks;
                Assert.Greater(shore.Segments,100);
                Assert.LessOrEqual(shore.Width*shore.Height,1_536*1_536);
                byte[] map=shore.Raster();
                var uv=shore.Transform;
                Assert.IsTrue(System.Array.Exists(map,value=>value==255));
                for(int s=0;s<track.Length;s+=3)
                {
                    var p=track.Path[s];
                    int x=Mathf.FloorToInt((p.x*uv.x+uv.z)*shore.Width);
                    int y=Mathf.FloorToInt((p.z*uv.y+uv.w)*shore.Height);
                    if(map[y*shore.Width+x]!=0) Assert.Fail($"Shore mask across centre at {s} m");
                }
                int faces=0;
                var parts=scenery.GetComponentsInChildren<MeshFilter>();
                foreach(var part in parts) faces+=(int)part.sharedMesh.GetIndexCount(0)/3;
                Debug.Log($"TIDEBREAK_COAST {track.Spec.Code} meshes={parts.Length} triangles={faces}");
                for(int i=0;i<track.Length;i+=2)
                {
                    var f=track.Frame(i);
                    var edge=f.Right*(track.Width-1);
                    for(int h=1;h<=10;h+=3)
                    {
                        var centre=f.Pos+Vector3.up*h;
                        if(coast.Blocked(centre-edge,centre+edge))
                            Assert.Fail($"Obstruction at {i} m, height {h} m");
                    }
                }
            }
            finally
            {
                // Only the steam has its own shared material in this fixture.
                foreach(var draw in root.GetComponentsInChildren<MeshRenderer>(true))
                    if(draw.sharedMaterial) Object.DestroyImmediate(draw.sharedMaterial);
                foreach(var part in root.GetComponentsInChildren<MeshFilter>(true))
                    Object.DestroyImmediate(part.sharedMesh);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase(0,3_254)] [TestCase(1,5_348)] [TestCase(2,6_136)]
        [TestCase(3,6_404)] [TestCase(4,8_982)] [TestCase(5,11_368)]
        public void ContinuousDistanceAndClearInteractionOrder(int index,int metres)
        {
            var c=new Course(index);
            Assert.AreEqual(metres,c.Length);
            Assert.Less(Vector3.Distance(c.Frame(-.5f).Pos,c.Frame(c.Length-.5f).Pos),.001f);
            Assert.Greater(Vector3.Dot(c.Frame(0).Forward,c.Frame(c.Length-.1f).Forward),.999f);
            float prior=0;
            foreach(var line in c.Lines)
            {
                Assert.Greater(line.S-prior,110);
                Assert.LessOrEqual(Mathf.Abs(line.X)+line.Radius,c.Width+.3f);
                prior=line.S;
            }
            for(int i=0;i<c.Length;i++)
            {
                Assert.AreEqual(1,Vector3.Distance(c.Path[i],c.Path[(i+1)%c.Length]),.004f);
                Assert.Less(Mathf.Abs(c.Frame(i).Bend)*(c.Width+2),.55f);
            }
        }
    }
}
