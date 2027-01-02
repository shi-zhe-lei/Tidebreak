using NUnit.Framework;

namespace Tidebreak.Tests
{
    public class AndroidGraphicsChecks
    {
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
