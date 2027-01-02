using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>Mobile defaults only apply before the first save. A dense screen spends its
    /// extra pixels on the HUD first. Never use these budgets to change the simulation clock.</summary>
    internal static class AndroidGraphics
    {
        internal static int FirstPreset(int ramMiB,int cores,int shaderLevel,bool vulkan,long pixels)
        {
            if(ramMiB<3_800 || cores<6 || shaderLevel<35) return 0;
            if(ramMiB<7_000 || !vulkan || shaderLevel<45 || pixels>4_800_000) return 1;
            return 2;
        }

        internal static int DevicePreset()=>FirstPreset(SystemInfo.systemMemorySize,SystemInfo.processorCount,
            SystemInfo.graphicsShaderLevel,SystemInfo.graphicsDeviceType==GraphicsDeviceType.Vulkan,
            (long)Screen.width*Screen.height);

        /// <summary>Keep expensive passes opt-in on phones. Low, medium and high avoid a second camera.</summary>
        internal static int Baseline(Effect e,int quality)
        {
            int q=Clamp(quality,0,4);
            int detail=q>=4?3:q>=3?2:1;
            return e switch
            {
                Effect.NativeHud or Effect.Adaptive or Effect.Wear or Effect.Smoke or Effect.ShadowCache or Effect.ShadowBlend=>1,
                Effect.Antialias=>q==0?0:q>=4?2:1,
                Effect.Light=>q==0?0:1,
                Effect.Foam or Effect.Waves=>q==0?0:detail,
                Effect.Hull or Effect.Finish or Effect.Wet=>q<2?0:detail,
                Effect.Shadows or Effect.Cascades=>q<2?0:q==2?1:2,
                Effect.Range=>q<2?0:q==2?1:q==3?4:5,
                Effect.Soft=>q==4?1:0,
                Effect.Reflection=>q>=3?q-2:0,
                Effect.Cadence=>q>=4?1:2,
                Effect.Weather=>q>=1?1:0,
                Effect.Bloom or Effect.Sky or Effect.Caustics or Effect.Transparency or Effect.Droplets=>q>=2?1:0,
                Effect.ShoreFoam or Effect.Rain or Effect.Scattering or Effect.GlassDrops=>q>=3?1:0,
                Effect.Clouds or Effect.CloudShadow or Effect.Fog or Effect.LensDrops or Effect.Refraction=>q==4?1:0,
                Effect.Wake or Effect.SprayCurtain=>detail,
                Effect.Mist=>q==0?0:detail,
                _=>0
            };
        }

        /// <summary>Budget the 3D scene by surface area, including on tablets and foldables.</summary>
        internal static float Ceiling(int quality,int width,int height)
        {
            float budget=quality switch {0=>820_000,1=>1_150_000,2=>1_650_000,3=>2_300_000,_=>3_200_000};
            float maxScale=quality switch {0=>.72f,1=>.85f,_=>1};
            if(width<=0 || height<=0) return maxScale;
            return Clamp(Sqrt(budget/width/height),.45f,maxScale);
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    /// <summary>The APK contains only the URP spatial scaler and the mobile AA paths.</summary>
    internal static class GraphicsSupport
    {
        static int samples;
        internal static int Samples()
        {
            if(samples==0)
            {
                var descriptor=new RenderTextureDescriptor(320,200,RenderTextureFormat.DefaultHDR,24){msaaSamples=4};
                samples=Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
            }
            return samples;
        }
        internal static int Upscale(Preferences p)=>p.Level(Effect.Upscale)==1 &&
            SystemInfo.graphicsShaderLevel>=45?1:0;
        internal static bool Generate(Preferences p)=>false;
        internal static int SelectedMetal(Preferences p,Effect e)=>0;
        internal static void RetrySelection(Preferences p,Effect changed) { }

        internal static int Anti(Preferences p,int up)
        {
            int value=p.Level(Effect.Antialias);
            if(value is 4 or 5) return value;
            if(value is not (1 or 2)) return 0;
            int count=Samples();
            return count>=4?value:count>=2?1:0;
        }

        internal static float Scale(Preferences p,int width,int height,int up,int aa,bool adaptive)
        {
            float budget=AndroidGraphics.Ceiling(p.Quality,width,height);
            float scale=p.Level(Effect.Scale) switch {1=>1,2=>.67f,3=>.75f,4=>.85f,5=>1.15f,_=>budget};
            if(up==1) scale=Min(.80f,scale);
            return adaptive?Min(budget,scale):scale;
        }

        internal static string Note(Preferences p,Effect e,bool en)
        {
            if(e==Effect.Upscale && Upscale(p)!=p.Level(e))
                return en?"FSR 1 unavailable. Using standard scaling.":"设备不支持 FSR 1，已用普通缩放。";
            if(e==Effect.Antialias && Anti(p,Upscale(p))!=p.Level(e))
                return en?"The device limits MSAA. A supported level is active.":"设备限制抗锯齿精度，已用支持的档位。";
            if(e==Effect.Target && !p.Enabled(Effect.Adaptive))
                return en?"Enable dynamic resolution first.":"请先开启动态分辨率。";
            if(e==Effect.Scale && (Upscale(p)!=0 || p.Enabled(Effect.Adaptive)))
                return en?"Upscaling or dynamic resolution limits the scene size.":"超分或动态分辨率会限制场景比例。";
            return null;
        }

        internal static void Select(UniversalRenderPipelineAsset asset,int mode)
        {
#if ENABLE_UPSCALER_FRAMEWORK
            asset.upscalerName=mode==1?"FidelityFX Super Resolution 1.0":"Bilinear";
#else
            asset.upscalingFilter=mode==1?UpscalingFilterSelection.FSR:UpscalingFilterSelection.Linear;
#endif
        }
    }
#endif
}
