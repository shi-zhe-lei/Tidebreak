#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using UnityEngine.Profiling;
using System.IO;
using UnityEngine;
using Tidebreak.Net;
using Debug=UnityEngine.Debug;

namespace Tidebreak
{
    /// <summary>Batch-only smoke tests. The ordinary Player never enters a diagnostic or creates a listener on its own.</summary>
    public sealed partial class Regatta
    {
        RenderTexture surface;
        bool testPilot,hold;
        float multiplier=1;
        string captureRoot;

        static string Option(string name)
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,name);
            return i<0 || i+1>=args.Length?null:args[i+1];
        }

        IEnumerator Start()
        {
            if(!testing) yield break;
            diagnostic=true;
            if(Application.version!=Wire.Release) throw new InvalidOperationException("Build and LAN release differ.");
            if(int.TryParse(Option("-tidecourse"),out int selected) && selected>=0 && selected<CourseSpec.Count)
                Act(Op.SelectCourse,selected);
            Application.targetFrameRate=-1;
            QualitySettings.vSyncCount=0;
            if(!Application.isBatchMode)
            {
                if(Option("-tideprofile")=="hdr") yield return DisplayOutput();
                else if(Option("-tideprofile")!=null) yield return DisplayProfile();
                Application.Quit();
                yield break;
            }
            captureRoot=Option("-tidecapture");
            string film=Option("-tidefilm");
            if(film!=null) captureRoot=film;
            string host=Option("-tidehost"),client=Option("-tidepeer"),level=Option("-tidebench");
            string recap=level==null?Option("-tiderecap"):null;
            bool graphics=Option("-tidegraphics")!=null;
            bool instrument=level!=null || recap!=null;
            if(instrument && !ConfigureBench(level??recap,recap!=null)) {Application.Quit(2);yield break;}
            if(instrument || graphics || captureRoot!=null)
            {
                if(captureRoot!=null) Directory.CreateDirectory(captureRoot);
                surface=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                int samples=4;
                if(instrument)
                {
                    int aa=GraphicsSupport.Anti(prefs,GraphicsSupport.Upscale(prefs));
                    samples=aa>=1 && aa<=3?1<<aa:1;
                }
                else if(graphics) samples=1;
                var desc=surface.descriptor;
                desc.msaaSamples=samples;
                surface.antiAliasing=Mathf.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc));
                surface.Create();
                if(instrument || graphics) Lens.enabled=false;
                Lens.targetTexture=surface;
            }
            yield return null;
            if(Option("-tideadapters")!=null)
                Debug.Log("TIDEBREAK_LAN adapters="+(LanAdapter.Available().Count-1));
            else if(Option("-tideshare")!=null) yield return ShareCheck();
            else if(Option("-tidewatch")!=null) yield return WatchCheck(Option("-tidewatch"));
            else if(film!=null) yield return RecordPreview(film);
            else if(host!=null || client!=null) yield return NetworkCheck(host,client);
            else if(level!=null) yield return Benchmark(prefs.Quality);
            else if(recap!=null) yield return RecapBench();
            else if(graphics) yield return GraphicsCheck();
            else if(Option("-tidephoto")!=null) yield return PhotoCheck();
            else if(captureRoot!=null && Option("-tidemaster")!=null) yield return MasterCheck();
            else if(captureRoot!=null && TouchMetrics.CaptureLayout!=0) yield return TouchPages();
            else if(captureRoot!=null && Option("-tideabout")!=null) yield return AboutCheck();
            else if(captureRoot!=null && Option("-tideimpact")!=null) yield return ImpactCheck();
            else if(captureRoot!=null && Option("-tidewater")!=null) yield return WaterCheck();
            else if(captureRoot!=null && Option("-tidecraft")!=null) yield return InspectCraft();
            else if(captureRoot!=null && Option("-tideshadows")!=null) yield return ShadowViews();
            else if(captureRoot!=null && Option("-tidevista")!=null) yield return LongViews();
            else if(captureRoot!=null && Option("-tidecards")!=null) yield return MakeCards();
            else if(captureRoot!=null && Option("-tidelobby")!=null) yield return BrowseRooms();
            else if(captureRoot!=null) yield return Pictures();
            else {Debug.Log("TIDEBREAK_TEST Startup complete");yield return null;}
            if(surface!=null) {Lens.targetTexture=null;surface.Release();Destroy(surface);}
            Application.Quit();
        }

        partial void TestInput(ref Controls input,ref float dt)
        {
            if(recording) {dt=1/60f;helm.Drag=inspectionDrift;}
            else if(hold) dt=0;
            else if(captureRoot!=null && !testPilot) dt=1/60f;
            else dt=Mathf.Min(.1f,dt*multiplier);
            if(testPilot && run!=null) input=run.Race.Guide(run.Race.Me,true);
        }

        void Render()
        {
            world.Ocean.CaptureReflection();
            Lens.Render();
        }

        void Capture(string name)
        {
            if(surface==null || captureRoot==null) return;
            Render();
            var previous=RenderTexture.active;
            RenderTexture.active=surface;
            var image=new Texture2D(surface.width,surface.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,surface.width,surface.height),0,0);
            image.Apply();
            RenderTexture.active=previous;
            File.WriteAllBytes(Path.Combine(captureRoot,name+".png"),image.EncodeToPNG());
            Destroy(image);
            Debug.Log($"TIDEBREAK_CAPTURE {name} page={page}");
        }

        /// <summary>Exercise both skill selectors, offline launches and a full local relay in a batch Player.</summary>
        IEnumerator MasterCheck()
        {
            prefs.Language=0;
            prefs.Stats=0;
            Act(Op.Event);Act(Op.Pick,0);
            for(int i=0;i<Race.SkillCount && prefs.Class!=Race.Master;i++) Act(Op.Difficulty,1);
            if(prefs.Class!=Race.Master) throw new InvalidOperationException("Missing Master in event list");
            yield return Shot("events",8);
            Act(Op.Difficulty,1);
            if(prefs.Class!=0) throw new InvalidOperationException("Skill wrap");
            Act(Op.Difficulty,-1);
            for(int i=0;i<2;i++)
            {
                prefs.Language=i;
                Act(Op.Pick,i);
                if(i==1) yield return Shot("cup");
                Act(Op.Home);Act(Op.Start);Seek(7);
                if(run.Race.Difficulty!=Race.Master || run.Race.Pilots.Length!=6 ||
                   run.Race.Mode!=(i==0?Mode.Sprint:Mode.Cup)) throw new InvalidOperationException("Race skill");
                yield return Shot(i==0?"sprint":"heat");
                Act(Op.Home);Act(Op.Event);
            }
            prefs.Language=0;
            Act(Op.Home);Act(Op.Local);Act(Op.LanHost);Act(Op.HostRelay);
            yield return null;yield return null;
            if(!Hosting || room.Difficulty!=Race.Master) throw new InvalidOperationException("Room skill");
            Act(Op.FillBots);yield return null;yield return null;
            Act(Op.FillBots);yield return null;yield return null;
            Act(Op.BotSkill,1);
            if(room.Difficulty!=0) throw new InvalidOperationException("Room skill wrap");
            Act(Op.BotSkill,-1);
            yield return Shot("lobby");
            Act(Op.BeginRoom);
            if(page!=Page.Race || run.Race.Difficulty!=Race.Master || room.Grid.BotCount!=5)
                throw new InvalidOperationException("Master relay");
            Debug.Log("TIDEBREAK_MASTER Complete");
        }

        /// <summary>Capture touch layouts over live scenery at the batch Player's requested dimensions.</summary>
        IEnumerator TouchPages()
        {
            prefs.Language=0;prefs.Stats=0;prefs.DriveStyle=0;
            yield return Shot("home",8);
            Act(Op.Settings);Act(Op.Display,2);yield return Shot("settings");
            Act(Op.Display,4);yield return Shot("advanced");
            Act(Op.About);yield return Shot("about");
            Act(Op.Back);Act(Op.Event);yield return Shot("events");
            Act(Op.Home);Act(Op.Local);yield return Shot("lan");
            Act(Op.EditName);yield return Shot("nickname");Act(Op.Back);
            Act(Op.Home);Act(Op.Hangar);yield return Shot("hangar",12);
            Act(Op.Home);Act(Op.Start);Seek(6.2f);yield return Shot("race");
            prefs.DriveStyle=1;yield return Shot("buttons");
            prefs.DriveStyle=2;yield return Shot("classic");prefs.DriveStyle=0;
            Act(Op.Pause);yield return Shot("pause");
            // The opening route has no sector strip. Check its full footprint on a longer course too.
            Act(Op.SelectCourse,3);Act(Op.Start);Seek(6.2f);
            yield return Shot("map-sector");
            prefs.Stats=1;yield return Shot("map-fps");
            prefs.Stats=2;prefs.DriveStyle=1;yield return Shot("map-detail");
            Debug.Log("TIDEBREAK_TOUCH Complete");
        }

        IEnumerator Shot(string name,int wait=3)
        {
            for(int j=0;j<wait;j++) yield return null;
            yield return new WaitForEndOfFrame();
            Capture(name);
        }

        /// <summary>Advance an offline run through the real control path, with an optional silent passage.</summary>
        void Seek(float at,bool coast=false)
        {
            run.Countdown=0;
            while(!run.Race.Finished && run.Race.Time<at)
            {
                var u=run.Race.Guide(run.Race.Me,true);
                if(coast) {u.Throttle=false;u.Boost=false;}
                run.Advance(Race.Step,u);
            }
        }

        /// <summary>Reproduce a two-boat impact on the simulation clock without opening a LAN room.</summary>
        IEnumerator ImpactCheck()
        {
            hold=true;prefs.Muted=true;prefs.Hint=false;prefs.View=0;prefs.LessMotion=false;
            prefs.Quality=1;
            foreach(var effect in new[]{Effect.Adaptive,Effect.Wear,Effect.Smoke,Effect.Droplets,
                Effect.Mist,Effect.Wake,Effect.SprayCurtain,Effect.GpuSpray,Effect.Heat})
                prefs.GraphicsLevels[(int)effect]=1;
            world.Ocean.SetQuality(prefs.Quality);
            JoinRace(new RegattaRun(new Race(Venue(0),Mode.Versus),false));
            run.Countdown=0;
            var a=run.Race.Me;
            var b=run.Race.Pilots[1];
            var crew=new Controls[2];
            a.S=b.S=32;a.X=-2;b.X=2;a.V=b.V=49;
            yield return Shot("impact-before");
            void Step(int frames)
            {
                for(int i=0;i<frames;i++)
                {
                    run.Advance(2*Race.Step,default,crew);
                    world.RaceFrame(run.Race,run.Race.Time+3,1/60f,0,null);
                }
            }
            a.Side=16;b.Side=-16;
            Step(8);
            if(a.LastEvent!=Signal.Contact || run.Impact<=0 || run.Notice!=0 ||
               a.Strike<=0 || b.Strike>=0 || a.SmokeLoad<=0 || b.SmokeLoad<=0)
                throw new InvalidOperationException("Hull contact feedback or prompt failed");
            Debug.Log($"TIDEBREAK_IMPACT notice={run.Notice:F2} flash={run.Impact:F2} smoke={a.SmokeLoad:F2}/{b.SmokeLoad:F2}");
            yield return Shot("impact-contact");
            prefs.LessMotion=true;
            Step(12);
            if(a.SmokeLoad<=0 || b.SmokeLoad<=0) throw new InvalidOperationException("Missing reduced-motion smoke");
            yield return Shot("impact-reduced");
            Step(161);
            if(a.SmokeLoad>0 || b.SmokeLoad>0) throw new InvalidOperationException("Smoke did not clear");
            yield return Shot("impact-clear");
            Debug.Log("TIDEBREAK_IMPACT Complete");
        }

        /// <summary>Compare the same instant at different boat headings after a long menu visit.</summary>
        IEnumerator WaterCheck()
        {
            hold=true;
            prefs.Muted=true;
            for(int venue=0;venue<CourseSpec.Count;venue++)
            {
                for(int k=0;k<900;k++) world.Attract(.1f,false,0);
                Act(Op.Hangar);Act(Op.Pick,venue);
                yield return Shot($"sea-{venue}-before");
                var before=Shader.GetGlobalVector("_SurfaceTravel");
                world.Attract(0,true,90);
                yield return Shot($"sea-{venue}-turn");
                for(int k=0;k<180;k++)
                {
                    world.Attract(1/60f,true,k<60?3:-1);
                    if(k==0 || k==30 || k==90 || k==179) yield return Shot($"sea-{venue}-{k}");
                }
                if(Shader.GetGlobalVector("_SurfaceTravel")!=before) throw new InvalidOperationException("Water moved during rotation.");
                Act(Op.Back);Act(Op.NextCourse);
            }
            Debug.Log($"TIDEBREAK_WATER {CourseSpec.Count} venues, 90 degree turns and timed drags passed");
        }

        IEnumerator Pictures()
        {
            AudioListener.pause=true;hold=true;
            yield return Shot("dock");
            Act(Op.NextCourse); yield return Shot("sunset");
            Act(Op.NextCourse);yield return Shot("ice");
            Act(Op.SelectCourse,0);Act(Op.Manual);yield return Shot("guide");
            Act(Op.Back);Act(Op.Hangar);Act(Op.Pick,1);yield return Shot("livery");
            Act(Op.Pick,0);Act(Op.Back);Act(Op.Settings);yield return Shot("settings");
            Act(Op.Display,2);Act(Op.Tune,1);yield return Shot("english");
            Act(Op.Tune,1);Act(Op.Back);Act(Op.Event);yield return Shot("events");
            Act(Op.Back);Act(Op.Local);CheckLanRole(LanRole.Choose);yield return Shot("lan");
            Act(Op.Back);Act(Op.Story);yield return Shot("story");
            Act(Op.PlayStory);
            while(!run.Story.Heard && !run.Race.Finished) Seek(run.Race.Time+.1f,true);
            if(!run.Story.Heard) throw new InvalidOperationException("Expected a listening cue.");
            yield return Shot("clue");
            Seek(300);yield return Shot("story-end");
            Act(Op.Next);Act(Op.PlayStory);Seek(300);yield return Shot("second");
            Act(Op.Next);Act(Op.PlayStory);Seek(300);yield return Shot("third");
            Act(Op.Reply);
            for(int i=0;i<6;i++) {Act(Op.Pick);RadioTime(i==2?.87f:.35f);}
            yield return Shot("reply");
            RadioTime(6);yield return Shot("radio");
            Act(Op.Home);Act(Op.Start);
            yield return Shot("grid");
            Seek(2.27f);yield return Shot("start");
            Seek(5.14f);yield return Shot("race");
            Act(Op.Pause);yield return Shot("pause");Act(Op.Resume);
            Seek(11.3f);prefs.Stats=2;yield return Shot("hud");prefs.Stats=0;
            Seek(20.6f);yield return Shot("speed");
            Seek(300);yield return Shot("result");
            int ticks=run.Race.Ticks;
            Act(Op.Watch);
            if(page!=Page.Replay) throw new InvalidOperationException("Final six seconds unavailable.");
            Act(Op.Seek,570);yield return Shot("replay-aerial");
            Act(Op.Seek,3_311);yield return Shot("replay-track");
            Act(Op.Seek,5_619);yield return Shot("replay-line");
            Act(Op.Seek,6_000);yield return Shot("replay-finish");
            Act(Op.Cut);Act(Op.Seek,1_890);yield return Shot("replay-chase");
            Act(Op.Back);
            if(page!=Page.Finish || run.Race.Ticks!=ticks) throw new InvalidOperationException("Replay changed the result.");
            Act(Op.Home);Act(Op.NextCourse);
            Launch(Mode.Cup,Track.Id);cup.Start(Track.Id);
            Seek(7.1f);yield return Shot("strait");
            Seek(300);yield return Shot("cup");
            Act(Op.Next);Seek(6.5f);yield return Shot("polar");
            Act(Op.Camera);Seek(10.22f);yield return Shot("bow");
            Act(Op.Camera);Seek(24.4f);yield return Shot("wide");
            Seek(300);yield return null;Act(Op.Next);Seek(300);yield return Shot("final");
            Act(Op.Home);Launch(Mode.TimeTrial,0);Seek(6.3f);yield return Shot("trial");
            Seek(300);yield return Shot("trial-end");
            Debug.Log("TIDEBREAK_TEST All routes complete");
        }

        /// <summary>Inspect the real desktop swap chain without saving any settings or changing OS display mode.</summary>
        IEnumerator DisplayOutput()
        {
            // Awake applied the saved display choices. Save() stays disabled in diagnostic mode.
            prefs.Muted=true;
            prefs.UpdateRate(true);
            var output=HDROutputSettings.main;
            void Report(string stage)
            {
                bool known=output.available||output.active;
                string range=known?$"format={output.graphicsFormat} white={output.paperWhiteNits} max={output.maxToneMapLuminance}":"";
                Debug.Log($"TIDEBREAK_HDR {stage} api={SystemInfo.graphicsDeviceType} screen={Screen.width}x{Screen.height} window={Screen.fullScreenMode} support={SystemInfo.hdrDisplaySupportFlags} available={output.available} active={output.active} {range}");
            }
            Report("startup");
#if UNITY_STANDALONE_WIN
            var os=WindowsDisplay.Current;
            Debug.Log($"TIDEBREAK_WINDOWS mode={os.Output} bits={os.Bits}");
#endif
            double start=Now;
            while(Now-start<1) yield return null;
            Report("ready");
            Debug.Log($"TIDEBREAK_CURVE peakWhite={Horizon.DisplayCurve(prefs)} quality={prefs.Quality} limit={prefs.FrameCap} stats={prefs.Stats}");
            Debug.Log($"TIDEBREAK_DISPLAY refresh={prefs.Refresh} window={Screen.mainWindowDisplayInfo.refreshRate.value:F3} current={Screen.currentResolution.refreshRateRatio.value:F3} cap={Application.targetFrameRate} auto={prefs.Automatic}");
            if(!output.available && !output.active) yield break;
            bool wasOn=output.active;
            Act(Op.Settings);
            for(int i=0;i<2;i++)
            {
                Act(Op.Tune,4);
                double until=Now+1.4;
                while(Now<until) yield return null;
                Report(i==0?"toggle":"restored");
                if(output.active!=(i==0?!wasOn:wasOn)) Debug.LogError("TIDEBREAK_HDR_SWITCH_FAILED");
            }
        }

        /// <summary>Ordinary presentation path with actual post-processing, without a manual render target.</summary>
        IEnumerator DisplayProfile()
        {
            if(!ConfigureBench(Option("-tideprofile"))) {Application.Quit(2);yield break;}
            int cap=Option("-tidecap")==null?-1:Mathf.Clamp(int.Parse(Option("-tidecap")),30,360);
            prefs.Stats=2;prefs.Muted=true;world.Ocean.SetQuality(prefs.Quality);
            Application.targetFrameRate=cap;
            var end=new WaitForEndOfFrame();
            yield return null;
            Act(Op.Start);run.Countdown=0;testPilot=true;
            double start=Now;
            while(Now-start<2) yield return end;
            stats.Reset();
            int frames=0;
            start=Now;
            var series=new BenchSeries(benchSeconds);
            while(Now-start<benchSeconds)
            {
                yield return end;frames++;
                series.Tick(Now-start,world.Ocean.RenderScale);
                if(run.Race.Finished) {Act(Op.Start);run.Countdown=0;}
            }
            double duration=Now-start;
            var screenshot=ScreenCapture.CaptureScreenshotAsTexture();
            bool visible=false;
            for(int i=1;screenshot && i<=10;i++)
                visible|=screenshot.GetPixel(screenshot.width*i/11,screenshot.height/2).maxColorComponent>.05f;
            if(!visible)
            {
                Destroy(screenshot);
                Debug.LogWarning("TIDEBREAK_PROFILE_UNAVAILABLE No presented picture. Use -tidebench for an offscreen check.");
                yield break;
            }
            var ocean=world.Ocean;
            Debug.Log($"TIDEBREAK_PRESENT mode={ocean.Mode} nativeCaps={MetalBridge.Capabilities} nativeState={MetalBridge.State} fg={ocean.FrameGenerationActive} baseSample={ocean.BaseFps:F1} submitted={frames/duration:F1}");
            Debug.Log($"TIDEBREAK_PROFILE {Screen.width}x{Screen.height} quality={prefs.Quality} mode={Screen.fullScreenMode} cap={cap} frames={frames} elapsed={duration:F2} fps={frames/duration:F1} {series.Summary(duration)} scale={world.Ocean.RenderScale:F3} run={run.Race.Time:F2} displayHDR={Horizon.HdrActive}");
            string folder=Option("-tidecapture");
            if(folder!=null)
            {
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder,"profile.png"),screenshot.EncodeToPNG());
            }
            Destroy(screenshot);
        }

        /// <summary>Use the same menu operations as the pilot, without loading or writing saved preferences.</summary>
        IEnumerator GraphicsCheck()
        {
            hold=true;
            AudioListener.pause=true;
            Act(Op.Settings);
            // Begin on the low preset. Roll back each tested row before raising another expensive effect.
            prefs.Quality=0;
            prefs.ChangeEffect((int)Effect.Count);
            world.Ocean.SetQuality(0);
            var seen=new bool[(int)Effect.Count];
            int controls=0;
            for(int group=0;group<Deck.Categories.Length;group++)
            {
                Act(Op.Display,3+group);
                if(deck.Tab!=3 || deck.Group!=group) throw new InvalidOperationException("Wrong advanced tab");
                yield return Shot(group==0?"advanced":"advanced-"+group);
                int first=deck.Row;
                Act(Op.Guide,first);
                if(!deck.Reading) throw new InvalidOperationException("Missing graphics guide");
                if(captureRoot!=null) yield return Shot("guide-"+group);
                Act(Op.Browse,1);
                Act(Op.Browse,-1);
                Act(Op.Back);
                if(deck.Reading || deck.Row!=first || page!=Page.Setting)
                    throw new InvalidOperationException("Guide did not return to its row");
                foreach(var effect in Deck.Categories[group])
                {
                    int row=(int)effect;
                    if(seen[row]) throw new InvalidOperationException($"Duplicate effect {effect}");
                    seen[row]=true; controls++;
                    int initial=prefs.Level(effect);
                    if(effect==Effect.Upscale || effect==Effect.FrameGeneration)
                    {
                        int value=Preferences.MaxLevel(effect);
                        deck.Row=row;
                        Act(Op.Tune,-row-1);
                        if(prefs.Level(effect)!=value) throw new InvalidOperationException("Missing MetalFX choice");
                        Act(Op.Guide,row);
                        if(effect==Effect.Upscale)
                        {
                            yield return Shot("metal-temporal");
                            Act(Op.Tune,-row-1);
                            if(prefs.Level(effect)!=6) throw new InvalidOperationException("Missing MetalFX spatial");
                            yield return Shot("metal-scale");
                            Act(Op.Tune,row+1);
                        }
                        else yield return Shot("metal-frames");
                        Act(Op.Back);
                        Act(Op.Tune,row+1);
                        if(prefs.Level(effect)!=initial) throw new InvalidOperationException("Could not exit MetalFX mode");
                    }
                    deck.Row=row;
                    Act(Op.Tune,row+1);
                    yield return null;
                    int expected=(initial+1)%(Preferences.MaxLevel(effect)+1);
                    if(prefs.Level(effect)!=expected || !prefs.Pinned(effect))
                        throw new InvalidOperationException($"Graphics step failed: {effect}");
                    Render();
                    if(effect==Effect.Reflection && prefs.Enabled(effect)!=(world.Ocean.MirrorWidth>0))
                        throw new InvalidOperationException("Mirror allocation did not follow the switch");
                    Act(Op.Tune,-row-1);
                    yield return null;
                    if(prefs.Level(effect)!=initial || !prefs.Pinned(effect))
                        throw new InvalidOperationException($"Graphics reversal failed: {effect}");
                }
            }
            for(int n=0;n<seen.Length;n++)
                if(seen[n]!=Preferences.Selectable((Effect)n,Preferences.Android))
                    throw new InvalidOperationException($"Unexpected graphics row {(Effect)n}");
            yield return Shot("individual");
            Act(Op.Display,0);
            var pins=(int[])prefs.GraphicsLevels.Clone();
            int choices=prefs.GraphicsValues;
            for(int i=0;i<Preferences.Presets;i++)
            {
                Act(Op.Tune,1);
                yield return null;
                if(prefs.Quality!=(i+1)%Preferences.Presets || prefs.GraphicsValues!=choices || prefs.GraphicsOverrides!=8_191)
                    throw new InvalidOperationException("Preset discarded a legacy setting");
                for(int n=0;n<pins.Length;n++)
                    if(prefs.GraphicsLevels[n]!=pins[n] || prefs.Pinned((Effect)n)!=seen[n])
                        throw new InvalidOperationException($"Lost override {(Effect)n}");
                Render();
            }
            Act(Op.Display,3);
            Act(Op.Tune,(int)Effect.Count+1);
            yield return Shot("restored");
            if(prefs.GraphicsOverrides!=0 || prefs.GraphicsValues!=0 ||
                prefs.Enabled(Effect.Reflection)!=(world.Ocean.MirrorWidth>0))
                throw new InvalidOperationException("Graphics reset failed");
            for(int i=0;i<(int)Effect.Count;i++)
                if(prefs.Pinned((Effect)i)) throw new InvalidOperationException($"Pin survived reset {(Effect)i}");
            Act(Op.Back);
            Act(Op.Start);
            Seek(5.15f);
            yield return Shot("race");
            Debug.Log($"TIDEBREAK_GRAPHICS toggles={controls} groups={Deck.Categories.Length} presets={Preferences.Presets} reset=ok course={Track.Id}");
        }

        int benchSeconds=12;

        // Stable A/B runs use a fixed scale unless Adaptive is requested explicitly.
        bool ConfigureBench(string level,bool recap=false)
        {
            bool Invalid(string text) {Debug.LogError("TIDEBREAK_BENCH_INVALID "+text);return false;}
            if(!int.TryParse(level,out int q) || q<0 || q>=Preferences.Presets) return Invalid("quality="+level);
            prefs.Quality=q;
            prefs.GraphicsLevels[(int)Effect.Adaptive]=1;
            int minimum=recap?10:12;
            benchSeconds=minimum;
            string duration=Option("-tideseconds");
            if(duration!=null && (!int.TryParse(duration,out benchSeconds) || benchSeconds<minimum || benchSeconds>120))
                return Invalid($"seconds={duration} expected {minimum}..120");
            string values=Option("-tidefx");
            if(values!=null)
            {
                var seen=new HashSet<Effect>();
                foreach(string pair in values.Split(','))
                {
                    var parts=pair.Split('=');
                    if(parts.Length!=2 || !Enum.TryParse(parts[0].Trim(),true,out Effect e) ||
                       !string.Equals(e.ToString(),parts[0].Trim(),StringComparison.OrdinalIgnoreCase) ||
                       (uint)e>=(uint)Effect.Count || !seen.Add(e) || !int.TryParse(parts[1],out int v) ||
                       v<0 || v>Preferences.MaxLevel(e)) return Invalid("effect="+pair);
                    prefs.GraphicsLevels[(int)e]=v+1;
                }
            }
            Debug.Log($"TIDEBREAK_BENCH_CONFIG quality={q} seconds={benchSeconds} adaptive={prefs.Enabled(Effect.Adaptive)} fx={values??"preset"}");
            return true;
        }

        /// <summary>Measure the entire interval, including present and readback stalls, independent of the HUD window.</summary>
        sealed class BenchSeries
        {
            readonly List<double> times;
            readonly FrameTiming[] timing=new FrameTiming[1];
            double previous,cpu,gpu;
            ulong lastStamp;
            int cpuCount,gpuCount;
            float low=float.MaxValue,high;
            long peak;

            public BenchSeries(int seconds) {times=new List<double>(seconds*240);}

            public void Tick(double elapsed,float scale)
            {
                times.Add((elapsed-previous)*1_000);
                previous=elapsed;
                low=Mathf.Min(low,scale);high=Mathf.Max(high,scale);
                if(times.Count%60==1) peak=Math.Max(peak,Profiler.GetTotalAllocatedMemoryLong());
                if(FrameTimingManager.GetLatestTimings(1,timing)==0) return;
                var sample=timing[0];
                if(sample.frameStartTimestamp!=0 && sample.frameStartTimestamp==lastStamp) return;
                lastStamp=sample.frameStartTimestamp;
                if(sample.cpuFrameTime>0 && !double.IsInfinity(sample.cpuFrameTime)) {cpu+=sample.cpuFrameTime;cpuCount++;}
                if(sample.gpuFrameTime>0 && !double.IsInfinity(sample.gpuFrameTime)) {gpu+=sample.gpuFrameTime;gpuCount++;}
            }

            public string Summary(double elapsed)
            {
                string Average(double sum,int count)=>count>0?(sum/count).ToString("F3",CultureInfo.InvariantCulture):"unavailable";
                long used=Profiler.GetTotalAllocatedMemoryLong();
                times.Sort();
                int p99=Math.Max(0,(int)Math.Ceiling(.99*times.Count)-1);
                return FormattableString.Invariant($"meanms={elapsed*1_000/times.Count:F3} p99ms={times[p99]:F3} cpu={Average(cpu,cpuCount)} gpu={Average(gpu,gpuCount)} cpuSamples={cpuCount} gpuSamples={gpuCount} memoryMB={used/1_048_576d:F1} peakSampleMB={Math.Max(peak,used)/1_048_576d:F1} scaleMin={low:F3} scaleMax={high:F3}");
            }
        }

        // Keep the GPU queue short without changing the render target for the next camera.
        Color32 ReadCentre(Texture2D sample)
        {
            var original=RenderTexture.active;
            try
            {
                RenderTexture.active=surface;
                sample.ReadPixels(new Rect(surface.width/2,surface.height/2,6,6),0,0,false);
                return sample.GetPixel(3,3);
            }
            finally { RenderTexture.active=original; }
        }

        /// <summary>Split one timed interval across four hangar lenses and four parts of a real finish replay.</summary>
        IEnumerator RecapBench()
        {
            prefs.Stats=2;
            prefs.Muted=true;
            hold=true;
            world.Ocean.SetQuality(prefs.Quality);
            var names=new[]{"hull","cockpit","duct","jet","aerial","tracking","line","chase"};
            int[] start={0,0,0,0,50,2_390,5_150,100};
            int[] stop={0,0,0,0,2_300,5_070,5_980,5_900};
            double window=(double)benchSeconds/names.Length;
            var end=new WaitForEndOfFrame();
            var sample=new Texture2D(6,6,TextureFormat.RGB24,false);
            Act(Op.Hangar);
            int ticks=-1;
            for(int i=0;i<names.Length;i++)
            {
                if(i<4) Act(Op.Inspect,i);
                else
                {
                    if(i==4)
                    {
                        Act(Op.Back);
                        Act(Op.Start);
                        Seek(300);
                        yield return null;
                        ticks=run.Race.Ticks;
                        Act(Op.Watch);
                        if(page!=Page.Replay) throw new InvalidOperationException("Recap not recorded.");
                    }
                    if(run.Race.Recap.Chase!=(i==7)) Act(Op.Cut);
                    Act(Op.Seek,start[i]);
                }
                for(int j=0;j<8;j++) {yield return end;Render();}
                ReadCentre(sample);
                stats.Reset();
                int frames=0;
                var series=new BenchSeries(benchSeconds);
                var clock=Stopwatch.StartNew();
                do
                {
                    if(i>=4)
                    {
                        float t=(float)(clock.Elapsed.TotalSeconds/window);
                        Act(Op.Seek,Mathf.RoundToInt(Mathf.Lerp(start[i],stop[i],t)));
                    }
                    yield return end;
                    Render();
                    if(++frames%4==0) ReadCentre(sample);
                    series.Tick(clock.Elapsed.TotalSeconds,world.Ocean.RenderScale);
                }
                while(clock.Elapsed.TotalSeconds<window || frames%4!=0);
                clock.Stop();
                double elapsed=clock.Elapsed.TotalSeconds;
                Debug.Log(FormattableString.Invariant($"TIDEBREAK_RECAP view={names[i]} quality={prefs.Quality} frames={frames} elapsed={elapsed:F3} fps={frames/elapsed:F1} scale={world.Ocean.RenderScale:F3} {series.Summary(elapsed)}"));
                Capture("recap-"+names[i]);
            }
            Destroy(sample);
            if(run.Race.Ticks!=ticks) throw new InvalidOperationException("Replay advanced the race.");
        }

        /// <summary>Follow the real hangar camera and completion path at a small test size.</summary>
        IEnumerator PhotoCheck()
        {
            Act(Op.Hangar);
            yield return null;
            yield return null;
            bool full=Option("-tidephoto")=="full";
            if(full) photo.Toggle(Lens,transform);else photo.Toggle(Lens,transform,384,2);
            double start=Now;
            while(photo.Running && Now-start<(full?300:60)) yield return null;
            bool ok=!photo.Running && !string.IsNullOrWhiteSpace(photo.LastPath) && File.Exists(photo.LastPath);
            long bytes=ok?new FileInfo(photo.LastPath).Length:0;
            if(bytes<=0)
            {
                Debug.LogError($"TIDEBREAK_PHOTO failed running={photo.Running} status={photo.Status}");
                Application.Quit(2);
                yield break;
            }
            Debug.Log($"TIDEBREAK_PHOTO verified bytes={bytes} seconds={Now-start:F2} file={photo.LastPath}");
        }

        IEnumerator Benchmark(int preset)
        {
            prefs.Stats=2;world.Ocean.SetQuality(prefs.Quality);
            Act(Op.Start); run.Countdown=0;testPilot=true;
            var end=new WaitForEndOfFrame();
            var sample=new Texture2D(6,6,TextureFormat.RGB24,false);
            Color32 last=default;int changed=0;
            void Fence()
            {
                var colour=ReadCentre(sample);
                if(!colour.Equals(last)) changed++;
                last=colour;
            }
            for(int i=0;i<96;i++) {yield return end;Render();if(i%4==3) Fence();}
            stats.Reset();
            int n=0; changed=0;
            var series=new BenchSeries(benchSeconds);
            var clock=Stopwatch.StartNew();
            while(clock.Elapsed.TotalSeconds<benchSeconds || n%4!=0)
            {
                yield return end; Render();n++;
                if(n%4==0) Fence();
                series.Tick(clock.Elapsed.TotalSeconds,world.Ocean.RenderScale);
                if(run.Race.Finished) {Act(Op.Start);run.Countdown=0;}
            }
            clock.Stop();
            Destroy(sample);
            if(changed<Math.Min(12,Math.Max(1,n/8))) throw new InvalidOperationException("No changing image from GPU readback.");
            Debug.Log($"TIDEBREAK_BENCH {Screen.width}x{Screen.height} scale={world.Ocean.RenderScale:F3} mirror={world.Ocean.MirrorWidth} quality={prefs.Quality} msaa={surface.antiAliasing} changed={changed} frames={n} elapsed={clock.Elapsed.TotalSeconds:F2} fps={n/clock.Elapsed.TotalSeconds:F1} {series.Summary(clock.Elapsed.TotalSeconds)} run={run.Race.Time:F1}");
            Capture("bench"+preset);
        }

        /// <summary>Use two batch players on loopback. All six seats stay occupied throughout the broadcast.</summary>
        IEnumerator WatchCheck(string role)
        {
            if(!Application.isBatchMode || captureRoot==null) throw new InvalidOperationException("Batch capture required.");
            static void Check(bool ok,string text)
            {
                if(!ok) throw new InvalidOperationException("Spectator check: "+text);
            }
            Application.targetFrameRate=60;
            QualitySettings.vSyncCount=0;
            if(role=="host")
            {
                testPilot=true;multiplier=1;
                Act(Op.Local);
                yield return Shot("roles");
                Act(Op.LanHost);Act(Op.HostRelay);
                yield return null;yield return null;
                Act(Op.FillBots);yield return null;yield return null;
                Act(Op.FillBots);yield return null;yield return null;
                Check(Hosting && room.Seats==6,"full room");
                yield return Shot("lobby");
                Act(Op.WatchOpen);
                yield return Shot("setup");
                Act(Op.WatchStart);
                Check(SharingRace && broadcaster.Match==null && broadcaster.Port!=server.Port &&
                    PublicWatchUrl.StartsWith("http://127.0.0.1:",StringComparison.Ordinal),"dedicated service");
                yield return Shot("sharing");
                Debug.Log("TIDEBREAK_BROADCAST "+PublicWatchUrl);
                double begin=Now+10;
                while(Now<begin) yield return null;
                Act(Op.Back);yield return null;yield return null;
                Act(Op.BeginRoom);
                Check(SharingRace && page==Page.Race,"start");
                double until=Now+23;
                while(Now<until) yield return null;
                Check(Hosting && room.Seats==6 && room.Grid.BotCount==5 && run.Race.Ticks>240,"unchanged grid");
                yield return Shot("driving");
                Act(Op.Pause);yield return Shot("paused");
                Act(Op.WatchOpen);Act(Op.WatchStop);Act(Op.Back);
                Check(!SharingRace && Hosting && room.Seats==6,"stopped");
                Act(Op.Leave);
                Debug.Log("TIDEBREAK_BROADCAST Complete");
                yield break;
            }
            Check(role.StartsWith("http://127.0.0.1:",StringComparison.Ordinal) && WatchFeed.Address(role,out _,out _),"loopback link");
            int view=prefs.View;
            Act(Op.Local);Act(Op.Spectate);watchAddress=role;
            yield return Shot("entry");
            Act(Op.WatchConnect);
            double timeout=Now+27;
            while(audience!=null && !audience.Connected && Now<timeout) yield return null;
            Check(audience!=null && audience.Connected,"connection "+problem);
            if(cameraRace==null) yield return Shot("waiting");
            while(audience!=null && (cameraRace==null || cameraRace.Time<2) && Now<timeout) yield return null;
            Check(audience!=null && cameraRace?.Pilots.Length==6 && cameraRace.TeamCount==3 && !Online && run==null,"field "+problem);
            int before=cameraRace.Ticks;
            for(int i=0;i<6;i++)
            {
                if(i>0) Act(Op.WatchView,1);
                double settle=Now+.91;
                while(Now<settle) yield return null;
                Check(page==Page.Spectate && WatchingView==i && audience!=null && !audience.Stalled(Now),"camera "+i);
                yield return Shot("view-"+i);
            }
            Act(Op.WatchPilot,1);
            yield return Shot("partner");
            Check(WatchingBoat==1 && prefs.View==view,"pilot switch");
            Act(Op.WatchLead);
            yield return Shot("leader");
            Check(WatchingBoat==FrontBoat(cameraRace) && cameraRace.Ticks>before && run==null,"follow");
            Act(Op.Back);yield return null;
            Check(!InGrandstand && page==Page.Lan && !Online,"exit");
            Debug.Log("TIDEBREAK_VIEW Complete");
        }

        /// <summary>Exercise the desktop and a simulated phone over loopback only, with a quiet interval for profiling.</summary>
        IEnumerator ShareCheck()
        {
            if(!Application.isBatchMode || captureRoot==null) throw new InvalidOperationException("Batch capture required.");
            hold=true;
            void Check(bool ok,string why)
            {
                if(!ok) throw new InvalidOperationException("Mobile share: "+why);
            }
            int rate=Application.targetFrameRate,mask=Lens.cullingMask;
            Act(Op.Local);
            yield return Shot("roles");
            Act(Op.Mobile);
            MobilePacing(true);
            yield return null;yield return null;
            CheckLanRole(LanRole.Mobile);
            Check(!MobileServing && mobileIdle && Lens.cullingMask==0,"setup");
            Capture("setup");
            Act(Op.ShareMobile);
            yield return null;
            Check(MobileServing && mobile.Match==null && adapter=="127.0.0.1" && server==null && run==null,"loopback Web export "+problem);
            Capture("scan");
            Debug.Log("TIDEBREAK_SHARE "+mobileUrl);
            double until=Now+Mathf.Clamp(int.TryParse(Option("-tideshare"),out int seconds)?seconds:4,2,60);
            int ticks=0;
            while(Now<until) {ticks++;yield return null;}
            Debug.Log($"TIDEBREAK_SHARE_IDLE ticks={ticks} files={mobile.Completed} bytes={mobile.BytesSent} mirror={world.Ocean.MirrorWidth}");
            Check(world.Ocean.MirrorWidth==0 && !Hosting && !Online && !discoveryFailed,"idle");
            using var client=PhonePeer.From(mobileUrl);
            var options=new Preferences{Quality=1,View=2,Language=1};
            client.Pair();
            IEnumerator WaitUntil(Func<bool> done)
            {
                double timeout=Now+9;
                while(!done() && Now<timeout) {client.Tick(Now,options);yield return null;}
                Check(done(),"pair / data timeout "+client.Message);
                yield return null;
            }
            yield return WaitUntil(()=>waiting && shownSession!=0);
            Check(client.Code==mobile.Channel.Code && !client.Sharing,"pending");
            Capture("request");
            Act(Op.AllowMobile);
            yield return WaitUntil(()=>client.Linked && profile!=null);
            Check(!client.Sharing && !watching && profile.Quality==1 && profile.View==2,"settings received");
            Capture("linked");
            Act(Op.PreviewMobile);
            yield return WaitUntil(()=>client.Sharing);
            // Feed a real image through the binary POST path without recording the device desktop.
            var still=RenderTexture.GetTemporary(480,270,0,RenderTextureFormat.ARGB32);
            var prior=RenderTexture.active;
            var picture=new Texture2D(480,270,TextureFormat.RGB24,false);
            Graphics.Blit(Resources.Load<Texture2D>("Coasts"),still);
            RenderTexture.active=still;
            picture.ReadPixels(new Rect(0,0,480,270),0,0);
            var jpeg=picture.EncodeToJPG(70);
            RenderTexture.active=prior;RenderTexture.ReleaseTemporary(still);Destroy(picture);
            yield return client.SampleFrame(jpeg);
            yield return WaitUntil(()=>lastPicture!=null);
            Capture("preview");
            // Emulate a phone rotation after a successful first frame on the same texture.
            var vertical=new Texture2D(225,400,TextureFormat.RGB24,false);
            still=RenderTexture.GetTemporary(225,400,0,RenderTextureFormat.ARGB32);
            prior=RenderTexture.active;
            Graphics.Blit(Resources.Load<Texture2D>("Coasts"),still);
            RenderTexture.active=still;
            vertical.ReadPixels(new Rect(0,0,225,400),0,0);
            RenderTexture.active=prior;RenderTexture.ReleaseTemporary(still);
            var portrait=vertical.EncodeToJPG(64);
            Destroy(vertical);
            yield return client.SampleFrame(portrait);
            yield return WaitUntil(()=>lastPicture && lastPicture.width==225 && lastPicture.height==400);
            Capture("portrait");
            Act(Op.PreviewMobile);
            yield return WaitUntil(()=>!client.Sharing && !lastPicture);
            string original=MobileProfile.Pack(options);
            Act(Op.MobileQuality);Act(Op.MobileView);Act(Op.MobileMute);
            yield return WaitUntil(()=>sentChange==0 && seenAck==3);
            Check(options.Quality==2 && options.View==3 && options.Muted &&
                profile.Quality==2 && profile.View==3 && profile.Muted,"automatic settings");
            backup=original;
            Act(Op.LoadMobile);
            yield return WaitUntil(()=>sentChange==0 && seenAck==4);
            Check(original==MobileProfile.Pack(options) && profile.Quality==1 && !profile.Muted,"automatic restore");
            yield return client.Leave();
            yield return null;yield return null;
            Check(shownSession==0 && MobileServing && problem=="phoneleft","phone left");
            Capture("departed");
            client.Pair();
            yield return WaitUntil(()=>waiting && shownSession!=0);
            Act(Op.AllowMobile);
            yield return WaitUntil(()=>client.Linked && profile!=null);
            Check(!watching && !lastPicture,"fresh pairing");
            Act(Op.Back);
            yield return null;
            yield return WaitUntil(()=>!client.Active);
            Check(client.Message=="closed","desktop stopped");
            CheckLanRole(LanRole.Choose);
            Check(!MobileServing && !mobileIdle && Lens.cullingMask==mask && Application.targetFrameRate==rate,"resume rendering");
            Act(Op.Back);Act(Op.Start);
            yield return Shot("resume");
            Debug.Log("TIDEBREAK_SHARE Complete");
        }

        /// <summary>Before a room opens, only the join page may own a discovery listener.</summary>
        void CheckLanRole(LanRole expected)
        {
            if(page!=Page.Lan || NetworkRole!=expected || Online)
                throw new InvalidOperationException($"Expected LAN {expected}, got {page} / {NetworkRole}.");
            if(expected!=LanRole.Join && (discovery!=null || nearby.Count!=0 || bound!=null))
                throw new InvalidOperationException("The room browser stayed active outside the join page.");
            if(expected==LanRole.Choose && adapters!=null)
                throw new InvalidOperationException("Network adapters were enumerated before selecting a role.");
        }

        IEnumerator AboutCheck()
        {
            yield return Shot("version");
            Act(Op.About);
            if(page!=Page.Setting || deck.Tab!=4) throw new InvalidOperationException("About shortcut failed.");
            yield return Shot("about");
            prefs.Language=1;
            yield return Shot("about-en");
            Act(Op.Back);
            Act(Op.Settings);Act(Op.Display,4);
            if(deck.Tab!=3 || deck.Group!=1) throw new InvalidOperationException("Advanced group conflict.");
            Act(Op.About);Act(Op.Back);
            prefs.Language=0;
            Act(Op.Local);Act(Op.LanJoin);
            problem="version";deck.RemoteRelease="1.0.0";
            yield return Shot("mismatch");
        }

        /// <summary>Render both roles and the live list from temporary loopback announcements.</summary>
        IEnumerator BrowseRooms()
        {
            Act(Op.Local);
            CheckLanRole(LanRole.Choose);
            yield return Shot("lan-choose");
            prefs.Language=1;
            yield return Shot("lan-choose-en");
            prefs.Language=0;
            Act(Op.LanJoin);
            CheckLanRole(LanRole.Join);
            yield return Shot("empty");
            var hosts=new Discovery[4];
            try
            {
                for(int i=0;i<hosts.Length;i++)
                {
                    hosts[i]=new Discovery(LanAdapter.Loopback,true);
                    var match=new Room((148_327+173_236*i).ToString(),i%2==1?Mode.Relay:Mode.Versus,Venue((i*2+3)%6),0);
                    for(int j=0;j<i && i%2==0;j++)
                        match.Dispatch(JsonUtility.ToJson(new Request {code=match.Code,join=true,courseCount=CourseSpec.Count,
                            peer=Guid.NewGuid().ToString("N")}),Now);
                    hosts[i].Announce(match,Wire.DefaultPort+i,Now);
                }
                yield return Shot("nearby");
                if(nearby.Count!=4) throw new InvalidOperationException("Expected four loopback announcements.");
                Act(Op.RoomPage,1);
                yield return Shot("list2");
                prefs.Language=1;
                Act(Op.RoomPage,0);
                yield return Shot("nearby-en");
            }
            finally { foreach(var host in hosts) host?.Dispose(); }
            yield return Shot("withdrawn");
            if(nearby.Count!=0 || deck.RoomPage!=0) throw new InvalidOperationException("Room withdrawal failed.");
            prefs.Language=0;
            Act(Op.Back);
            CheckLanRole(LanRole.Choose);
            Act(Op.LanHost);
            CheckLanRole(LanRole.Host);
            yield return Shot("lan-host");
            prefs.Language=1;
            yield return Shot("lan-host-en");
            prefs.Language=0;
            Act(Op.Visibility);
            Act(Op.HostRelay);
            if(page!=Page.Lobby || !Hosting || !inviteOnly || discovery!=null)
                throw new InvalidOperationException("Expected an invite-only team lobby.");
            yield return Shot("private");
            Act(Op.Leave);
            CheckLanRole(LanRole.Host);
            Act(Op.Back);
            CheckLanRole(LanRole.Choose);
            Act(Op.Back);
            if(page!=Page.Home) throw new InvalidOperationException("LAN role selection did not return to the dock.");
        }

        /// <summary>Run two or more independent clients through the same transport. Batch hosts accept loopback only.</summary>
        IEnumerator NetworkCheck(string host,string client)
        {
            testPilot=true;
            multiplier=Option("-tidespeed")==null?1:Mathf.Clamp(int.Parse(Option("-tidespeed")),1,5);
            int target=Option("-tideseats")==null?2:Mathf.Clamp(int.Parse(Option("-tideseats")),2,6);
            int bots=Option("-tidebots")==null?0:Mathf.Clamp(int.Parse(Option("-tidebots")),0,target-1);
            int heats=Option("-tideheats")=="2"?2:1;
            var role=host!=null?LanRole.Host:LanRole.Join;
            OpenLan(role);
            CheckLanRole(role);
            if(host!=null)
            {
                Act(host=="relay"?Op.HostRelay:Op.HostDuel);
                if(!Hosting) {Debug.LogError("TIDEBREAK_NET Host failed");Application.Quit(2);yield break;}
                for(int slot=target-bots;slot<target;slot++)
                    if(!room.ToggleBot(slot)) throw new InvalidOperationException("Invalid fixture bot slot.");
                Debug.Log($"TIDEBREAK_INVITE {server.Url} web={server.WebReady} target={target}");
            }
            else if(client=="discover")
            {
                double until=Now+12;
                bool Listed()=>nearby.Count==1 && nearby[0].Host=="127.0.0.1" &&
                    nearby[0].Seats==1+bots && nearby[0].Bots==bots;
                while(!Listed() && !discoveryFailed && Now<until) yield return null;
                if(!Listed())
                    throw new InvalidOperationException("Expected one discoverable loopback room.");
                if(captureRoot!=null) yield return Shot("nearby");
                Debug.Log($"TIDEBREAK_DISCOVERED course={nearby[0].Course} relay={nearby[0].Relay} seats={nearby[0].Seats} bots={nearby[0].Bots}");
                Act(Op.PickRoom,0);
            }
            else
            {
                if(!Wire.Address(client,out string endpoint,out _) || !endpoint.StartsWith("http://127.0.0.1:",StringComparison.Ordinal))
                { Debug.LogError("TIDEBREAK_NET Invalid loopback fixture");Application.Quit(2);yield break; }
                address=client;
                Act(Op.Join);
            }
            double deadline=Now+60+heats*420/multiplier,joined=-1,finished=-1;
            int heat=0;
            bool middle=false;
            var timer=new Stopwatch();
            while(Now<deadline)
            {
                timer.Restart();
                yield return null;
                if(!Online)
                {
                    // Only accept a host closure after recording the final authoritative heat locally.
                    if(host!=null || !ClosedResult || heat!=heats || finished<0 || page!=Page.Finish || !run.Race.Recap.Ready)
                    { Debug.LogError("TIDEBREAK_NET Left early "+problem);break; }
                    Capture("peer-closed");
                    Act(Op.Watch);
                    if(page!=Page.Replay) throw new InvalidOperationException("Lost replay after room closure.");
                    Act(Op.Back);
                    if(page!=Page.Finish || !ClosedResult) throw new InvalidOperationException("Lost posted result.");
                    Act(Op.Home);
                    if(page!=Page.Home) throw new InvalidOperationException("Unable to leave closed results.");
                    Debug.Log("TIDEBREAK_NET Closed after final result, replay and home verified");
                    yield break;
                }
                if(Hosting && room.Seats>=target && run==null)
                {
                    if(joined<0) {joined=Now;Debug.Log("TIDEBREAK_NET waiting seats="+room.Seats);Capture("host-lobby");}
                    if(Now-joined>=3 && Option("-tidewait")==null) StartRoom();
                }
                if(run!=null && run.Race.Time>12 && !middle)
                {
                    middle=true;Capture((Hosting?"host":"peer")+"-race");
                    Debug.Log($"TIDEBREAK_NET racing seat={run.Race.LocalId} time={run.Race.Time:F1} ping={peer?.Ping??0}");
                }
                if(run!=null && !run.Posted) finished=-1;
                if(run!=null && run.Posted)
                {
                    if(finished<0)
                    {
                        finished=Now;heat++;
                        var r=run.Race;
                        string order=string.Join(",",Array.ConvertAll(r.Order,p=>$"{p.Id}:{p.Finish:F3}"));
                        if(!r.Recap.Ready) throw new InvalidOperationException("Missing local crossing.");
                        Debug.Log($"TIDEBREAK_NET_COMPLETE {r.Mode} seat={r.LocalId} heat={heat} links={r.Links} order={order} tick={r.Ticks} course={r.Track.Id} bots={r.Grid.Bots} teams={string.Join(",",r.TeamLinks)}");
                        Capture((Hosting?"host":"peer")+"-finish");
                        if(heat<heats && !Hosting) Act(Op.Watch);
                    }
                    if(Now-finished>1.8 && heat<heats && Hosting) {StartRoom();middle=false;}
                    if(heat>=heats && Now-finished>(Hosting?2.1:2.6)) yield break;
                }
                if(timer.ElapsedMilliseconds<6) System.Threading.Thread.Sleep(5);
            }
            Debug.LogError("TIDEBREAK_NET Timed out"); Application.Quit(2);
        }
    }
}
#endif
