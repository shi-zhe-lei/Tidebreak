using UnityEngine;

namespace Tidebreak
{
    /// <summary>Choose by usable physical size, not the number of pixels rendered by the GPU.</summary>
    internal static class TouchMetrics
    {
        static int width,height,device;
#if UNITY_STANDALONE && !UNITY_EDITOR
        // Assigned only by the desktop capture harness. Never changes the platform or rendering preset.
        internal static int CaptureLayout;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int TideTouchClass();
#endif
        internal static bool Mobile=>Device!=0;
        internal static bool Tablet=>Device==2;

        // Android reports density rather than panel DPI when the physical size is unavailable.
        internal static bool Large(int w,int h,float dpi,int densityDpi=0)
        {
            int shortEdge=Mathf.Min(w,h);
            float density=densityDpi>0?densityDpi:dpi;
            if(density>=72 && density<=1_000) return shortEdge*160f>=600*density;
            return shortEdge>0 && Mathf.Max(w,h)<shortEdge*1.67f;
        }

        static int Device
        {
            get
            {
#if UNITY_STANDALONE && !UNITY_EDITOR
                if(CaptureLayout!=0) return CaptureLayout;
#endif
                if(width==Screen.width && height==Screen.height) return device;
                width=Screen.width;height=Screen.height;
#if UNITY_ANDROID && !UNITY_EDITOR
                int density=0;
                try
                {
                    using var resources=UnityEngine.Android.AndroidApplication.currentContext.Call<AndroidJavaObject>("getResources");
                    using var metrics=resources.Call<AndroidJavaObject>("getDisplayMetrics");
                    density=metrics.Get<int>("densityDpi");
                }
                catch(AndroidJavaException e) { Debug.LogWarning("Touch layout using screen DPI: "+e.Message); }
                device=Large(width,height,Screen.dpi,density)?2:1;
#elif UNITY_WEBGL && !UNITY_EDITOR
                device=TideTouchClass();
#else
                device=0;
#endif
                return device;
            }
        }
    }
}
