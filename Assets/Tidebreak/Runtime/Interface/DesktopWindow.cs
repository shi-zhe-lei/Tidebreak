#if UNITY_STANDALONE || UNITY_EDITOR
using UnityEngine;

namespace Tidebreak
{
    /// <summary>Keep the last window separate from the pixels requested for borderless presentation.</summary>
    internal sealed class DesktopWindow
    {
        Vector2Int window,correctedFrom,correctedTo;
        double checkAt;

        static bool Valid(Vector2Int size)=>size.x>1 && size.y>1;

        // DisplayInfo is already in pixels. Never combine dimensions from different monitors or apply DPI twice.
        internal static Vector2Int DisplaySize(Vector2Int monitor,Vector2Int fallback)=>
            Valid(monitor)?monitor:Valid(fallback)?fallback:default;

        static Vector2Int Desktop()
        {
            var display=Screen.mainWindowDisplayInfo;
            var size=new Vector2Int(display.width,display.height);
            if(Valid(size)) return size;
            var current=Screen.currentResolution;
            return DisplaySize(size,new Vector2Int(current.width,current.height));
        }

        /// <summary>Keep the original size on the same monitor. Fit a smaller desktop without stretching.</summary>
        internal Vector2Int Restore(Vector2Int desktop)
        {
            var size=Valid(window)?window:new Vector2Int(1_440,900);
            if(!Valid(desktop) || size.x<=desktop.x && size.y<=desktop.y) return size;
            float fit=.9f*Mathf.Min((float)desktop.x/size.x,(float)desktop.y/size.y);
            return new Vector2Int(Mathf.RoundToInt(size.x*fit),Mathf.RoundToInt(size.y*fit));
        }

        /// <summary>Native shortcuts and saved full-screen state can bypass the menu. Inspect only borderless mode.</summary>
        internal bool Due(FullScreenMode mode,Vector2Int pixels,double now)
        {
            if(mode!=FullScreenMode.FullScreenWindow)
            {
                if(mode==FullScreenMode.Windowed && Valid(pixels)) window=pixels;
                checkAt=0;
                correctedFrom=correctedTo=default;
                return false;
            }
            if(!Valid(pixels) || now<checkAt) return false;
            checkAt=now+1;
            return true;
        }

        // A rejected request must not start a resize loop. Re-arm after success or on a different screen size.
        internal bool NeedsCorrection(Vector2Int pixels,Vector2Int desktop)
        {
            if(!Valid(desktop) || !Valid(pixels)) return false;
            if(pixels==desktop)
            {
                correctedFrom=correctedTo=default;
                return false;
            }
            if(pixels==correctedFrom && desktop==correctedTo) return false;
            correctedFrom=pixels;correctedTo=desktop;
            return true;
        }

        /// <summary>Repair a stale saved size or an OS transition, including moving between displays.</summary>
        internal void Observe(double now)
        {
            var pixels=new Vector2Int(Screen.width,Screen.height);
            if(!Due(Screen.fullScreenMode,pixels,now)) return;
            var desktop=Desktop();
            if(NeedsCorrection(pixels,desktop))
                Screen.SetResolution(desktop.x,desktop.y,FullScreenMode.FullScreenWindow);
        }

        /// <summary>Plan the mode and size together. Full-screen output must never inherit the window's pixels.</summary>
        internal (FullScreenMode mode,Vector2Int size) Plan(bool full,Vector2Int pixels,Vector2Int desktop,double now)
        {
            // A mode change is applied at the end of a frame. Give the window manager time to settle.
            checkAt=now+.25;
            correctedFrom=correctedTo=default;
            if(full) return (FullScreenMode.Windowed,Restore(desktop));
            if(Valid(pixels)) window=pixels;
            return (FullScreenMode.FullScreenWindow,desktop);
        }

        /// <summary>F11, the home icon and the display menu all use the monitor containing the game window.</summary>
        internal void Toggle(double now)
        {
            var target=Plan(Screen.fullScreen,new Vector2Int(Screen.width,Screen.height),Desktop(),now);
            if(Valid(target.size)) Screen.SetResolution(target.size.x,target.size.y,target.mode);
            else Screen.fullScreenMode=target.mode;
        }
    }
}
#endif
