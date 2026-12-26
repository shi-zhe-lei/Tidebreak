#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Tidebreak
{
    /// <summary>Read the Windows output belonging to the game window, including on hybrid-GPU laptops.</summary>
    internal static class WindowsDisplay
    {
        public enum Mode { Unknown, Unsupported, Off, Limited, Hdr }
        internal readonly struct State
        {
            public readonly Mode Output;
            public readonly uint Bits;
            public State(Mode output,uint bits) {Output=output;Bits=bits;}
        }

        // DISPLAYCONFIG_* uses a pair of DWORDs for adapter IDs. A long would add alignment padding.
        [StructLayout(LayoutKind.Sequential)]
        struct Adapter { public uint Low,High; }
        [StructLayout(LayoutKind.Sequential)]
        struct Header { public uint Type,Size; public Adapter Adapter; public uint Id; }
        [StructLayout(LayoutKind.Explicit,Size=72)]
        struct Path
        {
            [FieldOffset(0)] public Adapter Source;
            [FieldOffset(8)] public uint SourceId;
            [FieldOffset(20)] public Adapter Target;
            [FieldOffset(28)] public uint TargetId;
        }
        [StructLayout(LayoutKind.Sequential,Size=64)]
        struct ModeInfo { public uint Kind; }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct SourceName
        {
            public Header Header;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string Name;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct AdvancedColor
        {
            public Header Header;
            public uint Flags,Encoding,Bits,Mode;
        }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct MonitorInfo
        {
            public uint Size;
            public int Left,Top,Right,Bottom,WorkLeft,WorkTop,WorkRight,WorkBottom;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string Name;
        }

        const string User="user32.dll";
        const uint ActivePaths=2;
        [DllImport(User)] static extern IntPtr GetActiveWindow();
        [DllImport(User)] static extern IntPtr MonitorFromWindow(IntPtr window,uint fallback);
        [DllImport(User,CharSet=CharSet.Unicode)] static extern bool GetMonitorInfoW(IntPtr monitor,ref MonitorInfo info);
        [DllImport(User)] static extern int GetDisplayConfigBufferSizes(uint flags,out uint paths,out uint modes);
        [DllImport(User)] static extern int QueryDisplayConfig(uint flags,ref uint count,[Out]Path[] paths,
            ref uint modeCount,[Out]ModeInfo[] modes,IntPtr topology);
        [DllImport(User,EntryPoint="DisplayConfigGetDeviceInfo")] static extern int ReadSource(ref SourceName source);
        [DllImport(User,EntryPoint="DisplayConfigGetDeviceInfo")] static extern int ReadColor(ref AdvancedColor color);

        static double refresh;
        static State last;

        /// <summary>Windows 11 separates actual HDR output from support, user preference and wide gamut.</summary>
        internal static Mode Decode(uint flags,uint activeMode)
        {
            if(activeMode==2) return Mode.Hdr;
            if((flags&16)==0) return Mode.Unsupported;
            if((flags&(8|32))!=0) return Mode.Limited;
            return Mode.Off;
        }

        /// <summary>Poll slowly in the menu, independent of the game frame rate. Never change Windows settings.</summary>
        public static State Current
        {
            get
            {
                double now=Time.realtimeSinceStartupAsDouble;
                if(now>=refresh)
                {
                    last=Read();
                    refresh=now+1.25;
                }
                return last;
            }
        }

        static State Read()
        {
            var monitor=new MonitorInfo{Size=(uint)Marshal.SizeOf<MonitorInfo>()};
            if(!GetMonitorInfoW(MonitorFromWindow(GetActiveWindow(),1),ref monitor)) return default;
            if(GetDisplayConfigBufferSizes(ActivePaths,out uint count,out uint size)!=0 ||
                count==0 || count>256 || size==0 || size>1_024) return default;
            var paths=new Path[count];
            if(QueryDisplayConfig(ActivePaths,ref count,paths,ref size,new ModeInfo[size],IntPtr.Zero)!=0)
                return default; // The topology can change between the size and enumeration calls.
            for(int i=0;i<count;i++)
            {
                var path=paths[i];
                var source=new SourceName { Header=new Header { Type=1,Size=(uint)Marshal.SizeOf<SourceName>(),
                    Adapter=path.Source,Id=path.SourceId } };
                if(ReadSource(ref source)!=0 || !string.Equals(source.Name,monitor.Name,StringComparison.OrdinalIgnoreCase))
                    continue;
                var color=new AdvancedColor { Header=new Header { Type=15,Size=(uint)Marshal.SizeOf<AdvancedColor>(),
                    Adapter=path.Target,Id=path.TargetId } };
                if(ReadColor(ref color)==0) return new State(Decode(color.Flags,color.Mode),color.Bits);
                // Older Windows cannot distinguish HDR from wide color with certainty. Rely on Unity there.
            }
            return default;
        }
    }
}
#endif
