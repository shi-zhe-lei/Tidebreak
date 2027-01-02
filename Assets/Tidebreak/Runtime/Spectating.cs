using System;
using UnityEngine;
using Tidebreak.Net;
#if UNITY_STANDALONE || UNITY_EDITOR
using System.Collections.Generic;
using System.Net.Sockets;
#endif

namespace Tidebreak
{
    /// <summary>Viewer state stays outside the driver's race, preferences, score and network seat.</summary>
    public sealed partial class Regatta
    {
        WatchFeed audience;
        Race cameraRace;
        string watchAddress="";
        int watchPilot,watchView;
        bool followLead,watchOpen;
        internal int WatchingBoat=>watchPilot;
        internal int WatchingView=>watchView;
        internal bool InGrandstand=>audience!=null;
        bool CanWatchCrew=>Online && run!=null && run.Race.Me.Finish>0 && !run.Race.Finished;
        bool WatchForm=>LanMenu(LanRole.Watch) && audience==null;
        bool CanType=>!Browser && (CanBrowse || WatchForm);

        internal void TuneIn(string url)
        {
            if(!WatchForm || Browser && url!=Application.absoluteURL) return;
            if(!WatchFeed.Address(url,out _,out _)) {problem="address";return;}
            UnbindKeyboard();
            problem="";
            watchAddress=url;
            audience=new WatchFeed(url,Now);
            watchView=0;
            followLead=false;
        }

        void CloseFeed()
        {
            if(audience!=null && isActiveAndEnabled) StartCoroutine(audience.Leave());
            else audience?.Dispose();
            audience=null;
            cameraRace=null;
        }

        void ExitView(string error="")
        {
            if(audience==null)
            {
                cameraRace=null;
                page=Page.Race;
                return;
            }
            CloseFeed();
            ShowCourse(prefs.Course);
            if(error!="" || !Browser) {OpenLan(LanRole.Watch);problem=error;}
            else GoHome();
        }

        /// <summary>Only a new heat or a course change rebuilds the spectator's local world.</summary>
        void ReadView()
        {
            audience.Poll(Now);
            if(audience.Error!=null) {deck.RemoteRelease=audience.RemoteRelease;ExitView(audience.Error);return;}
            if(!audience.Connected) return;
            page=Page.Spectate;
            var next=audience.Race;
            if(next==cameraRace && Track==audience.Track) return;
            Track=audience.Track;
            cameraRace=next;
            Debug.Log($"TIDEBREAK_SPECTATE course={Track.Id} boats={next?.Pilots.Length??0}");
            watchPilot=next==null?0:audience.Last.source;
            world.Open(Track,next==null,next?.Mode==Mode.Story,next!=null && next.Challenges && !prefs.ChallengesOff);
        }

        /// <summary>Once the first boat finishes, keep the next live battle in view until the final standings.</summary>
        internal static int FrontBoat(Race race)
        {
            if(!race.Finished)
                foreach(var p in race.Order) if(p.Finish<=0) return p.Id;
            return race.Order[0].Id;
        }

        void FollowCrew()
        {
            if(!CanWatchCrew || page!=Page.Race) return;
            cameraRace=run.Race;
            watchPilot=FrontBoat(cameraRace);
            followLead=true;
            watchView=0;
            deck.Drive.Reset();
            page=Page.Spectate;
        }

        void DrawView(float dt)
        {
            var race=cameraRace;
            bool stalled=audience?.Stalled(Now)??(peer?.Stalled(Now)??false);
            int ping=audience?.Ping??peer?.Ping??0;
            if(race==null)
            {
                world.Ocean.MotionContext((int)page,false);
                world.Attract(dt,false,0);
                deck.WatchWaiting(Track,stalled,ping);
                return;
            }
            bool paused=audience?.Last.paused??false;
            bool running=!paused && !stalled && !race.Finished;
            if(followLead) watchPilot=FrontBoat(race);
            float countdown=audience?.Last.countdown??run.Countdown;
            float lead=running && countdown<=0 ? (audience?.Lead(Now)??peer?.Lead(Now)??run.Lead) : 0;
            world.Ocean.MotionContext((int)page,running);
            // Camera easing stays live even when the remote race clock is paused or complete.
            world.WatchFrame(race,watchPilot,watchView,dt,countdown,lead);
            deck.WatchHud(race,watchPilot,watchView,countdown,paused,stalled,ping,followLead);
        }

        void ViewAction(Op action,int step)
        {
            if(action==Op.Back) ExitView();
            else if(cameraRace!=null)
            {
                if(action==Op.WatchPilot && cameraRace.Pilots.Length>1)
                {
                    followLead=false;
                    watchPilot=Cycle(watchPilot,Math.Sign(step),cameraRace.Pilots.Length);
                }
                if(action==Op.WatchView) watchView=Cycle(watchView,Math.Sign(step),6);
                if(action==Op.WatchLead && cameraRace.Pilots.Length>1) followLead=!followLead;
            }
        }

        internal bool SharingRace
        {
            get {
#if UNITY_STANDALONE || UNITY_EDITOR
                return broadcaster!=null;
#else
                return false;
#endif
            }
        }

#if UNITY_STANDALONE || UNITY_EDITOR
        Harbour broadcaster;
        List<LanAdapter> shareAdapters;
        int shareDevice,watchHeat;
        RegattaRun lastShared;
        bool[,] watchQr;
        string shareIssue="";
        double copiedWatch;
        internal string PublicWatchUrl=>broadcaster?.Url??"";

        void ListShareAdapters()
        {
            if(SharingRace) return;
            shareIssue="";
            string current=shareAdapters==null?adapter:shareAdapters[shareDevice].Address.ToString();
            try { shareAdapters=testing?new List<LanAdapter>{LanAdapter.Loopback}:LanAdapter.Available(); }
            catch(Exception e) when(LanAdapter.Unavailable(e))
            {
                shareAdapters=new List<LanAdapter>{LanAdapter.Loopback};
                shareIssue="host";
            }
            shareDevice=string.IsNullOrEmpty(current) || current=="127.0.0.1" && !explicitLoopback ? 0 :
                Math.Max(0,shareAdapters.FindIndex(a=>a.Address.ToString()==current));
        }

        void ShowShare()
        {
            if(Browser || audience!=null || page!=Page.Pause && page!=Page.Lobby && page!=Page.Race && page!=Page.Finish) return;
            if(page==Page.Race) page=Page.Pause;
            if(!SharingRace) { shareAdapters=null;ListShareAdapters(); }
            deck.CancelMove();
            watchOpen=true;
        }

        /// <summary>A separate code, port and read-only transport prevent a viewer from joining as a pilot.</summary>
        void OpenBroadcast()
        {
            if(!watchOpen || SharingRace || shareAdapters==null) return;
            shareIssue="";
            string code=System.Security.Cryptography.RandomNumberGenerator.GetInt32(100_000,1_000_000).ToString();
            try
            {
                broadcaster=Harbour.ServeWatch(shareAdapters[shareDevice],WebFolder(),code);
            }
            catch(SocketException) {shareIssue="host";return;}
            catch(System.IO.IOException) {shareIssue="host";return;}
            catch(UnauthorizedAccessException) {shareIssue="host";return;}
            watchQr=LocalQr.Watch(broadcaster.Url);
            watchHeat=1;
            lastShared=run;
            PublishWatch();
        }

        void StopBroadcast()
        {
            broadcaster?.Shutdown();
            broadcaster=null;
            watchQr=null;
            copiedWatch=0;
            lastShared=null;
        }

        void PublishWatch()
        {
            if(watchOpen && page!=Page.Pause && page!=Page.Lobby && page!=Page.Finish) watchOpen=false;
            if(!SharingRace) return;
            if(broadcaster.Fault!=null)
            {
                StopBroadcast();
                shareIssue="host";
                return;
            }
            if(page==Page.Listening || page==Page.Finale || page==Page.Story || page==Page.Home)
            {
                StopBroadcast();
                return;
            }
            if(lastShared!=run) { lastShared=run;watchHeat++; }
            bool frozen=!Online && page!=Page.Race && run!=null && !run.Race.Finished;
            broadcaster.Publish(run,Track,watchHeat,frozen,Now);
        }

        void DrawShare()
        {
            deck.WatchShare(shareAdapters[shareDevice].Address.ToString(),shareAdapters.Count>1,
                PublicWatchUrl,watchQr,shareIssue,Now<copiedWatch,broadcaster?.WebReady??true,broadcaster?.Viewers??0);
        }

        void ShareCommand(Op action)
        {
            switch(action)
            {
                case Op.Back: watchOpen=false;break;
                case Op.WatchStart: OpenBroadcast();break;
                case Op.WatchStop: StopBroadcast();break;
                case Op.LanPrev: case Op.LanNext:
                    if(!SharingRace)
                    {
                        shareDevice=Cycle(shareDevice,action==Op.LanNext?1:-1,shareAdapters.Count);
                        shareIssue="";
                    }
                    break;
                case Op.RefreshRooms: ListShareAdapters();break;
                case Op.Copy:
                    if(SharingRace) { GUIUtility.systemCopyBuffer=broadcaster.Url;copiedWatch=Now+2; }
                    break;
            }
        }
#endif
    }
}
