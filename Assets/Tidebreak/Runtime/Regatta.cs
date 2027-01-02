using System;
using UnityEngine;
using static UnityEngine.Mathf;

[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("Tidebreak.PlayMode")]
[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("Tidebreak.EditMode")]

namespace Tidebreak
{
    /// <summary>Entry point for the shared desktop, Android and Web scene. Owns the route, clock and lifetime of a match.</summary>
    public sealed partial class Regatta : MonoBehaviour
    {
        public Course Track {get;private set;}
        public Camera Lens {get;private set;}
        internal Page ScreenPage=>page;
        internal RegattaRun Current=>run;
        internal Preferences Options=>prefs;
        readonly Course[] tracks=new Course[CourseSpec.Count];
        readonly Tour cup=new Tour();
        readonly Helm helm=new Helm();
        readonly Telemetry stats=new Telemetry();
#if UNITY_STANDALONE && !UNITY_EDITOR
        readonly DesktopWindow desktop=new DesktopWindow();
        readonly HangarPhoto photo=new();
#endif
        PhonePeer phone;
        double phoneNoticeUntil;
#if UNITY_STANDALONE && !UNITY_EDITOR
        bool leaving;
        double quitDeadline;

        /// <summary>Let the game loop deliver final LAN replies on a normal window close, without blocking it.</summary>
        bool PrepareQuit()
        {
            if(leaving) return Now>=quitDeadline || !Net.Harbour.Draining && Net.Departure.Sending==0;
            Disconnect(true);
            if(!Net.Harbour.Draining && Net.Departure.Sending==0) return true;
            leaving=true;
            quitDeadline=Now+1.65;
            Application.runInBackground=true;
            return false;
        }
#endif
        Flotilla world;
        Deck deck;
        Radio radio;
        Preferences prefs;
        RegattaRun run;
        Page page,returnTo;
        bool diagnostic,testing;
        Reply reply;
        float[] playback;
        float playbackTime,flyby,freezeTime;
        int beat;
        string personal;
        double Now=>Time.realtimeSinceStartupAsDouble;
        static bool Browser=>Application.platform==RuntimePlatform.WebGLPlayer;
        internal static bool Android=>Preferences.Android;
        static bool Desktop=>!Browser && !Android;
        Course Venue(int id)=>tracks[id]??=new Course(id);
        Mode EventMode=>prefs.Event switch {1=>Mode.Cup,2=>Mode.TimeTrial,_=>Mode.Sprint};

        void Awake()
        {
            testing=Application.isBatchMode;
#if UNITY_STANDALONE && !UNITY_EDITOR
            testing|=Option("-tideprofile")!=null;
#endif
            bool loadSettings=!testing;
#if UNITY_STANDALONE && !UNITY_EDITOR
            loadSettings|=Option("-tideprofile")=="hdr";
#endif
            prefs=loadSettings?Preferences.Load():new Preferences();
            if(Android)
            {
                helm.Touch=true;
                Application.runInBackground=false;
            }
            Lens=GetComponentInChildren<Camera>();
            world=new Flotilla(transform,Lens,prefs);
#if UNITY_STANDALONE && !UNITY_EDITOR
            if(Application.isBatchMode && Option("-tidetouch") is "phone" or "tablet")
            {
                TouchMetrics.CaptureLayout=Option("-tidetouch")=="tablet"?2:1;
                TouchMetrics.CaptureInset=Option("-tideinset") switch { "left"=>-1,"right"=>1,_=>0 };
                deck=new Deck(new Canvas2D(transform),prefs,android:true);
            }
            else
#endif
                deck=new Deck(transform,prefs);
            deck.Bind(world.Ocean);
            radio=new Radio(transform,prefs);
            prefs.ApplyDisplay(world.Ocean,loadSettings);
            GoHome();
            InitializeNetwork();
#if UNITY_STANDALONE && !UNITY_EDITOR
            Application.wantsToQuit+=PrepareQuit;
#endif
            if(Browser)
            {
                phone=PhonePeer.From(Application.absoluteURL);
                if(phone!=null) phone.Applied=change=>
                {
                    if(change=='Q' || change=='P') prefs.ApplyDisplay(world.Ocean,false);
                    Save();
                };
            }
            stats.Reset();
            Debug.Log($"TIDEBREAK_BOOT {Track.Spec.Code} {Track.Length}m {SystemInfo.graphicsDeviceName} hdr={Horizon.HdrAvailable}");
        }

        void Save()
        {
            if(!testing) prefs.Save();
        }

        void ShowCourse(int id)
        {
            Track=Venue(id);
            world.Open(Track,true);
            float best=PlayerPrefs.GetFloat(RegattaRun.RecordKey(EventMode,id),0);
            personal=best>0?"PB  "+Deck.Timecode(best):"";
        }

        void GoHome()
        {
            Disconnect(true);
            reply=null;playback=null;run=null;
            page=Page.Home;
            ShowCourse(prefs.Course);
            stats.Reset();
        }

        /// <summary>Give the visual and audio systems a single subscription to each physics event.</summary>
        void JoinRace(RegattaRun next)
        {
            run=next;
            watchOpen=false;
            cameraRace=null;
            deck.ResetTraffic();
            Track=run.Race.Track;
            page=Page.Race;flyby=0;
            world.Open(Track,false,run.Story!=null,run.Race.Challenges && !prefs.ChallengesOff);
            run.Stamp=()=>{if(!prefs.ChallengesOff) radio.Stamp();};
            run.Event=kind=>{world.Feedback(kind);radio.Feedback(kind,Mathf.Abs(run.Race.Me.Strike));};
            run.Beep=radio.Tick;
            run.Listen=radio.Clue;
            if(run.Countdown>2) radio.Tick(3);
            stats.Reset();
            Debug.Log($"TIDEBREAK_START {run.Race.Mode} course={Track.Id} pilots={run.Race.Pilots.Length} seat={run.Race.LocalId}");
        }

        void Launch(Mode mode,int id)
        {
            var race=new Race(Venue(id),mode,prefs.Skin,prefs.Class,challenges:!prefs.ChallengesOff);
            JoinRace(new RegattaRun(race,!testing));
        }

        void Finish()
        {
            run.Post(cup,!testing);
            page=Page.Finish;
            if(run.Story!=null && !run.Story.Heard) radio.Clue(run.Story.Chapter);
            var race=run.Race;
            run.NewStampBest=prefs.RememberStamps(race);
            if(run.NewStampBest) Save();
            Debug.Log($"TIDEBREAK_FINISH {race.Mode} course={Track.Id} seat={race.LocalId} time={race.Me.Finish:F3} gates={race.Me.Gates} links={race.Links} ticks={race.Ticks}");
        }

        void Brief(int chapter)
        {
            prefs.Chapter=chapter;reply=null;playback=null;
            run=null;page=Page.Story;
            ShowCourse(chapter);
            Save();
        }

        void SignOff(string saved)
        {
            prefs.Reply=saved; prefs.StoryDone=true;
            reply=null; playback=null;
            page=Page.Finale;Save();
        }

        void ListenBack()
        {
            if(playback!=null) return;
            playback=Reply.Read(prefs.Reply);
            playbackTime=0;beat=0;
        }

        void RadioTime(float dt)
        {
            if(page==Page.Listening)
            {
                reply.Tick(dt);
                if(reply.Complete) SignOff(reply.Save());
            }
            if(page!=Page.Finale || playback==null) return;
            playbackTime+=dt;
            while(beat<playback.Length && playback[beat]<=playbackTime) {radio.Cup();beat++;}
            if(playbackTime>=Story.Duration) playback=null;
        }

        /// <summary>Live LAN matches keep running under a menu. Solo pause freezes the race and its wake.</summary>
        void Simulate(float dt,Controls input)
        {
            bool live=page==Page.Race;
            if(!live) input=default;
            if(Online) PollNetwork(dt,input);
            else if(live && run!=null) run.Advance(dt,input);
            if(run!=null && run.Race.Finished && !run.Posted) Finish();
            if(page==Page.Replay)
            {
                var clip=run.Race.Recap;
                if(!clip.Paused)
                {
                    int serial=clip.Me.EventSerial;
                    clip.Seek(clip.Clock+dt);
                    if(clip.Me.EventSerial!=serial) radio.Feedback(clip.Me.LastEvent);
                    if(clip.Clock>=FinishReplay.Duration && (freezeTime+=dt)>.55f) page=Page.Finish;
                }
            }
            RadioTime(dt);
        }

        void Draw(float dt)
        {
            if(page==Page.Spectate)
            {
                DrawView(dt);
                if(helm.PadCursor) deck.CursorMark();
                deck.End();
                bool active=cameraRace!=null && !cameraRace.Finished && !(audience?.Last.paused??false) &&
                    !(audience?.Stalled(Now)??peer?.Stalled(Now)??false);
                radio.Mix(dt,null,active,false,cameraRace?.Pilots[watchPilot]);
                return;
            }
            var clip=page==Page.Replay?run.Race.Recap:null;
            world.Ocean.MotionContext((int)page,page==Page.Race || clip!=null && !clip.Paused);
            if(clip!=null) world.ReplayFrame(clip);
            else if(run!=null)
            {
                float advance=(page==Page.Race || Online && !run.Race.Finished)?dt:0;
                if(peer!=null && peer.Stalled(Now)) advance=0;
                float lead=run.Countdown>0 || run.Race.Finished?0:peer!=null?peer.Lead(Now):run.Lead;
                if(run.Race.Finished) flyby+=dt;
                float t=run.Race.Time+lead+3-run.Countdown+flyby;
                var ghost=prefs.ShowGhost(run.Race.Mode)?run.Ghost:null;
                world.RaceFrame(run.Race,t,advance,run.Countdown,ghost,lead);
            }
            else world.Attract(dt,page==Page.Hangar,page==Page.Hangar?deck.HangarTurn(helm.Drag,helm.Held):helm.Drag,helm.Held,deck.Detail);
#if UNITY_STANDALONE || UNITY_EDITOR
            if(watchOpen) DrawShare();
            else
#endif
            switch(page)
            {
                case Page.Atlas: deck.Atlas(tracks);break;
                case Page.Home: deck.Home(Track,Time.unscaledTime,personal,phone);break;
                case Page.Phone: deck.PhonePanel(phone);break;
                case Page.Race:
                    deck.RaceHud(run,world,cup,helm.Touch,false);
                    if(CanWatchCrew) deck.FinishedEarly();
                    else if(helm.Touch) deck.TouchPad(run.Race.Me.Energy,run.Race.Me.Boost);
                    if(peer!=null && peer.Stalled(Now)) deck.Reconnecting();
                    break;
                case Page.Pause: deck.Paused(Online,run,Desktop,SharingRace);break;
                case Page.Replay: deck.ShowReplay(clip,run.Race);break;
                case Page.Finish:
                    if(run.Story!=null) deck.Briefing(run.Story.Chapter,run);
                    else deck.Result(run,cup,Hosting,Hosting && !room.CanReconfigure,ClosedResult);
                    break;
                case Page.Hangar:
                    deck.Garage();
#if UNITY_STANDALONE && !UNITY_EDITOR
                    if(!helm.Touch) deck.PhotoStatus(photo);
#endif
                    break;
                case Page.Manual: deck.Manual(helm.Touch);break;
                case Page.Event: deck.EventList();break;
                case Page.Setting: deck.Settings(run?.Race.Mode??EventMode);break;
                case Page.Story: deck.Briefing(prefs.Chapter);break;
                case Page.Listening: case Page.Finale: deck.Epilogue(reply,prefs.Reply,playback!=null,playbackTime);break;
                case Page.Exit: deck.ExitPrompt();break;
                case Page.Lan: case Page.Lobby: DrawNetwork();break;
            }
            if(!watchOpen && SharingRace && (page==Page.Race || page==Page.Finish)) deck.OnAir(page==Page.Race);
            if(!watchOpen && page!=Page.Replay && page!=Page.Atlas && (page==Page.Race || page==Page.Home || page==Page.Hangar || !deck.IsCompact))
                deck.Stats(stats,world.Ocean,peer?.Ping??(Hosting?0:-1),page==Page.Race);
            if(phone!=null && page!=Page.Phone && page!=Page.Home && phone.Active)
                deck.PhoneStatus(phone,page==Page.Race);
            if(phone!=null && !phone.Active && page!=Page.Phone && Now<phoneNoticeUntil)
                deck.PhoneEnded(phone.Message);
            if(helm.PadCursor) deck.CursorMark();
            deck.End();
            radio.Mix(dt,run,page==Page.Race && run!=null || clip!=null && !clip.Paused,
                page==Page.Listening || page==Page.Finale || clip!=null && clip.Paused,clip?.Me);
        }

        void Update()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if(suspended) return;
            KeepAwake(page==Page.Race || page==Page.Spectate || page==Page.Replay || Online);
#endif
            float dt=Min(.2f,Time.unscaledDeltaTime);
#if UNITY_STANDALONE && !UNITY_EDITOR
            if(leaving)
            {
                if(PrepareQuit()) Application.Quit();
                return;
            }
            if(!testing && Application.isFocused) desktop.Observe(Now);
            photo.Poll();
            if(!testing && page==Page.Hangar && UnityEngine.InputSystem.Keyboard.current?.f9Key.wasPressedThisFrame==true)
                photo.Toggle(Lens,transform);
#endif
#if UNITY_STANDALONE || UNITY_EDITOR
            if(mobileIdle) { MobileTick(dt);return; }
#endif
            if(!testing) prefs.UpdateRate();
            stats.Tick(prefs.Stats==2);
            helm.Read(dt,page==Page.Race);
            if(helm.Click || helm.Accept || helm.Jump || helm.Control.Throttle ||
               Mathf.Abs(helm.Control.Steer)>.02f || helm.Sound) radio.Activate();
            // A keyboard dismissal must not also accept the invitation or close the form below it.
            bool editing=inviteKeyboard!=null;
            if(TouchMetrics.Mobile && !helm.PadCursor) helm.Touch=true;
            // Hide the last finger's hover highlight once it has lifted, including after changing pages.
            var pointer=helm.Touch && !helm.Held && !helm.Click && !helm.PadCursor?new Vector2(-1,-1):helm.Point;
            deck.Begin(pointer,helm.Click && !editing,helm.Touch || TouchMetrics.Mobile);
            var input=helm.Control;
            if(helm.Touch && (Application.isFocused || Application.isBatchMode) && page==Page.Race && !CanWatchCrew) deck.ReadTouch(ref input);
            else deck.Drive.Reset();
            if(diagnostic) TestInput(ref input,ref dt);
            if(phone?.Active==true)
            {
                phone.Tick(Now,prefs);
                if(!phone.Active) phoneNoticeUntil=Now+4;
            }
            HandleAddress();
            if(audience!=null) ReadView();
            else Simulate(dt,input);
#if UNITY_STANDALONE || UNITY_EDITOR
            PublishWatch();
#endif
            Draw(dt);
            if(!editing) Commands();
            if(deck.Command!=Op.None)
            {
                if(deck.Command!=Op.Pick || page!=Page.Listening) radio.Click();
                Act(deck.Command,deck.Value);
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        bool suspended,awake;

        void KeepAwake(bool active)
        {
            if(awake==active) return;
            awake=active;
            Screen.sleepTimeout=active?SleepTimeout.NeverSleep:SleepTimeout.SystemSetting;
        }

        /// <summary>Pause solo play and release the discovery receiver, but keep short LAN app switches
        /// (such as sharing a copied invite) subject to the same heartbeat timeouts as other clients.</summary>
        void OnApplicationPause(bool paused)
        {
            if(suspended==paused || deck==null) return;
            suspended=paused;
            deck.Drive.Reset();
            if(paused)
            {
                KeepAwake(false);
                UnbindKeyboard();
                if(!Online && page==Page.Race) page=Page.Pause;
                if(page==Page.Replay) run.Race.Recap.Paused=true;
                if(CanBrowse) StopDiscovery();
                Save();
            }
            else
            {
                prefs.UpdateRate(true);
                stats.Reset();
                if(CanBrowse || LanMenu(LanRole.Host)) OpenLan(NetworkRole);
            }
        }
#endif

        void OnApplicationFocus(bool focused)
        {
            if(!focused) deck?.Drive.Reset();
#if UNITY_STANDALONE || UNITY_EDITOR
            if(mobileIdle) { MobilePacing(focused);return; }
#endif
            if(focused && !testing) prefs?.UpdateRate(true);
            if(!focused && !testing && !Online && page==Page.Race) page=Page.Pause;
        }

        void OnDestroy()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            KeepAwake(false);
#endif
#if UNITY_STANDALONE && !UNITY_EDITOR
            Application.wantsToQuit-=PrepareQuit;
#endif
            phone?.Dispose();
            Disconnect(false);
            UnbindKeyboard();
            #if UNITY_STANDALONE && !UNITY_EDITOR
            photo.Dispose();
#endif
            deck?.Dispose();world?.Dispose();
        }

        partial void TestInput(ref Controls input,ref float dt);
    }
}
