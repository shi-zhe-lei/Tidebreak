using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Tidebreak
{
    /// <summary>Composite the single HUD mesh after the final scene upscale. Exclude it from temporal history.</summary>
    internal sealed class InstrumentsPass : ScriptableRenderPass, IDisposable
    {
        readonly Camera lens;
        readonly Canvas2D canvas;
        readonly UniversalAdditionalCameraData data;
        readonly int original;
        Camera destination;
        bool separate;
        internal void Redirect(Camera display)
        {
            if(display!=destination) Scale=0;
            destination=display;
        }
        string lastMode;
        internal float Scale { get; private set; }
        Vector2 output;
        ColorGamut gamut;
        static readonly int Curve=Shader.PropertyToID("_DisplayCurve");
        sealed class Batch
        {
            public Mesh mesh;
            public Material material;
        }

        public InstrumentsPass(Camera camera,Canvas2D ui,UniversalAdditionalCameraData owner)
        {
            lens=camera;canvas=ui;data=owner;original=lens.cullingMask;
            renderPassEvent=RenderPassEvent.AfterRendering;
            RenderPipelineManager.beginCameraRendering+=Schedule;
        }

        internal void Enable(bool active,Vector2 curve)
        {
            var mode=active?curve:Vector2.zero;
            var space=mode.x>0?HDROutputSettings.main.displayColorGamut:default;
            if(mode!=output || space!=gamut)
            {
                output=mode;gamut=space;
                var material=canvas.InkMaterial;
                if(mode.x>0)
                    HDROutputUtils.ConfigureHDROutput(material,space,
                        HDROutputUtils.Operation.ColorConversion|HDROutputUtils.Operation.ColorEncoding);
                else HDROutputUtils.ConfigureHDROutput(material,(HDROutputUtils.Operation)0);
                material.SetVector(Curve,new Vector4(mode.x,mode.y,0,0));
            }
            if(active==separate) return;
            separate=active;
            lens.cullingMask=active?original & ~(1<<5):original;
        }

        void Schedule(ScriptableRenderContext context,Camera current)
        {
            if(!separate || current!=(destination?destination:lens) || !canvas.Visible) return;
            (destination?destination.GetUniversalAdditionalCameraData():data).scriptableRenderer.EnqueuePass(this);
        }

        public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
        {
            var view=frame.Get<UniversalCameraData>();
            var descriptor=view.cameraTargetDescriptor;
            if(!destination) Scale=(float)view.scaledWidth/Mathf.Max(1,lens.pixelWidth);
#if ENABLE_UPSCALER_FRAMEWORK
            if(Application.isBatchMode && RenderPipelineManager.currentPipeline is UniversalRenderPipeline pipeline &&
                lastMode!=pipeline.activeUpscalerName)
            {
                lastMode=pipeline.activeUpscalerName;
                Debug.Log($"TIDEBREAK_CAMERA {view.scaledWidth}x{view.scaledHeight} output={lens.pixelWidth}x{lens.pixelHeight} msaa={descriptor.msaaSamples} aa={view.antialiasing} hdr={view.isHDROutputActive} upscaler={lastMode}");
            }
#endif
            var output=frame.Get<UniversalResourceData>();
            using var draw=graph.AddRasterRenderPass<Batch>("Tide / instruments",out var batch);
            batch.mesh=canvas.Batch;
            batch.material=canvas.InkMaterial;
            draw.SetRenderAttachment(output.activeColorTexture,0,AccessFlags.ReadWrite);
            draw.AllowPassCulling(false);
            draw.SetRenderFunc(static (Batch b,RasterGraphContext ctx)=>
                ctx.cmd.DrawMesh(b.mesh,Matrix4x4.identity,b.material,0,0));
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering-=Schedule;
            if(lens) lens.cullingMask=original;
        }
    }
}
