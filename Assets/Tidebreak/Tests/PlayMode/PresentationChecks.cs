using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
using TextureUVOrigin=UnityEngine.Rendering.RenderGraphModule.TextureUVOrigin;

namespace Tidebreak.Tests
{
    /// <summary>Use real URP cameras with a deterministic midpoint marker. This tests routing and scheduling,
    /// not MetalFX image quality or macOS device support.</summary>
    public class PresentationChecks
    {
        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator StaticSurfaceHasNoSubpixelVelocity()=>Velocity(false);

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator HullReportsItsOwnMovement()=>Velocity(true);

        // Use consecutive player ticks so the engine updates the previous object matrix.
        static System.Collections.IEnumerator Velocity(bool hull)
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) Assert.Ignore("Requires GPU.");
            var lens=new GameObject("Velocity test").AddComponent<Camera>();
            lens.enabled=false;
            lens.cullingMask=1<<30;
            lens.clearFlags=CameraClearFlags.SolidColor;
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position=Vector3.forward*3;
            wall.layer=30;
            var renderer=wall.GetComponent<Renderer>();
            var lacquer=hull?Geo.Material("Lacquer"):null;
            if(hull) renderer.sharedMaterial=lacquer;
            renderer.motionVectorGenerationMode=hull?MotionVectorGenerationMode.Object:MotionVectorGenerationMode.Camera;
            var output=new RenderTexture(192,108,24);
            output.Create();
            var sample=new Texture2D(1,1,TextureFormat.RGBAFloat,false,true);
            IntPtr velocity=IntPtr.Zero;
            MetalFrame mark=default;
            bool Capture(CommandBuffer cmd,ref MetalFrame frame) {mark=frame;velocity=frame.motion;return true;}
            try
            {
                using var view=new MetalPresentation(lens,192,108,false,false,Capture,true);
                view.Display.targetTexture=output;
                view.Display.enabled=false;
                for(int i=0;i<6;i++)
                {
                    if(i==5 && hull) wall.transform.position+=Vector3.right*.1f;
                    view.Display.enabled=true;
                    view.Begin(1,i*.016f,false);
                    yield return null;
                    var texture=Array.Find(Resources.FindObjectsOfTypeAll<RenderTexture>(),
                        rt=>rt.name=="Tide / MetalFX motion" && rt.GetNativeTexturePtr()==velocity);
                    Assert.IsNotNull(texture);
                    var last=RenderTexture.active;
                    RenderTexture.active=texture;
                    sample.ReadPixels(new Rect(63,35,1,1),0,0);
                    RenderTexture.active=last;
                    var v=sample.GetPixel(0,0);
                    if(hull && i==5)
                    {
                        float dx=-.1f*output.height/(5*Mathf.Tan(lens.fieldOfView*Mathf.Deg2Rad*.5f));
                        Assert.AreEqual(dx,v.r,.09f);
                        Assert.AreEqual(0,v.g,.04f);
                    }
                    else Assert.Less(Mathf.Abs(v.r)+Mathf.Abs(v.g),.04f,
                        $"Shift {i} ({mark.jitterX},{mark.jitterY}) was {v.r}, {v.g}");
                }
                view.Display.targetTexture=null;
            }
            finally
            {
                Object.Destroy(lens.gameObject);
                Object.Destroy(wall);
                if(lacquer) Object.Destroy(lacquer);
                Object.Destroy(sample);
                output.Release();
                Object.Destroy(output);
            }
        }

        [TestCase(TextureUVOrigin.BottomLeft,TextureUVOrigin.BottomLeft,false)]
        [TestCase(TextureUVOrigin.TopLeft,TextureUVOrigin.TopLeft,false)]
        [TestCase(TextureUVOrigin.BottomLeft,TextureUVOrigin.TopLeft,true)]
        [TestCase(TextureUVOrigin.TopLeft,TextureUVOrigin.BottomLeft,true)]
        public void SdrPresentationFlipsOnlyAcrossDifferentTextureOrigins(TextureUVOrigin source,
            TextureUVOrigin target,bool flip)
        {
            var scale=new Vector4(.75f,.625f,1,1);
            var uv=MetalPasses.PresentUv(scale,source,target);
            Assert.AreEqual(.75f,uv.x);
            Assert.Zero(uv.z);
            Assert.AreEqual(flip?.625f:0f,uv.w);
            Assert.AreEqual(flip?0f:.625f,uv.y+uv.w);
        }

        [Test]
        public void SdrPresentationStopsForcingIntermediateAttachmentsUntilHdrReturns()
        {
            var pass=new MetalPasses();
            Assert.IsTrue(pass.requiresIntermediateTexture);
            pass.DirectSdr=true;
            Assert.IsFalse(pass.requiresIntermediateTexture);
            pass.DirectSdr=false;
            Assert.IsTrue(pass.requiresIntermediateTexture);
        }

        // The synthetic encoder writes an asymmetric image directly to the presentation source.
        // Sample all four edges to catch upside-down, cropped or partially filled larger targets.
        [TestCase(192,108)]
        [TestCase(288,162)]
        public void TemporalOutputFillsDisplayAndPreservesCornersAcrossHdrSwitches(int width,int height)
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) Assert.Ignore("Requires GPU.");
            var lens=new GameObject("Temporal display").AddComponent<Camera>();
            lens.enabled=false;
            lens.cullingMask=0;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.black;
            var output=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
            output.Create();
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            var pattern=new Texture2D(2,2,TextureFormat.RGBA32,false,true)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var colors=new[]{Color.red,Color.green,Color.blue,new Color(1,1,0,1)};
            pattern.SetPixels(colors);
            pattern.Apply();
            RenderTexture result=null;
            int submitted=0,flags=0;
            bool Capture(CommandBuffer cmd,ref MetalFrame frame)
            {
                submitted++;
                flags=frame.flags;
                if(!result)
                {
                    var ptr=frame.scaled;
                    result=Array.Find(Resources.FindObjectsOfTypeAll<RenderTexture>(),
                        rt=>rt.name=="Tide / MetalFX color" && rt.GetNativeTexturePtr()==ptr);
                }
                if(!result) return false;
                cmd.Blit(pattern,result);
                return true;
            }

            try
            {
                using var view=new MetalPresentation(lens,192,108,false,false,Capture,temporal:true);
                Assert.IsTrue(view.Ready);
                view.Display.enabled=false;
                view.Display.targetTexture=output;
                Assert.AreEqual(128,lens.targetTexture.width);
                Assert.AreEqual(72,lens.targetTexture.height);
                for(int i=0;i<5;i++)
                {
                    bool hdr=i==2 || i==3;
                    Assert.IsTrue(view.Begin(1,i/60f,hdr));
                    Assert.AreEqual(hdr,view.Display.allowHDR);
                    lens.Render();
                    view.Display.Render();
                    Assert.AreEqual(i+1,submitted);
                    Assert.AreEqual(192,result.width);
                    Assert.AreEqual(108,result.height);
                    Assert.AreEqual(hdr,(flags&MetalBridge.Hdr)!=0);
                    if(i==0 || i==2 || i==4) Assert.AreNotEqual(0,flags&MetalBridge.Reset);
                    var active=RenderTexture.active;
                    try
                    {
                        RenderTexture.active=output;
                        image.ReadPixels(new Rect(0,0,width,height),0,0,false);
                    }
                    finally { RenderTexture.active=active; }
                    for(int k=0;k<4;k++)
                    {
                        int x=(k&1)==0?1:width-2,y=(k&2)==0?1:height-2;
                        Color actual=image.GetPixel(x,y);
                        for(int channel=0;channel<3;channel++)
                            Assert.AreEqual(colors[k][channel],actual[channel],.12f,
                                $"frame {i}, pixel {x},{y}, channel {channel}");
                    }
                }
                view.Display.targetTexture=null;
            }
            finally
            {
                Object.Destroy(lens.gameObject);
                Object.Destroy(image);
                Object.Destroy(pattern);
                output.Release();
                Object.Destroy(output);
            }
        }

        [Test]
        public void TemporalJitterIsBoundedAndNeverLeaksToPresentation()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) Assert.Ignore("Requires GPU.");
            var lens=new GameObject("Jitter test").AddComponent<Camera>();
            lens.enabled=false;
            lens.cullingMask=0;
            var output=new RenderTexture(192,108,24);
            output.Create();
            MetalFrame last=default;
            bool Capture(CommandBuffer cmd,ref MetalFrame frame) {last=frame;return true;}
            try
            {
                using var view=new MetalPresentation(lens,192,108,false,false,Capture,true);
                view.Display.targetTexture=output;
                view.Display.enabled=false;
                Assert.AreEqual(128,lens.pixelWidth);
                var baseline=lens.projectionMatrix;
                var offsets=new System.Collections.Generic.HashSet<Vector2>();
                for(int i=0;i<18;i++)
                {
                    Assert.IsTrue(view.Begin(1,i*.016f,false));
                    lens.Render();
                    view.Display.Render();
                    Assert.AreEqual(baseline,lens.projectionMatrix);
                    Assert.AreEqual(MetalBridge.Temporal,last.flags & MetalBridge.Features);
                    Assert.AreNotEqual(IntPtr.Zero,last.depth);
                    Assert.AreNotEqual(IntPtr.Zero,last.motion);
                    Assert.AreEqual(IntPtr.Zero,last.middle);
                    Assert.AreEqual(i==0,(last.flags & MetalBridge.Reset)!=0);
                    Assert.LessOrEqual(Mathf.Abs(last.jitterX),.501f);
                    Assert.LessOrEqual(Mathf.Abs(last.jitterY),.501f);
                    Assert.IsTrue(offsets.Add(new Vector2(last.jitterX,last.jitterY)));
                }
                view.Begin(2,0,false);
                lens.Render();
                view.Display.Render();
                Assert.AreNotEqual(0,last.flags & MetalBridge.Reset);
                Assert.IsTrue(offsets.Contains(new Vector2(last.jitterX,last.jitterY)));
                view.Display.targetTexture=null;
            }
            finally
            {
                Object.Destroy(lens.gameObject);
                output.Release();
                Object.Destroy(output);
            }
        }

        [TestCase(true,false,MetalBridge.Spatial)]
        [TestCase(false,true,MetalBridge.Interpolate)]
        [TestCase(false,false,MetalBridge.Temporal)]
        public void RejectedSubmissionPreservesPictureAndRestartsWithFreshHistory(bool spatial,bool pair,int feature)
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) Assert.Ignore("Requires GPU.");
            var lens=new GameObject("MetalFX recovery").AddComponent<Camera>();
            lens.enabled=false;
            lens.cullingMask=0;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.green;
            var output=new RenderTexture(192,108,24);
            var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);
            output.Create();
            int oldSerial=0;
            bool reject=true;
            MetalFrame submitted=default;
            bool Capture(CommandBuffer cmd,ref MetalFrame f) { submitted=f;return !reject; }
            try
            {
                for(int attempt=0;attempt<2;attempt++)
                {
                    using var view=new MetalPresentation(lens,192,108,spatial,pair,Capture,feature==MetalBridge.Temporal);
                    Assert.IsTrue(view.Ready);
                    view.Display.targetTexture=output;
                    view.Display.enabled=false;
                    Assert.IsTrue(view.Begin(1,0,false));
                    lens.Render();
                    if(reject) UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                        new System.Text.RegularExpressions.Regex("TIDEBREAK_METALFX.*code=61"));
                    view.Display.Render();
                    Assert.AreEqual(feature,submitted.flags & MetalBridge.Features);
                    Assert.AreNotEqual(0,submitted.flags & MetalBridge.Reset);
                    Assert.IsFalse(view.HasPair);
                    Assert.Greater(submitted.serial,oldSerial);
                    oldSerial=submitted.serial;
                    var active=RenderTexture.active;
                    try
                    {
                        RenderTexture.active=output;
                        pixel.ReadPixels(new Rect(95,53,1,1),0,0);
                        Assert.Greater(pixel.GetPixel(0,0).g,.8f);
                    }
                    finally { RenderTexture.active=active; }
                    view.Display.targetTexture=null;
                    Assert.AreEqual(reject?61:0,MetalBridge.FaultCode(feature));
                    if(!reject) continue;
                    MetalBridge.Retry(feature);
                    reject=false;
                }
            }
            finally
            {
                MetalBridge.Retry(feature);
                Object.Destroy(lens.gameObject);
                Object.Destroy(pixel);
                output.Release();
                Object.Destroy(output);
            }
        }

        [TestCase(true,false)]
        [TestCase(true,true)]
        [TestCase(false,true)]
        [TestCase(true,true,1)]
        [TestCase(true,true,2)]
        [TestCase(true,true,3)]
        [TestCase(false,true,2)]
        [TestCase(true,false,4)]
        [TestCase(false,true,5)]
        [TestCase(true,true,6)]
        [TestCase(true,true,7)]
        [TestCase(false,true,7)]
        public void PresentsRealAndIntermediateFramesInOrder(bool spatial,bool interpolate,int aa=0)
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) Assert.Ignore("Requires a graphics device.");
            var lens=new GameObject("Scene").AddComponent<Camera>();
            lens.enabled=false;
            lens.clearFlags=CameraClearFlags.SolidColor;
            var data=lens.GetUniversalAdditionalCameraData();
            data.renderPostProcessing=aa>=4 && aa<=6;
            data.antialiasing=aa switch {
                4=>AntialiasingMode.FastApproximateAntialiasing,
                5=>AntialiasingMode.SubpixelMorphologicalAntiAliasing,
                6=>AntialiasingMode.TemporalAntiAliasing,_=>AntialiasingMode.None
            };
            var prefs=new Preferences();
            prefs.GraphicsLevels[(int)Effect.Antialias]=aa+1;
            int actual=GraphicsSupport.Anti(prefs,6);
            lens.cullingMask=0;
            var output=new RenderTexture(192,108,24,RenderTextureFormat.ARGB32);
            output.Create();
            var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);
            int calls=0;
            MetalFrame last=default;
            bool Mark(CommandBuffer cmd,ref MetalFrame f)
            {
                calls++;
                last=f;
                if(f.previous!=IntPtr.Zero)
                {
                    foreach(var image in Resources.FindObjectsOfTypeAll<RenderTexture>())
                    {
                        if(image.name!="Tide / MetalFX midpoint" || image.GetNativeTexturePtr()!=f.middle) continue;
                        cmd.SetRenderTarget(image);
                        cmd.ClearRenderTarget(false,true,Color.magenta);
                        break;
                    }
                }
                return true;
            }

            try
            {
                using(var view=new MetalPresentation(lens,192,108,spatial,interpolate,Mark,false,actual))
                {
                    Assert.IsTrue(view.Ready);
                    Assert.IsTrue(view.OwnsTarget);
                    Assert.AreEqual((spatial?128:192)*(actual==7?1.5f:1f),lens.targetTexture.width);
                    Assert.AreEqual(actual is >=1 and <=3?1<<actual:1,lens.targetTexture.antiAliasing);
                    view.Display.targetTexture=output;
                    view.Display.enabled=false;
                    Color Draw(int page,float t,Color color,bool real)
                    {
                        lens.backgroundColor=color;
                        if(actual==6) data.resetHistory=true;
                        Assert.AreEqual(real,view.Begin(page,t,false));
                        if(real) lens.Render();
                        view.Display.Render();
                        var saved=RenderTexture.active;
                        RenderTexture.active=output;
                        pixel.ReadPixels(new Rect(95,53,1,1),0,0);
                        RenderTexture.active=saved;
                        return pixel.GetPixel(0,0);
                    }
                    Assert.Greater(Draw(1,0,Color.red,true).r,.8f);
                    Assert.AreEqual(1,calls);
                    Assert.AreEqual((spatial?1:0)+(interpolate?2:0),last.flags & 3);
                    Assert.AreNotEqual(0,last.flags & MetalBridge.Reset);
                    Assert.AreNotEqual(IntPtr.Zero,last.scaled);
                    if(spatial && actual is 1 or 2 or 3 or 7)
                        Assert.AreNotEqual(lens.targetTexture.GetNativeTexturePtr(),last.source);
                    var start=last.scaled;
                    var sample=Draw(1,.01f,Color.green,true);
                    if(interpolate)
                    {
                        Assert.Greater(sample.r,.8f);
                        Assert.Greater(sample.b,.8f);
                        Assert.Less(sample.g,.1f);
                    }
                    else Assert.Greater(sample.g,.8f);
                    Assert.AreEqual(2,calls);
                    if(interpolate)
                    {
                        Assert.AreNotEqual(IntPtr.Zero,last.depth);
                        Assert.AreNotEqual(IntPtr.Zero,last.motion);
                        Assert.AreNotEqual(IntPtr.Zero,last.middle);
                        Assert.AreNotEqual(start,last.scaled);
                        Assert.AreEqual(start,last.previous);
                        Assert.IsTrue(view.HasPair);
                        Assert.Greater(Draw(1,.02f,Color.blue,false).g,.8f);
                        Assert.AreEqual(2,calls);
                        Assert.Greater(Draw(1,.03f,Color.blue,true).r,.8f);
                        Assert.AreEqual(start,last.scaled);
                    }
                    Assert.Greater(Draw(2,0,Color.red,true).r,.8f);
                    Assert.IsFalse(view.HasPair);
                    Assert.AreNotEqual(0,last.flags & MetalBridge.Reset);
                    view.Display.targetTexture=null;
                }
                Assert.IsNull(lens.targetTexture);
                Assert.IsFalse(lens.enabled);
            }
            finally
            {
                Object.Destroy(lens.gameObject);
                Object.Destroy(pixel);
                output.Release();
                Object.Destroy(output);
            }
        }
    }
}
