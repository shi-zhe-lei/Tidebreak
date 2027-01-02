using System;
using UnityEngine;
using UnityEngine.Profiling;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>Only portable choices are persisted. Display availability is queried from the current screen.</summary>
    [Serializable]
    internal sealed partial class Preferences
    {
        internal const string Key="tb.options.v1";
        public static readonly int[] Limits={30,60,90,120,144,165,240,360};
        public static int FollowScreen=>Limits.Length; // Replaces the previous uncapped index in saved games.
        [NonSerialized] public int Refresh;
        [NonSerialized] double checkAt;
        [NonSerialized] bool rateInitialised;
        public bool Automatic=>VSync || Limit>=FollowScreen || Limits[Limit]>=Refresh;
        public int FrameCap=>Automatic?Refresh:Limits[Limit];
        public static readonly int[] Peaks={0,400,500,600,800,1_000,1_200,1_600,2_000,4_000};
        public static readonly int[] Whites={0,80,100,120,160,203,240,300};
#if UNITY_WEBGL && !UNITY_EDITOR
        public int Quality=1;
#else
        public int Quality=2;
#endif
        public int Limit=FollowScreen,Stats,View,Language,Course,Skin,Class=1,Event,Music=6,Fx=8,Chapter;
        // Old builds saved Hdr=false even on systems where switching was disabled.
        // Only an explicit opt-out in a capable build should override the native display mode.
        public bool VSync,HdrDisabled,Muted,LessMotion,Hint=true,StoryDone;
        public int Peak,White;
        public bool ChallengesOff;
        // Old builds wrote RaceGhost=false even when the driver never visited Settings.
        // Start that pool enabled once, then keep the opt-out across every launch.
        public bool RaceGhostOff,TrialGhostOff;
        // Zero is also the default for profiles that predate the touch layout selector.
        public int DriveStyle;
        internal bool AutoGas=>DriveStyle==0;
        internal bool ClassicDrive=>DriveStyle==2;
        internal bool RaceGhost { get=>!RaceGhostOff; set=>RaceGhostOff=!value; }

        /// <summary>Run a guide by default. Cup and sprint share one preference, independent of trials.</summary>
        internal bool ShowGhost(Mode mode)=>mode==Mode.TimeTrial?!TrialGhostOff:
            (mode==Mode.Sprint || mode==Mode.Cup) && RaceGhost;

        internal void ToggleGhost(Mode mode)
        {
            if(mode==Mode.TimeTrial) TrialGhostOff=!TrialGhostOff;
            else if(mode==Mode.Sprint || mode==Mode.Cup) RaceGhost=!RaceGhost;
        }
        public int[] BestStamps=new int[CourseSpec.Count];
        public BearingMode Bearings; // The zero value keeps older preference files on Smart.
        public string Reply="";

        /// <summary>Recover each bounded setting without trusting a previous build's enum lengths.</summary>
        public static Preferences Load()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            LegacyPrefs.Import();
#endif
            var p=new Preferences();
            if(Android)
            {
                p.Quality=AndroidGraphics.DevicePreset();
                if(p.Quality==0) p.Limit=0;
            }
            else if(Mac)
            {
                long pixels=(long)Screen.width*Screen.height;
                bool intel=SystemInfo.processorType.Contains("Intel");
                bool limited=SystemInfo.graphicsMemorySize>0 && SystemInfo.graphicsMemorySize<3_072;
                p.Quality=(intel || limited) && pixels>4_500_000?0:intel || limited || pixels>7_000_000?1:2;
            }
            if(PlayerPrefs.HasKey(Key))
            {
                try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key),p); }
                catch(ArgumentException) { Debug.LogWarning("Unreadable Tidebreak settings. Using defaults."); p=new Preferences(); }
            }
            if(p.BestStamps==null || p.BestStamps.Length!=CourseSpec.Count) Array.Resize(ref p.BestStamps,CourseSpec.Count);
            for(int i=0;i<p.BestStamps.Length;i++) p.BestStamps[i]=Clamp(p.BestStamps[i],0,CourseChallenge.Total);
            if(p.DriveStyle<0 || p.DriveStyle>2) p.DriveStyle=0;
            p.Limit=Clamp(p.Limit,0,FollowScreen); p.Quality=Clamp(p.Quality,0,Presets-1);
            if(Android) p.VSync=false;
            p.ValidateGraphics();
            p.Course=Clamp(p.Course,0,CourseSpec.Count-1); p.Class=Clamp(p.Class,0,Race.Master); p.Event=Clamp(p.Event,0,2);
            p.Skin=Clamp(p.Skin,0,5); p.Stats=Clamp(p.Stats,0,2); p.View=Clamp(p.View,0,3);
            p.Language=Clamp(p.Language,0,1); p.Music=Clamp(p.Music,0,10);p.Fx=Clamp(p.Fx,0,10);
            p.Chapter=Clamp(p.Chapter,0,2);
            if((uint)p.Bearings>2) p.Bearings=BearingMode.Smart;
            p.Peak=Clamp(p.Peak,0,Peaks.Length-1); p.White=Clamp(p.White,0,Whites.Length-1);
            return p;
        }

        /// <summary>Keep optional collections separate from lap records, cup points and ghost saves.</summary>
        internal bool RememberStamps(Race race)
        {
            if(ChallengesOff || !race.Challenges || race.Assisted || !race.Finished || race.Me.Finish<=0) return false;
            int id=race.Track.Id,earned=CourseChallenge.Count(race.Me.Stamps);
            if(earned<=BestStamps[id]) return false;
            BestStamps[id]=earned;
            return true;
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        /// <summary>Show exactly one automatic setting plus the rates strictly below this panel's refresh.</summary>
        public void StepLimit(int step)
        {
            int count=0;
            while(count<Limits.Length && Limits[count]<Refresh) count++;
            int index=Automatic?count:Limit;
            index=(index+count+1+step)%(count+1);
            Limit=index==count?FollowScreen:index;
        }

        /// <summary>Unity exposes fractional rates. Express 59.94 and 164.99 as their nominal integer FPS targets.</summary>
        internal static int Nominal(double window,double fallback)
        {
            static bool Valid(double hz)=>hz>=1 && hz<=2_000;
            double rate=Valid(window)?window:Valid(fallback)?fallback:0;
            return (int)Math.Round(rate,MidpointRounding.AwayFromZero);
        }

        /// <summary>Use the monitor that owns this window. Re-check after a move, mode change or focus change.</summary>
        public void UpdateRate(bool force=false)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if(force) { QualitySettings.vSyncCount=0;Application.targetFrameRate=-1; }
#else
            double now=Time.realtimeSinceStartupAsDouble;
            if(!force && now<checkAt) return;
            checkAt=now+1;
#if UNITY_ANDROID && !UNITY_EDITOR
            int hz=Nominal(Screen.currentResolution.refreshRateRatio.value,60);
#else
            var display=Screen.mainWindowDisplayInfo.refreshRate;
            int hz=Nominal(display.value,Screen.currentResolution.refreshRateRatio.value);
#endif
            if(!force && hz==Refresh) return;
            Refresh=hz;
            if(!rateInitialised && Refresh>0)
            {
                // A previous selection that matches the initial monitor means follow that monitor.
                if(!VSync && Automatic) Limit=FollowScreen;
                rateInitialised=true;
            }
            // If the window manager has no timing yet, let the compositor pace presentation.
            QualitySettings.vSyncCount=!Android && (VSync||hz==0)?1:0;
            Application.targetFrameRate=FrameCap>0?FrameCap:-1;
#endif
        }

        /// <summary>Apply pacing and resolution independently of the 120 Hz simulation.</summary>
        public void ApplyDisplay(Horizon ocean,bool request=true)
        {
            ocean.SetQuality(Quality);
            UpdateRate(true);
#if (!UNITY_WEBGL && !UNITY_ANDROID) || UNITY_EDITOR
            if(request && (Horizon.HdrAvailable||Horizon.HdrActive)) Horizon.RequestHdr(!HdrDisabled);
#endif
        }
    }

    /// <summary>Wall-clock frame samples. P99 frame time and hardware timings are separate measurements.</summary>
    internal sealed class Telemetry
    {
        // Each bar shows the longest completed frame in a 25 ms slice, independent of refresh rate.
        public const int Bars=52;
        const float Slice=25;
        readonly float[] peaks=new float[Bars];
        int newest;
        float remainder;
        readonly float[] frame=new float[600],sorted=new float[600];
        readonly FrameTiming[] latest=new FrameTiming[1];
        int slot,count;
        double prior,next;
        public float Fps {get;private set;}
        public float Tail {get;private set;}
        public float Average {get;private set;}
        public double Cpu {get;private set;}
        public double Gpu {get;private set;}
        public long Memory {get; private set;}
        public int Samples=>count;
        public void Reset()
        {
            slot=count=0; prior=Time.realtimeSinceStartupAsDouble; next=prior+.16; Fps=Tail=Average=0;
            newest=0;remainder=0;Cpu=Gpu=0;
            Array.Clear(peaks,0,Bars);
        }

        /// <summary>Read from left to right. The live slice is on the right, including a hitch between updates.</summary>
        public float Peak(int column)=>peaks[(newest+1+column)%Bars];

        internal void TrackFrame(float milliseconds)
        {
            remainder+=milliseconds;
            while(remainder>=Slice)
            {
                remainder-=Slice;
                newest=(newest+1)%Bars;
                peaks[newest]=0;
            }
            peaks[newest]=Max(peaks[newest],milliseconds);
        }

        public void Tick(bool detailed)
        {
            double now=Time.realtimeSinceStartupAsDouble;
            double dt=now-prior; prior=now;
            if(dt<=0 || dt>1) { Reset(); return; }
            frame[slot]=(float)(dt*1_000);
            TrackFrame(frame[slot]);
            slot=(slot+1)%frame.Length;count=Min(frame.Length,count+1);
#if !UNITY_WEBGL
            if(detailed) FrameTimingManager.CaptureFrameTimings();
#endif
            if(now<next) return;
            next=now+.32;
            int n=0; float sum=0,live=0;
            for(int j=0;j<count;j++)
            {
                float value=frame[(slot+frame.Length-1-j)%frame.Length];
                sorted[j]=value; sum+=value;
                if(live<600) {live+=value;n++;}
                if(sum>4_000) {Array.Sort(sorted,0,j+1); Tail=sorted[FloorToInt(.99f*j)]; break;}
                if(j==count-1) {Array.Sort(sorted,0,count);Tail=sorted[FloorToInt(.99f*j)];}
            }
            Average=live/Max(n,1); Fps=1_000f/Max(.01f,Average);
            if(!detailed) return;
            Memory=Profiler.GetTotalAllocatedMemoryLong()/1_048_576;
#if !UNITY_WEBGL
            if(FrameTimingManager.GetLatestTimings(1,latest)>0)
            {
                Cpu=latest[0].cpuFrameTime; Gpu=latest[0].gpuFrameTime;
            }
#endif
        }
    }
}
