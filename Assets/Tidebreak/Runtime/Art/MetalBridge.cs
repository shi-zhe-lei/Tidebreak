#if !UNITY_ANDROID || UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tidebreak
{
    /// <summary>Blittable copy of the render event payload. The render thread owns the copy and its Metal references.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct MetalFrame
    {
        public IntPtr source,scaled,previous,depth,motion,middle;
        public int flags,serial;
        public float nearZ,farZ,fovRadians,aspect,deltaSeconds,jitterX,jitterY;
    }

    /// <summary>Only the native Mac player loads this module. Missing exports, unsupported devices and runtime
    /// errors fall back without modifying the saved choices. One failed feature need not disable the other.</summary>
    internal static class MetalBridge
    {
        internal const int Spatial=1,Interpolate=2,Reset=4,Reversed=8,Hdr=16,Temporal=32;
        internal const int Features=Spatial|Interpolate|Temporal;
        static readonly int[] faults=new int[Temporal+1];
        static int failed,sequence;
        internal static int FirstSerial { get; private set; }
        internal static int NewSerial()=>++sequence;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        const string Library="TideMetal";
        [DllImport(Library)] static extern int TBMetalCapabilities();
        [DllImport(Library)] static extern int TBMetalFrameSize();
        [DllImport(Library)] static extern int TBMetalState();
        [DllImport(Library)] static extern int TBMetalFault(int feature);
        [DllImport(Library)] static extern int TBMetalDetails(int feature,[Out] byte[] text,int capacity);
        [DllImport(Library)] static extern void TBMetalRetry(int features,int firstSerial);
        [DllImport(Library)] static extern IntPtr TBMetalGetEvent();
        [DllImport(Library)] static extern IntPtr TBMetalPrepare(ref MetalFrame request);
        [DllImport(Library)] static extern void TBMetalDiscard(IntPtr request);
        static IntPtr callback;
        static int caps=-1;

        // Keep in sync with the public Fault IDs in TideMetal.mm.
        static string NativeReason(int code)=>code switch
        {
            1=>"no Metal device",2=>"no command buffer",3=>"frame payload",
            4=>"frame parameters",5=>"input colour",6=>"output colour",
            7=>"previous colour",8=>"depth texture",9=>"motion texture",
            10=>"descriptor configuration",11=>"effect creation",12=>"input staging texture",
            13=>"output staging texture",14=>"input copy",15=>"output copy",16=>"resource binding",
            17=>"MetalFX encode",18=>"render callback exception",19=>"texture device mismatch",
            _=>"native"
        };

        static int Probe()
        {
            if(caps>=0) return caps;
            caps=0;
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
                !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)) return 0;
            try
            {
                if(TBMetalFrameSize()!=Marshal.SizeOf<MetalFrame>()) return 0;
                // Older plug-ins have no stage reporting or texture compatibility copies.
                // Check the new ABI before allowing any render events.
                _=TBMetalFault(Spatial);
                callback=TBMetalGetEvent();
                if(callback!=IntPtr.Zero) caps=TBMetalCapabilities() & Features;
                if(!SystemInfo.supportsMotionVectors ||
                    !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGHalf) ||
                    !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat)) caps&=~(Interpolate|Temporal);
                Debug.Log($"TIDEBREAK_METALFX spatial={(caps&1)!=0} temporal={(caps&Temporal)!=0} interpolation={(caps&2)!=0}");
            }
            catch(Exception e) when(e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
            {
                caps=0;
                Debug.LogWarning($"TIDEBREAK_METALFX unavailable ({e.GetType().Name})");
            }
            return caps;
        }
#endif

        internal static int State
        {
            get
            {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
                if(caps>0)
                {
                    int state=TBMetalState();
                    int fresh=(state>>8) & Features & ~failed;
                    // Poll from Unity's main thread. Never log or touch Unity objects from a render callback.
                    for(int bit=1;bit<=fresh;bit<<=1)
                        if((fresh&bit)!=0)
                        {
                            int code=TBMetalFault(bit);
                            Remember(bit,code,NativeReason(code));
                        }
                    return state;
                }
#endif
                return 0;
            }
        }

        internal static int Capabilities
        {
            get
            {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
                return Probe() & ~(failed | (State>>8));
#else
                return 0;
#endif
            }
        }

        internal static bool Faulted(int feature)=>((failed | (State>>8)) & feature)!=0;

        /// <summary>Return the first failure for one feature until the user explicitly retries it.</summary>
        internal static int FaultCode(int feature)
        {
            if(feature is not (Spatial or Interpolate or Temporal)) return 0;
            return Faulted(feature)?faults[feature]:0;
        }

        /// <summary>Build a local report only on request. No log-file access, user names or device identifiers.</summary>
        internal static string Report(int feature,Preferences p)
        {
            int code=FaultCode(feature);
            if(code==0) return null;
            string mode=feature==Temporal?"Temporal":feature==Spatial?"Spatial":"Interpolation";
            string summary=$"TIDEBREAK {Application.version} MetalFX {mode} M{code:00}\n"+
                $"{SystemInfo.operatingSystem} / {SystemInfo.graphicsDeviceName} / {SystemInfo.graphicsDeviceType}\n"+
                $"{Screen.width}x{Screen.height} upscale={p.Level(Effect.Upscale)} aa={p.Level(Effect.Antialias)} "+
                $"frameGen={p.Enabled(Effect.FrameGeneration)} quality={p.Quality} scale={p.Level(Effect.Scale)}";
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if(caps>0 && code<50)
            {
                var bytes=new byte[2_048];
                try
                {
                    int length=TBMetalDetails(feature,bytes,bytes.Length);
                    if(length>0 && length<bytes.Length)
                        summary+="\n"+System.Text.Encoding.ASCII.GetString(bytes,0,length);
                }
                catch(EntryPointNotFoundException) { return summary; }
            }
#endif
            return summary;
        }

        static void Remember(int feature,int code,string reason)
        {
            failed|=feature;
            faults[feature]=code;
            Debug.LogWarning($"TIDEBREAK_METALFX feature={feature} code={code} reason={reason}");
        }

        internal static void Fail(int features,int code,string reason)
        {
            // The native prepare call may have reported a more precise stage first.
            int fresh=features & Features & ~((State>>8)|failed);
            for(int bit=1;bit<=fresh;bit<<=1)
                if((fresh&bit)!=0) Remember(bit,code,reason);
        }

        /// <summary>Explicit user action only. A new presentation must start after any queued old events.</summary>
        internal static void Retry(int features)
        {
            int retry=features & Features & ((State>>8)|failed);
            if(retry==0) return;
            int first=sequence+1;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if(caps>0)
            {
                try { TBMetalRetry(retry,first); }
                catch(EntryPointNotFoundException)
                {
                    caps=0;
                    Debug.LogWarning("TIDEBREAK_METALFX missing retry entry point, disabling incompatible plug-in");
                    return;
                }
            }
#endif
            FirstSerial=first;
            failed&=~retry;
            for(int bit=1;bit<=retry;bit<<=1)
                if((retry&bit)!=0) faults[bit]=0;
        }

        /// <summary>Enqueue behind the camera draws. Never commit Unity's Metal command buffer ourselves.</summary>
        internal static bool Encode(CommandBuffer cmd,ref MetalFrame frame)
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            var ptr=TBMetalPrepare(ref frame);
            if(ptr==IntPtr.Zero) return false;
            bool queued=false;
            try
            {
                cmd.IssuePluginEventAndData(callback,1,ptr);
                queued=true;
                return true;
            }
            catch(Exception e) when(e is UnityException or ArgumentException or InvalidOperationException)
            {
                Fail(frame.flags,62,"IssuePluginEventAndData "+e.Message);
                return false;
            }
            finally { if(!queued) TBMetalDiscard(ptr); }
#else
            return false;
#endif
        }

        internal static void Release()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if(callback==IntPtr.Zero) return;
            var cmd=CommandBufferPool.Get("Tide / release MetalFX");
            try
            {
                cmd.IssuePluginEventAndData(callback,0,IntPtr.Zero);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally { CommandBufferPool.Release(cmd); }
#endif
        }
    }
}
#endif
