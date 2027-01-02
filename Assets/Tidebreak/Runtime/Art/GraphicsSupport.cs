#if !UNITY_ANDROID || UNITY_EDITOR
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
        static int? samples,metalSamples;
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

        static int HalfSamples()
        {
            if(metalSamples.HasValue) return metalSamples.Value;
            var desc=new RenderTextureDescriptor(320,200,RenderTextureFormat.ARGBHalf,24){msaaSamples=8};
            metalSamples=Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc));
            return metalSamples.Value;
        }

        static bool Available(int mode)
        {
            if(mode==0) return true;
            if(mode==7) return (MetalBridge.Capabilities & MetalBridge.Temporal)!=0;
            if(mode==6) return (MetalBridge.Capabilities & MetalBridge.Spatial)!=0;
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

        // Keep the user's choice if they switch to a temporal scaler or lower the frame cap.
        internal static bool CanInterpolate(int selector,int cap,int caps)=>
            (selector==0 || selector==6) && cap>=60 && (caps & MetalBridge.Interpolate)!=0;

        internal static bool Generate(Preferences p)=>p.Enabled(Effect.FrameGeneration) &&
            CanInterpolate(p.Level(Effect.Upscale),p.FrameCap,MetalBridge.Capabilities);

        internal static int Anti(Preferences p,int up)
        {
            if(up is 2 or 3 or 4 or 5 or 7) return 0;
            if(Preferences.Web && p.Level(Effect.Antialias) is 4 or 5 or 6) return 0;
            int aa=p.Level(Effect.Antialias);
            if(aa==6 && (!SystemInfo.supportsMotionVectors || Preferences.Web)) return 4;
            if(aa>=1 && aa<=3)
            {
                int supported=up==6 || Generate(p)?HalfSamples():Samples();
                if(supported<2) return 0;
                return Min(aa,supported>=8?3:supported>=4?2:1);
            }
            return aa==7 && up!=0 && up!=6?0:aa;
        }

        internal static float Scale(Preferences p,int width,int height,int up,int aa,bool adaptive)
        {
            if(up==5 || up==0 && Generate(p) && aa!=7) return 1;
            if(up==6 && aa==7) return 1;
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

        internal static int SelectedMetal(Preferences p,Effect e)=>e switch
        {
            Effect.Upscale when p.Level(e)==6=>MetalBridge.Spatial,
            Effect.Upscale when p.Level(e)==7=>MetalBridge.Temporal,
            Effect.FrameGeneration when p.Enabled(e)=>MetalBridge.Interpolate,
            _=>0
        };

        // Only an explicit selection should clear its own fault. Reapplying an unrelated
        // quality setting must not start a render / fail / rebuild loop.
        internal static void RetrySelection(Preferences p,Effect changed)
        {
            int feature=SelectedMetal(p,changed);
            if(feature!=0) MetalBridge.Retry(feature);
        }

        // Keep the reason and retry hint short enough for the single status line in both views.
        static string MetalNote(int feature,bool en)
        {
            int code=MetalBridge.FaultCode(feature);
            string reason=code switch
            {
                1 or 19=>en?"GPU unavailable":"图形设备不可用",
                2 or 61 or 62=>en?"GPU submission failed":"画面提交失败",
                3 or 12 or 13=>en?"Allocation failed":"无法分配画面内存",
                4 or 16=>en?"Invalid frame data":"画面参数异常",
                5 or 50 or 51=>en?"Input image unavailable":"输入画面不可用",
                6 or 52 or 54=>en?"Output image unavailable":"输出画面不可用",
                7 or 53=>en?"Previous frame missing":"缺少上一帧",
                8 or 55 or 58=>en?"Depth missing":"缺少深度信息",
                9 or 56 or 59=>en?"Motion data missing":"缺少移动信息",
                10 or 11=>en?"MetalFX setup failed":"系统无法创建效果",
                14 or 15=>en?"Image copy failed":"画面复制失败",
                57 or 60 or 63=>en?"Frame input missing":"画面数据未就绪",
                _=>en?"MetalFX failed":"系统处理画面失败"
            };
            bool frames=feature==MetalBridge.Interpolate;
            if(en) return $"M{code:00}  {reason}. "+(frames?"Real frames. Toggle to retry.":"Standard scaling. Reselect to retry.");
            return $"M{code:00}  {reason}，"+(frames?"仅显示真实帧。重新开启可重试。":"已用普通缩放。重新选择可重试。");
        }

        internal static string Note(Preferences p,Effect e,bool en)
        {
            int up=Upscale(p);
            bool generate=Generate(p);
            if(e==Effect.Upscale && p.Level(e) is 6 or 7 && up==0)
            {
                int feature=p.Level(e)==7?MetalBridge.Temporal:MetalBridge.Spatial;
                if(MetalBridge.Faulted(feature)) return MetalNote(feature,en);
                return en?"MetalFX is unavailable on this device. Using standard scaling.":
                    "这台设备无法使用 MetalFX，已改用普通缩放。";
            }
            if(e==Effect.FrameGeneration)
            {
                if(MetalBridge.Faulted(MetalBridge.Interpolate))
                    return p.Enabled(e)?MetalNote(MetalBridge.Interpolate,en):null;
                if((MetalBridge.Capabilities & MetalBridge.Interpolate)==0)
                    return en?"Frame generation is unavailable here. Only real frames are shown.":
                        "这台设备无法插帧，游戏只显示真实画面。";
                if(p.Level(Effect.Upscale) is not (0 or 6))
                    return en?"Select MetalFX Spatial or turn off upscaling first.":"请先选用 MetalFX 空间或关闭超分辨率。";
                if(p.FrameCap<60)
                    return en?"Requires a frame cap of 60 FPS or higher.":"帧率上限至少要设为 60 FPS。";
                if(generate) return en?"Active in races and moving replays with the window in focus.":
                    "仅在前台比赛和播放回放时插帧，暂停时停用。";
            }
            if(up==7 && e==Effect.Scale)
            {
                if(p.Level(e)==5) return en?"Temporal output stops at 100%. 115% stays saved.":"时域输出最高为 100%，保留原来的 115% 设置。";
                var size=ResolutionBudget.TemporalOutput(Screen.width,Screen.height,p.Quality,p.Level(e));
                string pixels=$"{size.x} × {size.y}";
                return en?$"MetalFX output {pixels}. Choose Auto or 67% for speed.":
                    $"时域输出 {pixels}。帧率低时可选自动或 67%。";
            }
            if(up==7 && e==Effect.Upscale)
                return en?"Temporal handles AA. Lower temporal output for speed.":"时域超分接管抗锯齿。卡顿时可调低时域输出。";
            if((up>=6 || generate) && (e==Effect.NativeHud || e==Effect.Scale))
                return en?"MetalFX fixes the scene size and draws the HUD separately.":
                    "MetalFX 固定场景比例，单独绘制界面。";
            if(up==6 && e==Effect.Antialias && p.Level(e)==7)
                return en?"SSAA draws extra pixels before scaling. Expect a higher GPU cost.":
                    "先超采样，再交给空间超分。显卡负担会增加。";
            if(e==Effect.Upscale && up!=p.Level(e))
                return en?"Device or plug-in unavailable. Using the standard scaler.":"当前设备或插件不支持，已使用普通缩放。";
            if(e==Effect.Antialias && up>=2 && up!=6)
                return en?"Temporal upscaling replaces the AA setting.":"时域超分已接管抗锯齿。";
            if(e==Effect.Antialias && Anti(p,up)!=p.Level(e))
                return en?"This combination needs a lighter AA mode.":"当前组合不支持所选模式，已回退抗锯齿。";
            if((e==Effect.Adaptive || e==Effect.Target) && (up>=3 || generate || Anti(p,up)==7))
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
            if(dlss && mode is 4 or 5)
                dlss.dlssQualityMode=mode==5?UnityEngine.NVIDIA.DLSSQuality.DLAA:
                    UnityEngine.NVIDIA.DLSSQuality.MaximumQuality;
#endif
            asset.upscalerName=Names[mode>=6?0:mode];
#else
            asset.upscalingFilter=mode==2?UpscalingFilterSelection.STP:mode==1?
                UpscalingFilterSelection.FSR:UpscalingFilterSelection.Linear;
#endif
        }
    }
}
#endif
