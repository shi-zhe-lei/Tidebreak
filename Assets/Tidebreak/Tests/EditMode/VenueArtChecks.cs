using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class VenueArtChecks
    {
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void EverySiteHasSeparateShoreSignalsAndLightPaths(int id)
        {
            var track=new Course(id);
            var solid=new Geo();var light=new Geo();
            Assert.AreEqual(CourseChallenge.PerLap,track.Challenges.Length);
            foreach(var z in track.Challenges)
            {
                VenueArt.Build(track,z,solid,light);
                CheckMesh(solid);CheckMesh(light);
                Assert.Less(solid.Points.Count+light.Points.Count,12_000);
                Assert.Less((solid.Idx.Count+light.Idx.Count)/3,7_000);

                // The light shader only applies the sea displacement to its first UV band.
                int wet=0,mist=0;
                for(int i=0;i<light.Points.Count;i++)
                {
                    var uv=light.UV[i];
                    if(uv.x<0 || uv.x>1 || uv.y<0 || uv.y>5) Assert.Fail("Bad light coordinates.");
                    if(uv.y<=1)
                    {
                        if(light.Points[i].y<.01f || light.Points[i].y>.2f) Assert.Fail("Detached from sea level.");
                        wet++;
                    }
                    if(uv.y>=4) mist++;
                }
                Assert.Greater(wet,0);
                Assert.AreEqual(id==2 || id==4,mist>0);
                if(id==3)
                {
                    foreach(var p in solid.Points)
                    {
                        var f=track.Frame(z.Start);
                        for(int n=1;n<=4;n++)
                        {
                            var sample=track.Frame(Mathf.Lerp(z.Start,z.End,n*.25f));
                            if((p-sample.Pos).sqrMagnitude<(p-f.Pos).sqrMagnitude) f=sample;
                        }
                        if(Vector3.Dot(p-f.Pos,f.Right)*z.Side<=0)
                            Assert.Fail("A pilot light crossed to the wrong bank.");
                    }
                }
                if(id==5)
                {
                    for(int n=0;n<3;n++) for(int side=-1;side<=1;side+=2)
                    {
                        var corner=track.Frame(z.NodeS(n)-5,z.NodeX(n)+side*CourseChallenge.PadRadius).Pos;
                        Assert.IsTrue(light.Points.Exists(p=>(p-corner).sqrMagnitude<.04f));
                    }
                }
                solid.Clear();light.Clear();
            }
        }

        static void CheckMesh(Geo mesh)
        {
            Assert.Greater(mesh.Points.Count,0);
            Assert.AreEqual(mesh.Points.Count,mesh.UV.Count);
            Assert.AreEqual(mesh.Points.Count,mesh.Colors.Count);
            Assert.Greater(mesh.Idx.Count,0);
            Assert.AreEqual(0,mesh.Idx.Count%3);
            foreach(var index in mesh.Idx)
                if((uint)index>=mesh.Points.Count) Assert.Fail("Missing vertex.");
            foreach(var point in mesh.Points)
                if(!(point.sqrMagnitude<25_000_000)) Assert.Fail("Invalid signal position.");
        }
    }
}
