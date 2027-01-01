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
        readonly Volume grade;
        readonly Bloom bloom;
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
            if(mirror.enabled) mirror.Render();
        }
        public int MirrorWidth=>target ? target.width : 0;
        public float RenderScale=>pipeline.renderScale;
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
            data.renderShadows=false;data.allowHDROutput=true;
            data.requiresDepthTexture=false; data.requiresColorTexture=false;
            pipeline=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            originalScale=pipeline.renderScale;
            originalMsaa=pipeline.msaaSampleCount;
            var sub=new GameObject("Planar reflection");
            sub.transform.SetParent(camera.transform.parent,false);
            mirror=sub.AddComponent<Camera>();
            mirror.enabled=false; mirror.depth=camera.depth-5;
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
            surface=Attach(sub.transform.parent,OceanGrid(),sea,Water);
            grade=new GameObject("Sunlight").AddComponent<Volume>();
            grade.transform.SetParent(sub.transform.parent,false);
            grade.isGlobal=true; grade.priority=50;
            bloom=grade.profile.Add<Bloom>(); bloom.threshold.Override(1.16f);
            bloom.scatter.Override(.53f); bloom.highQualityFiltering.Override(false);
            bloom.tint.Override(new Color(1,.951f,.875f)); bloom.clamp.Override(6);
            tone=grade.profile.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.None); tone.detectPaperWhite.Override(true);
            tone.detectBrightnessLimits.Override(true);
            Shader.SetGlobalTexture("_BreakNoise",Resources.Load<Texture2D>("Roughness"));
        }

        /// <summary>Most vertices sit below the near field. Distant planar facets fade into haze.</summary>
        static Mesh OceanGrid()
        {
            const int half=116,n=2*half+1;
            var vertices=new Vector3[n*n];
            var triangles=new int[(n-1)*(n-1)*6];
            static float Distance(int k)=>k*(.43f+.000000095f*k*k*k*k);
            for(int j=0,index=0;j<n;j++) for(int i=0;i<n;i++)
            {
                int p=j*n+i;
                vertices[p]=V(Distance(i-half),0,Distance(j-half));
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
        public void SetScene(int id)
        {
            scene=id;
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
            pipeline.renderScale=level switch {0=>.7f,1=>.87f,2=>1f,_=>1.15f};
            pipeline.msaaSampleCount=level switch {0=>1,1=>2,_=>4};
            data.renderPostProcessing=PostEffects(level,HdrActive);
            bloom.intensity.Override(level==3 ? .25f : level==2 ? .19f : 0);
        }

        static bool PostEffects(int level,bool hdr)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // WebGL uses the glow already built into each material, with linear upscaling.
            return false;
#else
            return level>=2 || hdr;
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
            return new Vector2Int(Max(64,w),Clamp(RoundToInt(w*(float)height/width),64,1_280));
        }

        void ReleaseMirror()
        {
            mirror.targetTexture=null;
            target.Release(); Object.Destroy(target); target=null;
        }

        /// <summary>Keep the texture while minimized and limit reallocations during continuous window resizing.</summary>
        void UpdateMirror()
        {
            var size=ReflectionSize(camera.pixelWidth,camera.pixelHeight,quality);
            if(size==default)
            {
                if(mirror.enabled) mirror.enabled=false;
                if(quality==0 && target) ReleaseMirror();
                return;
            }
            if(!mirror.enabled) mirror.enabled=true;
            if(target && target.width==size.x && target.height==size.y) return;
            double now=Time.realtimeSinceStartupAsDouble;
            if(target && now<nextMirrorResize) return;
            nextMirrorResize=now+.12;
            if(target) ReleaseMirror();
            target=new RenderTexture(size.x,size.y,16,RenderTextureFormat.Default)
                {name="Sky and coast reflection",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            target.Create(); mirror.targetTexture=target;
            Shader.SetGlobalTexture("_SeaMirror",target);
        }

        /// <summary>Reflect position and view directions without reversing back-face culling or global render state.</summary>
        public void Frame(float t,Transform craft,float altitude,float speed,float power,Vector2 current=default,bool moored=false)
        {
            UpdateMirror();
            var lens=camera.transform;
            var eye=lens.position;
            surface.transform.position=V(Round(eye.x/4)*4,0,Round(eye.z/4)*4);
            if(mirror.enabled)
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
            // A PNG capture target is SDR even if the desktop swap chain runs in HDR.
            bool active=camera.targetTexture==null && HdrActive;
            var desired=active?TonemappingMode.Neutral:TonemappingMode.None;
            if(tone.mode.value!=desired) tone.mode.Override(desired);
            if(active) MapDisplay();
            data.renderPostProcessing=PostEffects(quality,active);
        }

        public void Dispose()
        {
            pipeline.renderScale=originalScale; pipeline.msaaSampleCount=originalMsaa;
            if(target) ReleaseMirror();
            if(dome) Object.Destroy(dome.GetComponent<MeshFilter>().sharedMesh);
            if(surface) Object.Destroy(surface.GetComponent<MeshFilter>().sharedMesh);
            if(grade) Object.Destroy(grade.profile);
            Object.Destroy(sea); Object.Destroy(sky);
        }
    }
}
