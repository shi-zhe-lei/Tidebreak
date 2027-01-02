#if !UNITY_ANDROID || UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tidebreak
{
    /// <summary>Render a real scene, then submit the in-between image and the cached real image on successive
    /// display ticks. The simulation, network loop, controls and HUD continue on every tick.</summary>
    internal sealed class MetalPresentation : IDisposable
    {
        internal delegate bool Encoder(CommandBuffer cmd,ref MetalFrame frame);

        sealed class Surface
        {
            internal readonly RTHandle handle;
            internal readonly IntPtr native;
            readonly bool exported;
            readonly string error;
            internal RenderTexture Image=>handle.rt;
            internal bool Ready=>Image && Image.IsCreated() && (!exported || native!=IntPtr.Zero);

            internal Surface(string name,int w,int h,RenderTextureFormat format,int z=0,int samples=1,
                bool output=false,bool export=true)
            {
                exported=export;
                // MetalFX reads scene, depth and velocity. Only its destinations need shader writes.
                // The plug-in stages incompatible surfaces in private Metal textures when necessary.
                var texture=new RenderTexture(w,h,z,format,RenderTextureReadWrite.Linear)
                {
                    name="Tide / "+name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,
                    enableRandomWrite=output && SystemInfo.SupportsRandomWriteOnRenderTextureFormat(format),
                    antiAliasing=samples,bindTextureMS=false,useMipMap=false,autoGenerateMips=false
                };
                handle=RTHandles.Alloc(texture,true);
                try
                {
                    if(!texture.Create() && !texture.IsCreated()) { error="Create returned false";return; }
                    // An MSAA scene or an interpolation-only source is sampled by Unity, never by MetalFX.
                    // Querying its native texture can return nil on Metal before resolve.
                    if(exported) native=texture.GetNativeTexturePtr();
                }
                catch(UnityException e) { error=e.Message; }
            }

            internal void Report(int feature,int stage)
            {
                bool pointer=Image.IsCreated() && exported && native==IntPtr.Zero;
                string reason=error??(pointer?"null native pointer":"not created");
                MetalBridge.Fail(feature,pointer?63:stage,$"{Image.name} {Image.width}x{Image.height} "+
                    $"{Image.graphicsFormat} samples={Image.antiAliasing} write={Image.enableRandomWrite} {reason}");
            }
        }

        readonly int serial=MetalBridge.NewSerial();
        readonly Camera lens;
        readonly bool originallyEnabled;
        readonly Encoder submit;
        readonly Surface scene,resolved,depth,motion,middle;
        readonly DepthTextureMode originalDepth;
        Vector2 jitter,previousShift;
        int phase,misses;
        bool movedProjection;
        Surface real,previous;
        readonly MetalPasses inputs,present=new();
        readonly Material conversion;
        internal readonly Camera Display;
        internal readonly bool Spatial,Interpolate,Temporal;
        internal bool Ready=>scene.Ready && real.Ready && (resolved==null || resolved.Ready) &&
            (!Interpolate || previous.Ready && middle.Ready) && (!(Interpolate || Temporal) ||
            depth.Ready && motion.Ready && conversion && conversion.shader.isSupported);
        internal bool Matches(int w,int h,bool spatial,bool interpolate,bool temporal)=>real.Image.width==w &&
            real.Image.height==h && Spatial==spatial && Interpolate==interpolate && Temporal==temporal && Ready;
        // Attribute a combined path's failure to the stage that actually needed the resource.
        internal void ReportFailure()
        {
            if(Ready) return;
            int color=Temporal?MetalBridge.Temporal:Spatial?MetalBridge.Spatial:MetalBridge.Interpolate;
            int vectors=Temporal?MetalBridge.Temporal:MetalBridge.Interpolate;
            if(!scene.Ready) scene.Report(color,50);
            else if(resolved!=null && !resolved.Ready) resolved.Report(MetalBridge.Spatial,51);
            else if(!real.Ready) real.Report(color,52);
            else if(Interpolate && !previous.Ready) previous.Report(MetalBridge.Interpolate,53);
            else if(Interpolate && !middle.Ready) middle.Report(MetalBridge.Interpolate,54);
            else if(!depth.Ready) depth.Report(vectors,55);
            else if(!motion.Ready) motion.Report(vectors,56);
            else MetalBridge.Fail(vectors,57,"MetalInputs shader missing or unsupported");
        }

        internal bool OwnsTarget=>lens.targetTexture==scene.Image;
        internal float SceneScale(int width)=>(float)scene.Image.width/Mathf.Max(1,width);
        internal float OutputScale(int width)=>(float)real.Image.width/Mathf.Max(1,width);
        internal bool HasPair { get; private set; }
        internal float BaseFps { get; private set; }
        double rateStart,lastRender;
        int count,context;
        bool history,cached,rendered,hdr;
        Vector3 eye;
        Quaternion view;
        float fov,time;

        internal MetalPresentation(Camera camera,int w,int h,bool spatial,bool interpolate,Encoder encode,bool temporal=false,int aa=0)
        {
            if(temporal && (spatial || interpolate || aa!=0)) throw new ArgumentException("Temporal owns the resolve.");
            lens=camera;
            originalDepth=lens.depthTextureMode;
            originallyEnabled=lens.enabled;
            submit=encode;
            Spatial=spatial;
            Interpolate=interpolate;
            Temporal=temporal;
            int x=spatial || temporal?Mathf.RoundToInt(w*2f/3):w;
            int y=spatial || temporal?Mathf.RoundToInt(h*2f/3):h;
            int samples=aa is >=1 and <=3?1<<aa:1;
            int sw=aa==7?Mathf.RoundToInt(x*1.5f):x,sh=aa==7?Mathf.RoundToInt(y*1.5f):y;
            bool resolve=spatial && (samples>1 || aa==7);
            scene=new Surface("MetalFX scene",sw,sh,RenderTextureFormat.ARGBHalf,24,samples,
                export:temporal || spatial && !resolve);
            // Unity resolves MSAA while sampling. Send a single-sample texture to the plug-in.
            if(resolve)
                resolved=new Surface("MetalFX resolved",x,y,RenderTextureFormat.ARGBHalf);
            real=new Surface("MetalFX color",w,h,RenderTextureFormat.ARGBHalf,output:true);
            if(interpolate)
            {
                previous=new Surface("MetalFX previous",w,h,RenderTextureFormat.ARGBHalf,output:true);
                middle=new Surface("MetalFX midpoint",w,h,RenderTextureFormat.ARGBHalf,output:true);
            }
            if(interpolate || temporal)
            {
                lens.depthTextureMode|=DepthTextureMode.Depth | DepthTextureMode.MotionVectors;
                depth=new Surface("MetalFX depth",x,y,RenderTextureFormat.RFloat);
                motion=new Surface("MetalFX motion",x,y,RenderTextureFormat.RGHalf);
                var shader=Resources.Load<Shader>("MetalInputs");
                if(!shader || !shader.isSupported) return;
                conversion=new Material(shader) { name="MetalInputs" };
                conversion.SetVector("_OutputPixels",new Vector4(w,h,0,0));
                inputs=new MetalPasses(conversion,depth.handle,motion.handle);
            }
            if(!Ready) return;
            Display=new GameObject("MetalFX presentation").AddComponent<Camera>();
            Display.transform.SetParent(lens.transform,false);
            Display.depth=lens.depth+10;
            Display.targetDisplay=lens.targetDisplay;
            Display.cullingMask=0;
            Display.clearFlags=CameraClearFlags.SolidColor;
            Display.allowHDR=true;
            Display.useOcclusionCulling=false;
            Display.allowMSAA=false;
            var data=Display.GetUniversalAdditionalCameraData();
            data.renderShadows=data.renderPostProcessing=data.requiresColorTexture=data.requiresDepthTexture=false;
            data.allowHDROutput=true;
            lens.targetTexture=scene.Image;
            RenderPipelineManager.beginCameraRendering+=Schedule;
            RenderPipelineManager.endCameraRendering+=Rendered;
        }

        internal static bool ReuseOutput(bool temporal,bool history,int state)=>
            temporal && history && (state&MetalBridge.Temporal)!=0;

        internal void ResetHistory()
        {
            history=cached=HasPair=false;
            phase=0;
            previousShift=Vector2.zero;
            lens.GetUniversalAdditionalCameraData().resetHistory=true;
        }

        /// <summary>A discontinuity drops a pending real image too. Never synthesize across a seek or camera cut.</summary>
        internal bool Begin(int page,float clock,bool outputHdr)
        {
            bool cut=page!=context || clock<time || clock-time>.13f || hdr!=outputHdr ||
                Time.realtimeSinceStartupAsDouble-lastRender>.13 ||
                (lens.transform.position-eye).sqrMagnitude>144 ||
                Quaternion.Angle(lens.transform.rotation,view)>32 || Mathf.Abs(fov-lens.fieldOfView)>10;
            if(cut) ResetHistory();
            if(Temporal && Display)
            {
                if(Display.allowHDR!=outputHdr) Display.allowHDR=outputHdr;
                present.DirectSdr=!outputHdr;
            }
            context=page;
            time=clock;
            hdr=outputHdr;
            eye=lens.transform.position;
            view=lens.transform.rotation;
            fov=lens.fieldOfView;
            rendered=false;
            lens.enabled=!cached;
            inputs?.BeginCapture();
            return lens.enabled;
        }

        // Eight samples per output pixel at 1.5x means 18 phases per input pixel.
        internal static Vector2 Sample(int index)
        {
            static float RadicalInverse(int n,int radix)
            {
                float v=0,f=1;
                while(n>0) { f/=radix;v+=f*(n%radix);n/=radix; }
                return v;
            }
            int i=index%18+1;
            return new Vector2(RadicalInverse(i,2)-.5f,RadicalInverse(i,3)-.5f);
        }

        // Match URP's GPU projection and MotionVectorsCommon.hlsl, including render-to-texture Y.
        internal static Vector2 Offset(Matrix4x4 basic,Matrix4x4 shifted)
        {
            var a=GL.GetGPUProjectionMatrix(basic,true);
            var b=GL.GetGPUProjectionMatrix(shifted,true);
            return new Vector2((a.m02-b.m02)*.5f,(a.m12-b.m12)*(SystemInfo.graphicsUVStartsAtTop?-.5f:.5f));
        }

        void ConfigureInputs()
        {
            Vector2 shift=Vector2.zero;
            if(Temporal)
            {
                var p=lens.projectionMatrix;
                var sample=Sample(phase++);
                int w=scene.Image.width,h=scene.Image.height;
                var shifted=Matrix4x4.Translate(new Vector3(sample.x*2/w,sample.y*2/h,0))*p;
                lens.nonJitteredProjectionMatrix=p;
                lens.projectionMatrix=shifted;
                movedProjection=true;
                shift=Offset(p,shifted);
                jitter=new Vector2(shift.x*w,shift.y*h);
            }
            var change=shift-previousShift;
            previousShift=shift;
            conversion.SetVector("_SampleShift",new Vector4(change.x,change.y,history?1:0,0));
        }

        void RestoreProjection()
        {
            if(!movedProjection || !lens) return;
            lens.ResetProjectionMatrix();
            lens.nonJitteredProjectionMatrix=lens.projectionMatrix;
            movedProjection=false;
        }

        void Rendered(ScriptableRenderContext context,Camera camera)
        {
            if(camera!=lens) return;
            RestoreProjection();
            rendered=true;
            double now=Time.realtimeSinceStartupAsDouble;
            if(rateStart==0 || now-rateStart>2) {rateStart=now;count=0;BaseFps=0;}
            else if(++count>0 && now-rateStart>=.5)
            {
                BaseFps=(float)(count/(now-rateStart));
                count=0;
                rateStart=now;
            }
        }

        void Schedule(ScriptableRenderContext context,Camera camera)
        {
            if(camera==lens && inputs!=null)
            {
                ConfigureInputs();
                lens.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(inputs);
            }
            if(camera!=Display) return;
            if(cached)
            {
                present.Image=real.handle;
                cached=false;
            }
            else if(rendered) Encode(context);
            else { history=HasPair=false; return; }
            Display.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(present);
        }

        // Execute after the source camera and before URP imports the image for presentation.
        void Encode(ScriptableRenderContext context)
        {
            double now=Time.realtimeSinceStartupAsDouble;
            bool pair=Interpolate && inputs.Captured;
            bool temporal=Temporal && inputs.Captured;
            if(inputs!=null)
            {
                // A transient first-frame miss must not permanently disable a supported feature.
                // Present real colour while warming up and restart history at the next valid capture.
                if(inputs.Captured) misses=0;
                else if(++misses==4)
                {
                    int code=inputs.Missing;
                    string reason=code==58?"depth":code==59?"motion":"depth and motion or pass";
                    MetalBridge.Fail(Temporal?MetalBridge.Temporal:MetalBridge.Interpolate,code,
                        $"missing {reason} for {misses} frames serial={serial}");
                }
            }
            if(pair) jitter=inputs.Jitter;
            if(pair && history) (previous,real)=(real,previous);
            var cmd=CommandBufferPool.Get("Tide / MetalFX");
            try
            {
                // A warm temporal output is persistent and already contains the last picture.
                // Keep that image for a late failure instead of upscaling a backup every tick.
                // Always seed the first frame, history cuts and missing depth/motion.
                bool reuse=temporal && ReuseOutput(temporal,history,MetalBridge.State);
                if(resolved!=null) cmd.Blit(scene.Image,resolved.Image);
                if(!reuse) cmd.Blit(scene.Image,real.Image);
                if(pair && history) cmd.Blit(scene.Image,middle.Image);
                var frame=new MetalFrame
                {
                    source=(resolved??scene).native,scaled=real.native,
                    previous=pair && history?previous.native:IntPtr.Zero,
                    depth=pair || temporal?depth.native:IntPtr.Zero,motion=pair || temporal?motion.native:IntPtr.Zero,
                    middle=pair?middle.native:IntPtr.Zero,serial=serial,
                    jitterX=jitter.x,jitterY=jitter.y,
                    flags=(temporal?MetalBridge.Temporal:0) | (Spatial?MetalBridge.Spatial:0) | (pair?MetalBridge.Interpolate:0) |
                        (history?0:MetalBridge.Reset) | (SystemInfo.usesReversedZBuffer?MetalBridge.Reversed:0) |
                        (hdr?MetalBridge.Hdr:0),
                    nearZ=lens.nearClipPlane,farZ=lens.farClipPlane,aspect=lens.aspect,
                    fovRadians=lens.fieldOfView*Mathf.Deg2Rad,
                    deltaSeconds=history?Mathf.Max(.0001f,(float)(now-lastRender)):1f/60
                };
                bool queued=(Spatial || pair || temporal) && submit(cmd,ref frame);
                if(!queued && (Spatial || pair || temporal))
                {
                    if(reuse) cmd.Blit(scene.Image,real.Image);
                    MetalBridge.Fail(frame.flags,61,$"render event preparation rejected serial={serial}");
                }
                context.ExecuteCommandBuffer(cmd);
                cached=HasPair=queued && pair && history;
                present.Image=cached?middle.handle:real.handle;
                history=queued && (pair || temporal);
                lastRender=now;
            }
            finally { CommandBufferPool.Release(cmd); }
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering-=Schedule;
            RenderPipelineManager.endCameraRendering-=Rendered;
            if(lens)
            {
                RestoreProjection();
                lens.depthTextureMode=originalDepth;
                if(OwnsTarget) lens.targetTexture=null;
                lens.enabled=originallyEnabled;
            }
            if(Display)
            {
                Display.enabled=false;
                SeaEffects.Release(Display.gameObject);
            }
            scene.handle.Release();
            resolved?.handle.Release();
            real.handle.Release();
            previous?.handle.Release();
            middle?.handle.Release();
            depth?.handle.Release();
            motion?.handle.Release();
            SeaEffects.Release(conversion);
        }
    }
}
#endif
