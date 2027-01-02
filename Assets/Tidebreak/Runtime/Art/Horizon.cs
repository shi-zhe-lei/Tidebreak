using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Tidebreak
{
    /// <summary>One unlit sky, a camera-relative water grid and a mirrored render of the actual world.</summary>
    internal sealed class Horizon : IDisposable
    {
        const int Water=4;
        readonly Camera camera, mirror;
        readonly Preferences options;
        readonly Material sea=Material("Sea"), sky=Material("Sky");
        readonly MeshRenderer dome,surface;
        readonly MeshFilter waterFilter;
        Mesh fineGrid,lightGrid;
        readonly Volume grade;
        readonly CameraFinish finish;
        readonly SeaEffects seaEffects=new();
        Shoreline banks;
        Texture2D footprint;
        internal bool HasShoreField=>footprint!=null;
        static readonly int ShoreField=Shader.PropertyToID("_ShoreField"),ShoreUV=Shader.PropertyToID("_ShoreUV");
        readonly ScreenPass optics=new();
        readonly Atmosphere atmosphere;
        readonly HarbourProbe probe;
        InstrumentsPass hud;
#if UNITY_ANDROID && !UNITY_EDITOR
        const bool Presenting=false;
        bool generate;
        public float BaseFps=>0;
        public bool FrameGenerationActive=>false;
        public bool FrameGenerationPending=>false;
        internal void MotionContext(int page,bool moving) { }
#else
        bool Presenting=>presentation!=null;
        MetalPresentation presentation;
        int motionPage,retrySerial;
        bool generate,inMotion;
        public float BaseFps=>presentation?.BaseFps??0;
        public bool FrameGenerationActive=>presentation is {HasPair:true} &&
            (MetalBridge.State & MetalBridge.Interpolate)!=0;
        public bool FrameGenerationPending=>generate && !FrameGenerationActive;

        internal void MotionContext(int page,bool moving)
        {
            motionPage=page;
            inMotion=moving;
        }
#endif
        int aa,up,mirrorFrame;
        readonly int oldCascade,oldMap;
        readonly float oldSplit,oldBorder,oldDepthBias,oldNormalBias;
        readonly Vector2 oldThirds;
        readonly Vector3 oldQuarters;
        readonly CoastalShadows coastShadows=new();
        internal CoastalShadows StaticShadows=>coastShadows;
        ShadowPlan shadows;
        readonly float oldRange;
#if ENABLE_UPSCALER_FRAMEWORK
        readonly string originalUpscale;
#endif
        public void Bind(Canvas2D canvas)=>hud=new InstrumentsPass(camera,canvas,data);
        static string AntiName(int mode)=>mode switch
        {
            1=>"2x MSAA",2=>"4x MSAA",3=>"8x MSAA",4=>"FXAA",5=>"SMAA",6=>"TAA",7=>"SSAA",_=>"OFF"
        };
#if UNITY_ANDROID && !UNITY_EDITOR
        public string Mode=>up==1?"FSR 1 + "+AntiName(aa):AntiName(aa);
#else
        public string Mode=>up switch {1=>"FSR 1",2=>"STP",3=>"FSR 2",4=>"DLSS",5=>"DLAA",
            6=>presentation!=null && (MetalBridge.State & MetalBridge.Spatial)!=0?"MFX S + "+AntiName(aa):"--",
            7=>presentation!=null && (MetalBridge.State & MetalBridge.Temporal)!=0?
                $"MFX T {presentation.OutputScale(Screen.width)*100:F0}%":"--",
            _=>AntiName(aa)};
#endif
        readonly Light sun;
        ResolutionBudget budget;
        int mirrorLevel,viewWidth,viewHeight;
        bool adaptive,preview,drawMirror;
        Vector4 weather;
        static readonly int WeatherId=Shader.PropertyToID("_Weather"),
            LightingId=Shader.PropertyToID("_Lighting"),ReflectionId=Shader.PropertyToID("_TideMirror");
        readonly Tonemapping tone;
        readonly UniversalAdditionalCameraData data;
        RenderTexture target;
        int quality,scene;
        double nextMirrorResize;
        readonly UniversalRenderPipelineAsset pipeline;
        readonly int originalMsaa;
        readonly float originalScale;
        public void CaptureReflection()
        {
            if(drawMirror) mirror.Render();
        }
        public int MirrorWidth=>target ? target.width : 0;
        public float RenderScale=>
#if !UNITY_ANDROID || UNITY_EDITOR
            presentation?.SceneScale(Screen.width)??
#endif
            (hud!=null && hud.Scale>0 && options.Enabled(Effect.NativeHud)?hud.Scale:pipeline.renderScale);
        internal float RenderHeight=>camera.pixelHeight*(Presenting?1:RenderScale);
        internal bool OutputHdr=>(Presenting || camera.targetTexture==null) && HdrActive;
        public float CullDepth {get; private set;}
        public bool HdrInternal=>camera.allowHDR && pipeline.supportsHDR &&
            (SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ||
             SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float));

        public Horizon(Camera lens,Preferences preferences)
        {
            options=preferences;
            camera=lens; camera.nearClipPlane=.13f; camera.farClipPlane=2_400;
            camera.allowHDR=true; camera.allowMSAA=true;
            camera.useOcclusionCulling=false; camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.3f,.59f,.85f);
            data=camera.GetUniversalAdditionalCameraData();
            data.renderShadows=false;data.allowHDROutput=!Preferences.Android;
            data.requiresDepthTexture=false; data.requiresColorTexture=false;
            sun=new GameObject("Course key").AddComponent<Light>();
            sun.transform.SetParent(camera.transform.parent,false);
            sun.type=LightType.Directional;
            sun.cullingMask=1;
            sun.shadows=LightShadows.Hard;
            sun.shadowStrength=.80f;
            sun.enabled=false;
            pipeline=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            originalScale=pipeline.renderScale;
            originalMsaa=pipeline.msaaSampleCount;
            oldMap=pipeline.mainLightShadowmapResolution;oldRange=pipeline.shadowDistance;
            oldCascade=pipeline.shadowCascadeCount;
            oldSplit=pipeline.cascade2Split;oldThirds=pipeline.cascade3Split;oldQuarters=pipeline.cascade4Split;
            oldBorder=pipeline.cascadeBorder;oldDepthBias=pipeline.shadowDepthBias;oldNormalBias=pipeline.shadowNormalBias;
#if ENABLE_UPSCALER_FRAMEWORK
            originalUpscale=pipeline.upscalerName;
#endif
            atmosphere=new Atmosphere(camera.transform.parent);
            probe=new HarbourProbe(camera);
            var sub=new GameObject("Planar reflection");
            sub.transform.SetParent(camera.transform.parent,false);
            mirror=sub.AddComponent<Camera>();
#if UNITY_EDITOR
            if(!Application.isPlaying) mirror.scene=camera.scene;
#endif
            mirror.enabled=false; mirror.depth=camera.depth-5;
            mirror.cameraType=CameraType.Reflection;
            mirror.useOcclusionCulling=false; mirror.allowMSAA=false; mirror.allowHDR=false;
            mirror.nearClipPlane=.15f; mirror.farClipPlane=2_300;
            mirror.clearFlags=CameraClearFlags.SolidColor; mirror.backgroundColor=camera.backgroundColor;
            mirror.cullingMask=1<<0;
            var reflectionData=mirror.GetUniversalAdditionalCameraData();
            reflectionData.renderPostProcessing=false; reflectionData.renderShadows=false;
            reflectionData.allowHDROutput=false;
            reflectionData.requiresColorTexture=false; reflectionData.requiresDepthTexture=false;
            var g=new Geo();
            g.Box(Vector3.zero,Vector3.one*2,Ink(0xffffff));
            dome=Attach(sub.transform.parent,g.Finish("Sky",false),sky);
            dome.GetComponent<MeshFilter>().sharedMesh.bounds=new Bounds(Vector3.zero,Vector3.one*20_000);
            surface=Attach(sub.transform.parent,Grid(preferences.Quality),sea,Water);
            waterFilter=surface.GetComponent<MeshFilter>();
            grade=new GameObject("Sunlight").AddComponent<Volume>();
            grade.transform.SetParent(sub.transform.parent,false);
            grade.isGlobal=true; grade.priority=50;
            finish=new CameraFinish(grade.profile);
            tone=grade.profile.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.None); tone.detectPaperWhite.Override(true);
            tone.detectBrightnessLimits.Override(true);
            Shader.SetGlobalTexture("_BreakNoise",Resources.Load<Texture2D>("Roughness"));
        }

        /// <summary>Most vertices sit below the near field. Distant planar facets fade into haze.</summary>
        Mesh Grid(int level)
        {
            bool light=level<=1 || level==2 && (Preferences.Mac || Preferences.Web || Preferences.Android);
            if(light) return lightGrid??=OceanGrid(76);
            return fineGrid??=OceanGrid(116);
        }

        // Both meshes cover the same area and sample identical physical waves.
        internal static Mesh OceanGrid(int half)
        {
            int n=2*half+1;
            float spacing=116f/half;
            var vertices=new Vector3[n*n];
            var triangles=new int[(n-1)*(n-1)*6];
            static float Distance(float k)=>k*(.43f+.000000095f*k*k*k*k);
            for(int j=0,index=0;j<n;j++) for(int i=0;i<n;i++)
            {
                int p=j*n+i;
                vertices[p]=V(Distance((i-half)*spacing),0,Distance((j-half)*spacing));
                if(i==n-1||j==n-1) continue;
                triangles[index++]=p; triangles[index++]=p+n; triangles[index++]=p+1;
                triangles[index++]=p+1; triangles[index++]=p+n; triangles[index++]=p+n+1;
            }
            var mesh=new Mesh {name="Sea / near-field grid",vertices=vertices,triangles=triangles};
            mesh.bounds=new Bounds(Vector3.zero,V(4_800,20,4_800));
            return mesh;
        }

        static void ColorKey(string name,int hex)
        {
            Color v=Ink(hex); Shader.SetGlobalVector(name,new Vector4(v.r,v.g,v.b,1));
        }

        /// <summary>Coordinate the reflected sky, water colour, rim light and visibility for the course.</summary>
        public void SetScene(int id,Shoreline bank=null)
        {
            if(banks!=bank)
            {
                coastShadows.Invalidate();
                ReleaseBanks();
                banks=bank;
                UpdateBanks();
            }
            scene=id;
            probe.SetScene(id);
            if(id==0)
            {
                ColorKey("_Horizon",0xb3edf9); ColorKey("_Zenith",0x006ec9);
                ColorKey("_Shade",0x94b8d8); ColorKey("_SunTint",0xffefce);
                ColorKey("_SeaLight",0x04e2d0); ColorKey("_SeaDeep",0x003e77);
                Shader.SetGlobalVector("_SunVector",V(.67f,.49f,.72f).normalized);
            }
            else if(id==1)
            {
                ColorKey("_Horizon",0xffae66); ColorKey("_Zenith",0x582872);
                ColorKey("_Shade",0x885d98); ColorKey("_SunTint",0xffa55b);
                ColorKey("_SeaLight",0xd27582); ColorKey("_SeaDeep",0x221c58);
                Shader.SetGlobalVector("_SunVector",V(.294f,.168f,1).normalized);
            }
            else if(id==2)
            {
                ColorKey("_Horizon",0x688ace); ColorKey("_Zenith",0x04112f);
                ColorKey("_Shade",0x6076b2); ColorKey("_SunTint",0x95e8ff);
                ColorKey("_SeaLight",0x0694ad); ColorKey("_SeaDeep",0x030c31);
                Shader.SetGlobalVector("_SunVector",V(.387f,.311f,1).normalized);
            }
            else if(id==3)
            {
                ColorKey("_Horizon",0xffdeaf); ColorKey("_Zenith",0x3278a1);
                ColorKey("_Shade",0x919eb5); ColorKey("_SunTint",0xffbc6d);
                ColorKey("_SeaLight",0x50bfb5); ColorKey("_SeaDeep",0x144462);
                Shader.SetGlobalVector("_SunVector",V(.16f,.154f,1).normalized);
            }
            else if(id==4)
            {
                ColorKey("_Horizon",0xd7f9e6); ColorKey("_Zenith",0x158cbf);
                ColorKey("_Shade",0x86b3c8); ColorKey("_SunTint",0xfff1b7);
                ColorKey("_SeaLight",0x1df0b3); ColorKey("_SeaDeep",0x05566b);
                Shader.SetGlobalVector("_SunVector",V(-.6f,.66f,.54f).normalized);
            }
            else
            {
                ColorKey("_Horizon",0xa65592); ColorKey("_Zenith",0x060d33);
                ColorKey("_Shade",0x625e9b); ColorKey("_SunTint",0x86aef5);
                ColorKey("_SeaLight",0x455da9); ColorKey("_SeaDeep",0x0b0b33);
                Shader.SetGlobalVector("_SunVector",V(.124f,.296f,1).normalized);
            }
            Vector3 direction=Shader.GetGlobalVector("_SunVector");
            sun.transform.rotation=Quaternion.LookRotation(-direction);
            sun.color=Shader.GetGlobalVector("_SunTint");
        }

        /// <summary>Render quality never changes simulation frequency or visibility of racing objects.</summary>
        public void SetQuality(int level)
        {
            if(quality!=level) nextMirrorResize=0;
            quality=level;
            // Ocean, sky and instruments cover the full frustum. Cull distant coastal batches behind the fog.
            var limits=new float[32];
            limits[0]=CullDepth=level switch {0=>540,1=>690,2=>840,_=>1_060};
            // URP uses the planar layer limits. The spherical switch only applies to the built-in pipeline.
            camera.layerCullDistances=limits;
            limits[0]*=.77f;
            mirror.layerCullDistances=limits;
            preview=false;
            waterFilter.sharedMesh=Grid(level);
            int next=GraphicsSupport.Upscale(options);
#if !UNITY_ANDROID || UNITY_EDITOR
            // A grading or effects change need not tear down the temporal scaler, its render
            // targets and motion history. RenderScene checks the new size before the next draw.
            if(presentation!=null && presentation.Temporal && next==7 && presentation.OwnsTarget &&
               presentation.Ready && retrySerial==MetalBridge.FirstSerial)
                presentation.ResetHistory();
            else StopPresentation();
            retrySerial=MetalBridge.FirstSerial;
#endif
            up=next;
            generate=GraphicsSupport.Generate(options);
            aa=GraphicsSupport.Anti(options,up);
            GraphicsSupport.Select(pipeline,up);
            pipeline.msaaSampleCount=aa>=1 && aa<=3?1<<aa:1;
            data.antialiasing=aa switch {4=>AntialiasingMode.FastApproximateAntialiasing,
                5=>AntialiasingMode.SubpixelMorphologicalAntiAliasing,
                6=>AntialiasingMode.TemporalAntiAliasing,_=>AntialiasingMode.None};
            adaptive=options.Enabled(Effect.Adaptive) && up<3 && aa!=7 && !generate;
            shadows=ShadowPlan.Resolve(options);
            if(shadows.Size==0) coastShadows.Release();
            if(shadows.Map>0)
            {
                pipeline.mainLightShadowmapResolution=shadows.Map;
                pipeline.shadowCascadeCount=shadows.Cascades;
                pipeline.shadowDistance=shadows.Range;
                pipeline.cascade2Split=Min(.30f,28f/shadows.Range);
                pipeline.cascade3Split=new Vector2(Min(.16f,25f/shadows.Range),Min(.46f,86f/shadows.Range));
                pipeline.cascade4Split=ShadowPlan.FourSplits(shadows.Range);
                pipeline.cascadeBorder=shadows.Blend?.135f:.018f;
                pipeline.shadowDepthBias=.16f;
                pipeline.shadowNormalBias=.48f;
            }
            ApplyEffects();
            ResetBudget();
            if(Application.isBatchMode) Debug.Log($"TIDEBREAK_RENDER mode={Mode} aa={aa} up={up} scale={RenderScale:F3} adaptive={adaptive}");
        }

        // Offscreen tests use the same material paths without modifying the project's render assets.
        internal void PreviewQuality(int level,bool reflect=false)
        {
            preview=true;
            quality=level;
            ApplyEffects(reflect);
        }

        void ReleaseBanks()
        {
            if(footprint)
            {
                sea.SetTexture(ShoreField,null);
                sea.SetVector(ShoreUV,Vector4.zero);
                SeaEffects.Release(footprint);
                footprint=null;
            }
        }

        /// <summary>Build one single-channel distance mask per active coast. Low presets use the existing water path.</summary>
        void UpdateBanks()
        {
            if(banks==null || banks.Segments==0 || !options.Enabled(Effect.ShoreFoam) && !options.Enabled(Effect.Transparency))
            {
                ReleaseBanks();
                return;
            }
            if(footprint || !SystemInfo.SupportsTextureFormat(TextureFormat.R8)) return;
            footprint=new Texture2D(banks.Width,banks.Height,TextureFormat.R8,true,true)
                {name="Wet banks",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            footprint.SetPixelData(banks.Raster(),0);
            footprint.Apply(true,true);
            sea.SetVector(ShoreUV,banks.Transform);
            sea.SetTexture(ShoreField,footprint);
        }

        void ApplyEffects(bool reflect=true)
        {
            bool On(Effect e)=>options.Enabled(e);
            float Flag(Effect e)=>On(e)?1:0;
            int detail=(Preferences.Mac || Preferences.Android) && quality==2?1:Clamp(quality,1,3);
            seaEffects.Configure(options,detail);
            UpdateBanks();
            data.requiresDepthTexture=!Preferences.Web && (On(Effect.Transparency) || On(Effect.ShoreFoam) ||
                On(Effect.Refraction) || On(Effect.Occlusion) || On(Effect.Contact) || On(Effect.Indirect) ||
                On(Effect.SSR) || On(Effect.Depth) || !options.LessMotion && (On(Effect.Flare) || On(Effect.Motion)) || aa==6 || up is >=2 and <=5 || up==7 || generate);
            data.requiresColorTexture=!Preferences.Web && (On(Effect.Refraction) || On(Effect.Heat));
            data.renderShadows=sun.enabled=On(Effect.Shadows);
            finish.Configure(options,pipeline.colorGradingLutSize);
            data.renderPostProcessing=PostEffects(HdrActive);
            mirrorLevel=reflect?options.Level(Effect.Reflection):0;
            mirrorFrame=0;
            if(mirrorLevel==0 && target) { mirror.enabled=false;ReleaseMirror(); }
            Shader.SetGlobalVector(LightingId,new Vector4(Flag(Effect.Light),options.Level(Effect.Finish),
                Flag(Effect.Shadows),Preferences.Web?Flag(Effect.Bloom):0));
            Shader.SetGlobalVector("_TideShadow",new Vector4(options.Level(Effect.Soft),
                1f/Max(1,pipeline.mainLightShadowmapResolution),shadows.Cascades,shadows.Blend?1:0));
            weather=new Vector4(Flag(Effect.Weather)*detail,1,Flag(Effect.Sky),0);
        }

        void ResetBudget()
        {
            viewWidth=camera.pixelWidth;viewHeight=camera.pixelHeight;
            budget.Reset(GraphicsSupport.Scale(options,viewWidth,viewHeight,up,aa,adaptive),viewWidth,viewHeight);
            pipeline.renderScale=Presenting?1:budget.Scale;
        }

        /// <summary>Draw only the native overlay. No water, mirror camera, temporal history or screen effects.</summary>
        internal void MobileDisplay(bool idle)
        {
            if(!idle)
            {
                hud?.Enable(false,Vector2.zero);
                SetQuality(options.Quality);
                return;
            }
            StopPresentation();
            optics.Detach();
            drawMirror=mirror.enabled=false;
            if(target) ReleaseMirror();
            ReleaseBanks();
            data.requiresColorTexture=data.requiresDepthTexture=false;
            coastShadows.Release();
            data.renderPostProcessing=data.renderShadows=sun.enabled=false;
            data.antialiasing=AntialiasingMode.None;
            GraphicsSupport.Select(pipeline,0);
            pipeline.msaaSampleCount=1;
            pipeline.renderScale=1;
            hud?.Enable(true,OutputHdr?DisplayCurve(options):Vector2.zero);
            camera.cullingMask=0;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void StopPresentation() { }
        static bool RenderScene(float clock)=>true;
#else
        void StopPresentation()
        {
            if(presentation==null) return;
            hud?.Redirect(null);
            presentation.Dispose();
            presentation=null;
            MetalBridge.Release();
        }

        // Only the game view is redirected. Test captures retain ownership of their own target.
        bool RenderScene(float clock)
        {
            if(preview || !Application.isPlaying) return true;
            if(retrySerial!=MetalBridge.FirstSerial || (up>=6 && GraphicsSupport.Upscale(options)!=up) ||
                generate!=GraphicsSupport.Generate(options)) SetQuality(quality);
            bool spatial=up==6,temporal=up==7;
            bool pair=generate && inMotion && Application.isFocused;
            if(!spatial && !temporal && !pair && presentation==null) return true;
            bool external=camera.targetTexture && !(presentation?.OwnsTarget??false);
            int w=Screen.width,h=Screen.height;
            if(external || !spatial && !temporal && !pair || w<8 || h<8)
            {
                if(presentation!=null) { StopPresentation();ResetBudget(); }
                return true;
            }
            if(temporal)
            {
                var output=ResolutionBudget.TemporalOutput(w,h,quality,options.Level(Effect.Scale));
                w=output.x;
                h=output.y;
            }
            if(presentation==null || !presentation.Matches(w,h,spatial,pair,temporal))
            {
                StopPresentation();
                pipeline.renderScale=1;
                presentation=new MetalPresentation(camera,w,h,spatial,pair,MetalBridge.Encode,temporal,aa);
                if(!presentation.Ready)
                {
                    presentation.ReportFailure();
                    SetQuality(quality);
                    return true;
                }
                hud?.Redirect(presentation.Display);
            }
            hud?.Enable(true,DisplayCurve(options));
            return presentation.Begin(motionPage*100+options.View,clock,HdrActive);
        }

#endif

        void AdjustResolution()
        {
            if(!adaptive || preview || !Application.isPlaying || !Application.isFocused || camera.targetTexture) return;
            if(camera.pixelWidth<2 || camera.pixelHeight<2) return;
            if(viewWidth!=camera.pixelWidth || viewHeight!=camera.pixelHeight) ResetBudget();
            else if(budget.Observe(Time.unscaledDeltaTime,options.FrameCap,options.BudgetGoal())) pipeline.renderScale=budget.Scale;
        }

        bool PostEffects(bool hdr)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // WebGL uses the glow already built into each material, with linear upscaling.
            return false;
#else
            return finish.Active || hdr || options.Enabled(Effect.Tone) || (aa>=4 && aa<=6) || up!=0;
#endif
        }

        public static bool HdrAvailable
        {
            get {
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
                return HDROutputSettings.main.available;
#else
                return false;
#endif
            }
        }

        public static bool HdrActive
        {
            get {
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
                return HDROutputSettings.main.active;
#else
                return false;
#endif
            }
        }

        public static void RequestHdr(bool enabled)
        {
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
            var hdr=HDROutputSettings.main;
            if((hdr.available||hdr.active) && enabled!=hdr.active) hdr.RequestHDRModeChange(enabled);
#endif
        }

        /// <summary>Some notebook panels report a peak below paper white. Keep a valid, adjustable highlight range.</summary>
        internal static Vector2 Calibration(float peak,float white,Preferences p)
        {
            float reference=p.White>0?Preferences.Whites[p.White]:white>0 && white<=400?white:160;
            float top=p.Peak>0?Preferences.Peaks[p.Peak]:
                peak>reference && peak<=5_000?peak:Max(400,reference*2);
            return new Vector2(top,Min(reference,top*.85f));
        }

        /// <summary>Effective tonemapper settings, in nits. Query display luminance only while output is active.</summary>
        public static Vector2 DisplayCurve(Preferences p)
        {
            if(!HdrActive) return Vector2.zero;
            var hdr=HDROutputSettings.main;
            return Calibration(hdr.maxToneMapLuminance,hdr.paperWhiteNits,p);
        }

        void MapDisplay()
        {
            var curve=DisplayCurve(options);
            if(curve.x<=0) return;
            float black=HDROutputSettings.main.minToneMapLuminance;
            tone.detectPaperWhite.Override(false);
            tone.detectBrightnessLimits.Override(false);
            tone.minNits.Override(black>=0 && black<5?black:.005f);
            tone.paperWhite.Override(curve.y);
            tone.maxNits.Override(curve.x);
        }

        /// <summary>Use the actual camera viewport, including offscreen captures. A minimized viewport has no target size.</summary>
        internal static Vector2Int ReflectionSize(int width,int height,int level)
        {
            if(level<=0 || width<2 || height<2) return default;
            int w=Min(level switch {1=>480,2=>832,_=>1_280},width);
            if(Preferences.Android) w=Min(w,level switch {1=>352,2=>576,_=>832});
            return new Vector2Int(Max(64,w),Clamp(RoundToInt(w*(float)height/width),64,1_280));
        }

        void ReleaseMirror()
        {
            mirror.targetTexture=null;
            target.Release();
            if(Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
            target=null;
        }

        /// <summary>Keep the texture while minimized and limit reallocations during continuous window resizing.</summary>
        void UpdateMirror()
        {
            drawMirror=false;
            var size=ReflectionSize(camera.pixelWidth,camera.pixelHeight,mirrorLevel);
            if(size==default)
            {
                if(mirror.enabled) mirror.enabled=false;
                if(mirrorLevel==0 && target) ReleaseMirror();
                return;
            }
            drawMirror=mirrorFrame++%(1+options.Level(Effect.Cadence))==0;
            mirror.enabled=drawMirror && !Application.isBatchMode;
            if(target && target.width==size.x && target.height==size.y) return;
            double now=Time.realtimeSinceStartupAsDouble;
            if(target && now<nextMirrorResize) return;
            nextMirrorResize=now+.12;
            if(target) ReleaseMirror();
            target=new RenderTexture(size.x,size.y,16,RenderTextureFormat.Default)
                {name="Sky and coast reflection",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            target.Create(); mirror.targetTexture=target; drawMirror=true;mirror.enabled=!Application.isBatchMode;
            Shader.SetGlobalTexture("_SeaMirror",target);
        }

        /// <summary>Reflect position and view directions without reversing back-face culling or global render state.</summary>
        public void Frame(float t,Transform craft,float altitude,float speed,float power,Vector2 current=default,bool moored=false)
        {
            if(!RenderScene(t))
            {
                drawMirror=mirror.enabled=false;
                return;
            }
            AdjustResolution();
            UpdateMirror();
            weather.y=options.LessMotion?.2f:1;
            Shader.SetGlobalVector(WeatherId,weather);
            Shader.SetGlobalVector(ReflectionId,target?Vector4.one:Vector4.zero);
            var lens=camera.transform;
            var eye=lens.position;
            if(!preview && shadows.Size>0)
                coastShadows.Draw(shadows,banks,Shader.GetGlobalVector("_SunVector"),eye,shadows.Mirror && target,drawMirror);
            surface.transform.position=V(Round(eye.x/4)*4,0,Round(eye.z/4)*4);
            if(drawMirror)
            {
                var pos=eye; pos.y=-eye.y;
                var forward=lens.forward; forward.y=-forward.y;
                var up=-lens.up; up.y=-up.y;
                mirror.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(forward,up));
                mirror.fieldOfView=camera.fieldOfView; mirror.aspect=camera.aspect;
            }
            var boat=craft.position; var dir=craft.forward;
            Shader.SetGlobalVector("_Hull",new Vector4(boat.x,boat.z,dir.x,dir.z));
            Shader.SetGlobalVector("_Stern",new Vector4(altitude,speed,power,quality));
            Shader.SetGlobalVector("_SurfaceTravel",new Vector4(current.x,current.y,0,0));
            Shader.SetGlobalVector("_Motion",new Vector4(t,CourseSpec.SeaState(scene),moored?1:0,scene));
            int Level(Effect e)=>options.Level(e);
            atmosphere.Frame(t,scene,options.LessMotion,moored,Level(Effect.Weather)-1,Level(Effect.Clouds),
                Level(Effect.Beams),Level(Effect.Fog),Level(Effect.Scattering),Level(Effect.CloudShadow),
                Level(Effect.Rain),options.Enabled(Effect.Lightning));
            seaEffects.Frame(t,scene,moored);
            probe.Frame(Level(Effect.Probe),t,boat);
            optics.Frame(camera,options,t,altitude,speed,power,moored);
            // A PNG capture target is SDR even if the desktop swap chain runs in HDR.
            bool active=OutputHdr;
            hud?.Enable(Presenting || options.Enabled(Effect.NativeHud),active?DisplayCurve(options):Vector2.zero);
            var desired=Level(Effect.Tone)==2?TonemappingMode.ACES:
                active || options.Enabled(Effect.Tone)?TonemappingMode.Neutral:TonemappingMode.None;
            if(tone.mode.value!=desired) tone.mode.Override(desired);
            if(active) MapDisplay();
            data.renderPostProcessing=PostEffects(active);
        }

        internal void ReleaseEffects()
        {
            StopPresentation();
            coastShadows.Dispose();
            ReleaseBanks();banks=null;
            probe.Dispose();atmosphere.Dispose();seaEffects.Dispose();
            finish.Dispose();hud?.Dispose();optics.Dispose();
        }

        public void Dispose()
        {
            ReleaseEffects();
            pipeline.mainLightShadowmapResolution=oldMap;pipeline.shadowDistance=oldRange;
            pipeline.shadowCascadeCount=oldCascade;
            pipeline.cascade2Split=oldSplit;pipeline.cascade3Split=oldThirds;pipeline.cascade4Split=oldQuarters;
            pipeline.cascadeBorder=oldBorder;pipeline.shadowDepthBias=oldDepthBias;pipeline.shadowNormalBias=oldNormalBias;
#if ENABLE_UPSCALER_FRAMEWORK
            pipeline.upscalerName=originalUpscale;
#endif
            pipeline.renderScale=originalScale; pipeline.msaaSampleCount=originalMsaa;
            if(target) ReleaseMirror();
            if(dome) Object.Destroy(dome.GetComponent<MeshFilter>().sharedMesh);
            if(fineGrid) Object.Destroy(fineGrid);
            if(lightGrid) Object.Destroy(lightGrid);
            if(grade) Object.Destroy(grade.profile);
            Object.Destroy(sea); Object.Destroy(sky);
            if(sun) Object.Destroy(sun.gameObject);
        }
    }
}
