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

        [TestCase(0,3_254)] [TestCase(1,4_351)] [TestCase(2,5_291)]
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
