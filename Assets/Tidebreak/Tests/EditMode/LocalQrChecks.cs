using System;
using NUnit.Framework;

namespace Tidebreak.Tests
{
    public class LocalQrChecks
    {
        [Test]
        public void LoopbackUrlMatchesIndependentVersionTwoLowMaskZeroVector()
        {
            // Packed left to right, one row per integer, without the quiet zone.
            int[] rows={
                0x1fc437f,0x1048641,0x175235d,0x174915d,0x1749b5d,
                0x1047b41,0x1fd557f,0x0012a00,0x1df1cc4,0x1abb461,
                0x09e75c7,0x039dd62,0x0476f6b,0x079ece9,0x15ec5b7,
                0x0e9eaea,0x12e9df8,0x001711f,0x1fdfb53,0x1051f1b,
                0x17525f3,0x174e394,0x175ca99,0x105e39a,0x1fd5163
            };
            var modules=LocalQr.Encode("http://127.0.0.1:7890/");
            Assert.AreEqual(33,modules.GetLength(0));
            Assert.AreEqual(33,modules.GetLength(1));
            for(int y=0;y<33;y++)
            for(int x=0;x<33;x++)
            {
                bool inside=x>=4 && x<29 && y>=4 && y<29;
                bool black=inside && (rows[y-4]&(1<<(28-x)))!=0;
                Assert.AreEqual(black,modules[x,y],$"Module {x},{y}");
            }
        }

        [Test]
        public void LongestLocalUrlFitsAndInvalidTextsAreRejected()
        {
            Assert.DoesNotThrow(()=>LocalQr.Encode("http://192.168.255.254:65535/"));
            Assert.DoesNotThrow(()=>LocalQr.Encode(new string('a',32)));
            Assert.Throws<ArgumentException>(()=>LocalQr.Encode(new string('a',33)));
            Assert.Throws<ArgumentException>(()=>LocalQr.Encode(null));
            Assert.Throws<ArgumentException>(()=>LocalQr.Encode("http://\u00e9/"));
        }
    }
}
