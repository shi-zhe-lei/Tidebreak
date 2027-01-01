using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    internal static class CameraOptics
    {
        internal static Vector4 Lighting(Preferences options,bool depthAvailable)
        {
            return depthAvailable?new Vector4(options.Level(Effect.Occlusion),options.Level(Effect.Contact),
                options.Level(Effect.Indirect),options.Level(Effect.SSR)):Vector4.zero;
        }

        internal static Vector4 Lens(Preferences options,bool web,bool moored)
        {
            if(web) return Vector4.zero;
            return new Vector4(moored?0:options.Level(Effect.LensDrops),
                options.LessMotion?0:options.Level(Effect.Flare),
                options.Level(Effect.Sharpen),options.Level(Effect.Exposure));
        }

        /// <summary>Estimate wetness from actual runner clearance and the transition back onto the water.
        /// Absolute playback time makes the film pause with the race. A seek clears temporal state.</summary>
        internal static float Wetness(float spray,float previous,float height,float speed,float boost,float dt,bool moored)
        {
            if(moored || dt<0 || dt>.35f) return 0;
            float impact=previous>.085f && height<=.085f && dt>.00001f?
                Clamp01((previous-height)/(dt*7f))*.78f:0;
            float wash=InverseLerp(28,93,speed)*(.18f+.24f*boost)*(1-InverseLerp(.04f,.48f,height));
            return Max(impact,Max(wash,spray*Exp(-dt*1.55f)));
        }
    }

    /// <summary>One pre-post pass for the main race camera only. The mirror and HUD never meter the scene.</summary>
    internal sealed class ScreenPass : ScriptableRenderPass,IDisposable
    {
        static readonly int LightId=Shader.PropertyToID("_ScreenLight"),OpticsId=Shader.PropertyToID("_Optics"),
            FilmId=Shader.PropertyToID("_SprayFilm"),LensId=Shader.PropertyToID("_LensMotion"),
            ExposureId=Shader.PropertyToID("_ExposureHistory");
        Material material;
        Camera target;
        RTHandle meter;
        Vector4 light,levels;
        float previousTime=float.NegativeInfinity,lastHeight,splash,clock,adapt;
        bool subscribed,depth,primed;

        sealed class Blit
        {
            public TextureHandle Source;
            public Material Material;
            public int Pass;
        }

        public ScreenPass()
        {
            renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture=true;
        }

        /// <summary>Only enqueue a colour copy if an active effect needs it. Disabled settings own no history.</summary>
        public void Frame(Camera camera,Preferences options,float t,float altitude,float speed,float power,bool moored)
        {
            light=CameraOptics.Lighting(options,!Preferences.Web);
            levels=CameraOptics.Lens(options,Preferences.Web,moored);
            if(levels.w==0) ReleaseMeter();
            if(levels==Vector4.zero && light==Vector4.zero)
            {
                Detach();
                previousTime=float.NegativeInfinity;
                return;
            }
            if(!material)
            {
                material=Geo.Material("Optics");
                material.SetTexture(FilmId,Resources.Load<Texture2D>("SprayFilm"));
            }
            if(!material.shader.isSupported) { ReleaseMeter();Detach();return; }

            float dt=t-previousTime;
            if(target!=camera || dt<0 || dt>.35f) {primed=false;splash=clock=0;dt=0;lastHeight=altitude;}
            previousTime=t;
            target=camera;
            splash=CameraOptics.Wetness(splash,lastHeight,altitude,speed,power,dt,moored);
            lastHeight=altitude;
            clock+=dt*(options.LessMotion?.15f:1)*(1+Clamp01(speed/85f)*.54f);
            adapt=1-Exp(-dt*2.25f);
            material.SetVector(LensId,new Vector4(clock,splash,moored?0:options.LessMotion?.38f:1,0));

            depth=!Preferences.Web && (light!=Vector4.zero || levels.y>0);
            ConfigureInput(depth?ScriptableRenderPassInput.Depth:ScriptableRenderPassInput.None);
            if(!subscribed)
            {
                RenderPipelineManager.beginCameraRendering+=Enqueue;
                subscribed=true;
            }
        }

        void Enqueue(ScriptableRenderContext context,Camera camera)
        {
            if(!target || camera!=target || !material) return;
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
        }

        // Blending into one persistent pixel is equivalent to an exponential moving average of
        // target exposure. ReadWrite retains the previous value on tile renderers, without a GPU readback.
        TextureHandle Meter(RenderGraph graph,TextureHandle source)
        {
            if(meter==null)
            {
                var format=SystemInfo.IsFormatSupported(GraphicsFormat.R16G16B16A16_SFloat,GraphicsFormatUsage.Blend)?
                    GraphicsFormat.R16G16B16A16_SFloat:GraphicsFormat.R8G8B8A8_UNorm;
                meter=RTHandles.Alloc(1,1,colorFormat:format,filterMode:FilterMode.Point,name:"Tidebreak / exposure");
                material.SetTexture(ExposureId,meter.rt);
                primed=false;
            }
            var history=graph.ImportTexture(meter,new ImportResourceParams {
                clearOnFirstUse=!primed,clearColor=Color.black,discardOnLastUse=false
            });
            var lens=material.GetVector(LensId);
            lens.w=primed?adapt:1;
            material.SetVector(LensId,lens);
            using var builder=graph.AddRasterRenderPass<Blit>("Tidebreak / meter scene",out var pass);
            builder.UseTexture(source,AccessFlags.Read);
            builder.SetRenderAttachment(history,0,AccessFlags.ReadWrite);
            pass.Source=source;pass.Material=material;pass.Pass=0;
            builder.SetRenderFunc<Blit>(Draw);
            primed=true;
            return history;
        }

        public override void RecordRenderGraph(RenderGraph graph,ContextContainer frameData)
        {
            var data=frameData.Get<UniversalResourceData>();
            if(data.isActiveTargetBackBuffer || !material) return;
            var source=data.activeColorTexture;
            bool hasDepth=depth && data.cameraDepthTexture.IsValid();
            var requested=levels;
            if(!hasDepth) requested.y=0;
            material.SetVector(LightId,hasDepth?light:Vector4.zero);
            material.SetVector(OpticsId,requested);
            if(!hasDepth && requested==Vector4.zero) return;
            var history=levels.w>0?Meter(graph,source):default;
            var descriptor=graph.GetTextureDesc(source);
            descriptor.name="Tidebreak / scene optics";
            descriptor.clearBuffer=false;
            var destination=graph.CreateTexture(descriptor);
            using(var builder=graph.AddRasterRenderPass<Blit>("Tidebreak / light and optics",out var pass))
            {
                builder.UseTexture(source,AccessFlags.Read);
                if(hasDepth) builder.UseTexture(data.cameraDepthTexture,AccessFlags.Read);
                if(history.IsValid()) builder.UseTexture(history,AccessFlags.Read);
                builder.SetRenderAttachment(destination,0,AccessFlags.Write);
                pass.Source=source;pass.Material=material;pass.Pass=1;
                builder.SetRenderFunc<Blit>(Draw);
            }
            data.cameraColor=destination;
        }

        static void Draw(Blit pass,RasterGraphContext context)
        {
            RTHandle source=pass.Source;
            Vector4 scale=source.useScaling?source.rtHandleProperties.rtHandleScale:Vector4.one;
            Blitter.BlitTexture(context.cmd,source,new Vector4(scale.x,scale.y,0,0),pass.Material,pass.Pass);
        }

        void ReleaseMeter()
        {
            if(meter==null) return;
            if(material) material.SetTexture(ExposureId,null);
            meter.Release();
            meter=null;
            primed=false;
        }

        internal void Detach()
        {
            if(subscribed) RenderPipelineManager.beginCameraRendering-=Enqueue;
            subscribed=false;
            target=null;
        }

        public void Dispose()
        {
            Detach();
            ReleaseMeter();
            SeaEffects.Release(material);
            material=null;
        }
    }
}
