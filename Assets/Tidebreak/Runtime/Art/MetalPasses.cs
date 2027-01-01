using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Tidebreak
{
    /// <summary>Export URP's depth and motion only for rendered frames in an interpolated sequence.
    /// Composite the selected scene image on the presentation camera before the native HUD pass.</summary>
    internal sealed class MetalPasses : ScriptableRenderPass
    {
        sealed class Batch
        {
            internal TextureHandle source;
            internal Material material;
            internal int pass;
        }

        readonly Material convert;
        readonly RTHandle depth,motion;
        internal RTHandle Image;
        internal bool Captured;
        internal Vector2 Jitter;

        internal MetalPasses(Material converter=null,RTHandle z=null,RTHandle velocity=null)
        {
            convert=converter;
            depth=z;
            motion=velocity;
            renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture=true;
            if(convert) ConfigureInput(ScriptableRenderPassInput.Motion | ScriptableRenderPassInput.Depth);
        }

        public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
        {
            var data=frame.Get<UniversalResourceData>();
            if(!convert)
            {
                Copy(graph,"Tide / present",graph.ImportTexture(Image),data.activeColorTexture,0);
                return;
            }
            if(!data.cameraDepthTexture.IsValid() || !data.motionVectorColor.IsValid()) return;
            // URP applies a separate TAA offset after setting up its non-jittered motion matrices.
            var view=frame.Get<UniversalCameraData>();
            var delta=view.GetProjectionMatrix();
            var original=view.camera.projectionMatrix;
            var offset=MetalPresentation.Offset(original,delta);
            Jitter=new Vector2(offset.x*view.scaledWidth,offset.y*view.scaledHeight);
            Copy(graph,"Tide / MetalFX depth",data.cameraDepthTexture,graph.ImportTexture(depth),0);
            Copy(graph,"Tide / MetalFX motion",data.motionVectorColor,graph.ImportTexture(motion),1);
            Captured=true;
        }

        void Copy(RenderGraph graph,string name,TextureHandle from,TextureHandle to,int pass)
        {
            using var builder=graph.AddRasterRenderPass<Batch>(name,out var batch);
            batch.source=from;
            batch.material=convert;
            batch.pass=pass;
            builder.UseTexture(from,AccessFlags.Read);
            builder.SetRenderAttachment(to,0,AccessFlags.WriteAll);
            builder.AllowPassCulling(false);
            builder.SetRenderFunc(static (Batch b,RasterGraphContext context)=>
            {
                RTHandle texture=b.source;
                var factor=texture.useScaling?texture.rtHandleProperties.rtHandleScale:Vector4.one;
                var uv=new Vector4(factor.x,factor.y,0,0);
                if(b.material) Blitter.BlitTexture(context.cmd,texture,uv,b.material,b.pass);
                else Blitter.BlitTexture(context.cmd,texture,uv,0,true);
            });
        }
    }
}
