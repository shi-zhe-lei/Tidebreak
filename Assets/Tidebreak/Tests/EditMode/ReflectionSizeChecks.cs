using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class ReflectionSizeChecks
    {
        [Test]
        public void SameAspectExpansionUsesMorePixelsUntilThePresetCap()
        {
            var window=Horizon.ReflectionSize(640,400,2);
            var fullscreen=Horizon.ReflectionSize(2_560,1_600,2);
            Assert.AreEqual(new Vector2Int(640,400),window);
            Assert.AreEqual(new Vector2Int(832,520),fullscreen);
            Assert.AreEqual(fullscreen,Horizon.ReflectionSize(1_440,900,2));
            Assert.AreEqual(new Vector2Int(832,481),Horizon.ReflectionSize(2_560,1_481,2));
        }

        [TestCase(0,0,0)]
        [TestCase(1,480,270)]
        [TestCase(2,832,468)]
        [TestCase(3,1_280,720)]
        public void PresetsRetainTheirReflectionBudgets(int level,int width,int height)
        {
            Assert.AreEqual(new Vector2Int(width,height),Horizon.ReflectionSize(3_840,2_160,level));
        }

        [TestCase(0,0,0,0)]
        [TestCase(640,0,0,0)]
        [TestCase(0,400,0,0)]
        [TestCase(1,1,0,0)]
        [TestCase(32,18,64,64)]
        [TestCase(600,1_800,600,1_280)]
        [TestCase(3_840,160,1_280,64)]
        public void MinimizedAndExtremeViewportsStayBounded(int width,int height,int expectedWidth,int expectedHeight)
        {
            Assert.AreEqual(new Vector2Int(expectedWidth,expectedHeight),Horizon.ReflectionSize(width,height,3));
        }
    }
}
