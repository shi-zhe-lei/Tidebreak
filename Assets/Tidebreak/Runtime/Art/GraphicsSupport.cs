using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>Separate stored preferences from the modes the current camera can execute.</summary>
    internal static class GraphicsSupport
    {
        static readonly string[] Names={"Bilinear","FidelityFX Super Resolution 1.0","Spatial-Temporal Post-Processing",
            "FidelityFX Super Resolution 2","Deep Learning Super Sampling 4","Deep Learning Super Sampling 4"};
        static int? samples;
        #if ENABLE_UPSCALER_FRAMEWORK && UNITY_STANDALONE_WIN
        static bool? nv,amd;
#endif

#if ENABLE_UPSCALER_FRAMEWORK && ENABLE_NVIDIA && UNITY_STANDALONE_WIN
        static DLSSOptions dlss;

        // The pipeline builds its options table once. Register a runtime instance before it does so.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        static void SupplyOptions()
        {
            if(GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset asset) return;
            dlss=asset.GetUpscalerOptions(Names[4]) as DLSSOptions;
            if(dlss) return;
            dlss=ScriptableObject.CreateInstance<DLSSOptions>();
            dlss.hideFlags=HideFlags.DontSave;
            dlss.upscalerName=Names[4];
            asset.upscalerOptions.Add(dlss);
        }
#endif

        internal static int Samples()
        {
            if(samples.HasValue) return samples.Value;
            var desc=new RenderTextureDescriptor(320,200,RenderTextureFormat.DefaultHDR,24){msaaSamples=8};
            int n=SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc);
            samples=Max(1,n);
            return samples.Value;
        }

        static bool Available(int mode)
        {
            if(mode==0) return true;
            if(mode==1) return !Preferences.Web && SystemInfo.graphicsShaderLevel>=45;
            if(Preferences.Web || !SystemInfo.supportsComputeShaders || !SystemInfo.supportsMotionVectors) return false;
            if(mode==2) return SystemInfo.graphicsShaderLevel>=45 && STP.IsSupported();
#if ENABLE_UPSCALER_FRAMEWORK && UNITY_STANDALONE_WIN
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Direct3D12) return false;
#if ENABLE_AMD
            if(mode==3)
            {
                if(!amd.HasValue) amd=UnityEngine.AMD.AMDUnityPlugin.IsLoaded() &&
                    UnityEngine.AMD.GraphicsDevice.CreateGraphicsDevice()!=null;
                return amd.Value;
            }
#endif
#if ENABLE_NVIDIA
            if(mode==4 || mode==5)
            {
                if(!nv.HasValue)
                {
                    nv=false;
                    if(SystemInfo.graphicsDeviceVendorID==0x10de && UnityEngine.NVIDIA.NVUnityPlugin.IsLoaded())
                    {
                        var d=UnityEngine.NVIDIA.GraphicsDevice.CreateGraphicsDevice();
                        nv=d!=null && d.IsFeatureAvailable(UnityEngine.NVIDIA.GraphicsDeviceFeature.DLSS);
                    }
                }
                return nv.Value && (mode!=5 || dlss);
            }
#endif
#endif
            return false;
        }

        internal static int Upscale(Preferences p)
        {
            int mode=p.Level(Effect.Upscale);
            return Available(mode)?mode:0;
        }

        internal static int Anti(Preferences p,int up)
        {
            if(up>=2) return 0;
            if(Preferences.Web && p.Level(Effect.Antialias) is 4 or 5 or 6) return 0;
            int aa=p.Level(Effect.Antialias);
            if(aa==6 && (!SystemInfo.supportsMotionVectors || Preferences.Web)) return 4;
            if(aa>=1 && aa<=3)
            {
                int supported=Samples();
                if(supported<2) return 0;
                return Min(aa,supported>=8?3:supported>=4?2:1);
            }
            return aa==7 && up!=0?0:aa;
        }

        internal static float Scale(Preferences p,int width,int height,int up,int aa,bool adaptive)
        {
            if(up==5) return 1;
            if(up>=3) return 2f/3;
            if(aa==7) return 1.5f;
            float fixedScale=p.Level(Effect.Scale) switch
            {
                1=>1,2=>.67f,3=>.75f,4=>.85f,5=>1.15f,_=>ResolutionBudget.NativeScale(p.Quality)
            };
            if(up>0) fixedScale=Min(.8f,fixedScale);
            if(!adaptive) return fixedScale;
            return Min(fixedScale,ResolutionBudget.Maximum(p.Quality,width,height,true));
        }

        internal static string Note(Preferences p,Effect e,bool en)
        {
            int up=Upscale(p);
            if(e==Effect.Upscale && up!=p.Level(e))
                return en?"Device or plug-in unavailable. Using the standard scaler.":"当前设备或插件不支持，已使用普通缩放。";
            if(e==Effect.Antialias && up>=2)
                return en?"Temporal upscaling replaces the AA setting.":"时域超分已接管抗锯齿。";
            if(e==Effect.Antialias && Anti(p,up)!=p.Level(e))
                return en?"This combination needs a lighter AA mode.":"当前组合不支持所选模式，已回退抗锯齿。";
            if((e==Effect.Adaptive || e==Effect.Target) && (up>=3 || Anti(p,up)==7))
                return en?"This mode fixes the render size. Dynamic resolution is paused.":"当前模式固定渲染尺寸，动态分辨率已暂停。";
            if(e==Effect.Target && !p.Enabled(Effect.Adaptive))
                return en?"Enable dynamic resolution first.":"请先开启动态分辨率。";
            if(e==Effect.Scale && (up>0 || p.Enabled(Effect.Adaptive) || Anti(p,up)==7))
                return en?"Scaling and adaptive limits take priority.":"超分、超采样或动态上限会调整实际比例。";
            return null;
        }

        internal static void Select(UniversalRenderPipelineAsset asset,int mode)
        {
#if ENABLE_UPSCALER_FRAMEWORK
#if ENABLE_NVIDIA && UNITY_STANDALONE_WIN
            if(dlss && mode>=4)
                dlss.dlssQualityMode=mode==5?UnityEngine.NVIDIA.DLSSQuality.DLAA:
                    UnityEngine.NVIDIA.DLSSQuality.MaximumQuality;
#endif
            asset.upscalerName=Names[mode];
#else
            asset.upscalingFilter=mode==2?UpscalingFilterSelection.STP:mode==1?
                UpscalingFilterSelection.FSR:UpscalingFilterSelection.Linear;
#endif
        }
    }
}
