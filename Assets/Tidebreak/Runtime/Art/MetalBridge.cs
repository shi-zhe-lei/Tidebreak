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
        static int failed;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        const string Library="TideMetal";
        [DllImport(Library)] static extern int TBMetalCapabilities();
        [DllImport(Library)] static extern int TBMetalFrameSize();
        [DllImport(Library)] static extern int TBMetalState();
        [DllImport(Library)] static extern IntPtr TBMetalGetEvent();
        [DllImport(Library)] static extern IntPtr TBMetalPrepare(ref MetalFrame request);
        [DllImport(Library)] static extern void TBMetalDiscard(IntPtr request);
        static IntPtr callback;
        static int caps=-1;

        static int Probe()
        {
            if(caps>=0) return caps;
            caps=0;
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Metal ||
                !SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.ARGBHalf)) return 0;
            try
            {
                if(TBMetalFrameSize()!=Marshal.SizeOf<MetalFrame>()) return 0;
                callback=TBMetalGetEvent();
                if(callback!=IntPtr.Zero) caps=TBMetalCapabilities() & Features;
                if(!SystemInfo.supportsMotionVectors ||
                    !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGHalf) ||
                    !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat) ||
                    !SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.RGHalf) ||
                    !SystemInfo.SupportsRandomWriteOnRenderTextureFormat(RenderTextureFormat.RFloat)) caps&=~(Interpolate|Temporal);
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
                if(caps>0) return TBMetalState();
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

        internal static void Fail(int features)
        {
            failed|=features & Features;
            Debug.LogWarning($"TIDEBREAK_METALFX render input unavailable, disabling features {features&Features}");
        }

        /// <summary>Enqueue behind the camera draws. Never commit Unity's Metal command buffer ourselves.</summary>
        internal static bool Encode(CommandBuffer cmd,ref MetalFrame frame)
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            var ptr=TBMetalPrepare(ref frame);
            if(ptr==IntPtr.Zero) return false;
            try { cmd.IssuePluginEventAndData(callback,1,ptr); }
            catch { TBMetalDiscard(ptr);throw; }
            return true;
#else
            return false;
#endif
        }

        internal static void Release()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if(callback==IntPtr.Zero) return;
            var cmd=CommandBufferPool.Get("Tide / release MetalFX");
            cmd.IssuePluginEventAndData(callback,0,IntPtr.Zero);
            Graphics.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
#endif
        }
    }
}
