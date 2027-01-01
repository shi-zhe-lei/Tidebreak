#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using System.Diagnostics;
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
            if(level!=null || captureRoot!=null)
            {
                if(captureRoot!=null) Directory.CreateDirectory(captureRoot);
                surface=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                surface.antiAliasing=level=="0"?1:level=="1"?2:4;surface.Create();
                Lens.targetTexture=surface;
            }
            yield return null;
            if(Option("-tideadapters")!=null)
                Debug.Log("TIDEBREAK_LAN adapters="+(LanAdapter.Available().Count-1));
            else if(film!=null) yield return RecordPreview(film);
            else if(host!=null || client!=null) yield return NetworkCheck(host,client);
            else if(level!=null) yield return Benchmark(int.Parse(level));
            else if(captureRoot!=null && Option("-tidegraphics")!=null) yield return GraphicsCheck();
            else if(captureRoot!=null && Option("-tidewater")!=null) yield return WaterCheck();
            else if(captureRoot!=null && Option("-tidecraft")!=null) yield return InspectCraft();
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
            prefs.Quality=Mathf.Clamp(int.Parse(Option("-tideprofile")),0,3);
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
            while(Now-start<12) {yield return end;frames++;}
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
            Debug.Log($"TIDEBREAK_PROFILE {Screen.width}x{Screen.height} quality={prefs.Quality} mode={Screen.fullScreenMode} cap={cap} frames={frames} elapsed={duration:F2} fps={frames/duration:F1} p99ms={stats.Tail:F2} cpu={stats.Cpu:F2} gpu={stats.Gpu:F2} run={run.Race.Time:F2} displayHDR={Horizon.HdrActive}");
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
            Act(Op.Display,3);
            yield return Shot("advanced");
            for(int row=0;row<(int)Effect.Count;row++)
            {
                var effect=(Effect)row;
                bool initial=prefs.Enabled(effect);
                deck.Row=row;
                Act(Op.Tune,row+1);
                yield return null;
                if(initial==prefs.Enabled(effect) || !prefs.Pinned(effect))
                    throw new InvalidOperationException($"Graphics toggle failed: {effect}");
                if(effect==Effect.Reflection && prefs.Enabled(effect)!=(world.Ocean.MirrorWidth>0))
                    throw new InvalidOperationException("Mirror allocation did not follow the switch");
                Render();
            }
            yield return Shot("individual");
            Act(Op.Display,0);
            int choices=prefs.GraphicsValues;
            for(int i=0;i<4;i++)
            {
                Act(Op.Tune,1);
                yield return null;
                if(prefs.GraphicsValues!=choices || prefs.GraphicsOverrides!=(1<<(int)Effect.Count)-1)
                    throw new InvalidOperationException("Preset discarded an individual setting");
                Render();
            }
            Act(Op.Display,3);
            Act(Op.Tune,(int)Effect.Count+1);
            yield return Shot("restored");
            if(prefs.GraphicsOverrides!=0 || prefs.GraphicsValues!=0 ||
                prefs.Enabled(Effect.Reflection)!=(world.Ocean.MirrorWidth>0))
                throw new InvalidOperationException("Graphics reset failed");
            Act(Op.Back);
            Act(Op.Start);
            Seek(5.15f);
            yield return Shot("race");
            Debug.Log($"TIDEBREAK_GRAPHICS toggles={(int)Effect.Count} presets=4 reset=ok course={Track.Id}");
        }

        IEnumerator Benchmark(int preset)
        {
            prefs.Quality=Mathf.Clamp(preset,0,3);
            prefs.Stats=2;world.Ocean.SetQuality(prefs.Quality);
            Act(Op.Start); run.Countdown=0;testPilot=true;
            var end=new WaitForEndOfFrame();
            var sample=new Texture2D(6,6,TextureFormat.RGB24,false);
            Color32 last=default;int changed=0;
            void Fence()
            {
                var original=RenderTexture.active;
                RenderTexture.active=surface;
                sample.ReadPixels(new Rect(surface.width/2,surface.height/2,6,6),0,0,false);
                var colour=(Color32)sample.GetPixel(3,3);
                if(!colour.Equals(last)) changed++;
                last=colour;
                RenderTexture.active=original;
            }
            for(int i=0;i<96;i++) {yield return end;Render();if(i%4==3) Fence();}
            stats.Reset();
            int n=0; changed=0;
            var clock=Stopwatch.StartNew();
            while(clock.Elapsed.TotalSeconds<12 || n%4!=0)
            {
                yield return end; Render();n++;
                if(n%4==0) Fence();
            }
            clock.Stop();
            Destroy(sample);
            if(changed<12) throw new InvalidOperationException("No changing image from GPU readback.");
            Debug.Log($"TIDEBREAK_BENCH {Screen.width}x{Screen.height} scale={world.Ocean.RenderScale:F2} mirror={world.Ocean.MirrorWidth} quality={prefs.Quality} msaa={surface.antiAliasing} changed={changed} frames={n} elapsed={clock.Elapsed.TotalSeconds:F2} fps={n/clock.Elapsed.TotalSeconds:F1} p99ms={stats.Tail:F2} cpu={stats.Cpu:F2} gpu={stats.Gpu:F2} run={run.Race.Time:F1}");
            Capture("bench"+preset);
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
                if(!Online) {Debug.LogError("TIDEBREAK_NET Left early "+problem); break;}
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
