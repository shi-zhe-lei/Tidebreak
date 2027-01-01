using System.IO;
using System.IO.Compression;
using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class HangarPhotoChecks
    {
        [TestCase(1.6f,1_280,1_280,800)]
        [TestCase(.625f,1_280,800,1_280)]
        [TestCase(1f,1,64,64)]
        [TestCase(2f,10_000,2_560,1_280)]
        public void ExposurePreservesAspectAndBoundsWork(float aspect,int edge,int width,int height)
        {
            Assert.AreEqual(new Vector2Int(width,height),HangarPhoto.Dimensions(aspect,edge));
        }

        [Test]
        public void EmptyHangarDoesNotCreateAJobOrCaptureTheWorld()
        {
            using var photo=new HangarPhoto();
            var root=new GameObject("Empty hangar");
            try
            {
                photo.Toggle(null,root.transform);
                photo.Poll();
                Assert.IsFalse(photo.Running);
                Assert.Zero(photo.Progress);
                Assert.IsEmpty(photo.LastPath);
                Assert.AreEqual("No visible craft",photo.Status);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void RgbPngRetainsTopDownScanlinesAndColourOrder()
        {
            var pixels=new byte[] {255,0,0,0,255,0,0,0,255,255,255,0};
            var png=HangarPhoto.Encode(pixels,2,2);
            CollectionAssert.AreEqual(new byte[] {137,80,78,71,13,10,26,10},new System.ArraySegment<byte>(png,0,8));
            // The writer emits one IDAT after IHDR. Skip its two-byte zlib header and final Adler value.
            using var data=new MemoryStream(png,43,png.Length-63);
            using var reader=new DeflateStream(data,CompressionMode.Decompress);
            for(int y=0;y<2;y++)
            {
                Assert.AreEqual(0,reader.ReadByte());
                for(int x=0;x<6;x++) Assert.AreEqual(pixels[6*y+x],reader.ReadByte());
            }
            Assert.AreEqual(-1,reader.ReadByte());
        }
    }
}
