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
        public void SpectatorCodeMatchesIndependentVersionThreeLowMaskZeroVector()
        {
            int[] rows={
                0x1fc93b7f,0x1047b241,0x175d445d,0x174e135d,0x1744b35d,
                0x1048a341,0x1fd5557f,0x1daf00,0x1df6fcc4,0x1426dc69,
                0x125889f7,0x13b28cea,0x1d61dc6b,0x1d2bdc6d,0x17db1903,
                0xe21fd9a,0x1dc6cf43,0x902dce5,0x13e4048b,0xb1aabea,
                0x1045ddf0,0x17dd17,0x1fd3c75b,0x1055db1b,0x17524df8,
                0x174e109b,0x17588b9d,0x105a1d8a,0x1fdd2d0b
            };
            var modules=LocalQr.Watch("http://192.168.255.254:37700/?watch=086543");
            Assert.AreEqual(37,modules.GetLength(0));
            for(int y=0;y<37;y++)
            for(int x=0;x<37;x++)
            {
                bool inside=x>=4 && x<33 && y>=4 && y<33;
                Assert.AreEqual(inside && (rows[y-4]&(1<<(32-x)))!=0,modules[x,y],$"Module {x},{y}");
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
