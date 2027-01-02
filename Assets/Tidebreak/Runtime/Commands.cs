using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    public sealed partial class Regatta
    {
        static int Cycle(int n,int step,int count)=>(n+step+count)%count;
        void Fullscreen()
        {
            if(Android) return;
#if UNITY_STANDALONE && !UNITY_EDITOR
            desktop.Toggle(Now);
#else
            // WebGL delegates sizing to the browser's canvas and its current pixel density.
            Screen.fullScreen=!Screen.fullScreen;
#endif
        }

        /// <summary>A desktop can share the solo game as well as host or join a race.</summary>
        internal static Op LanCommand(LanRole role,bool browser,int direction,bool confirm,ref int focus,bool android=false)
        {
            if(role==LanRole.Join) return confirm?Op.Join:Op.None;
            if(role==LanRole.Watch) return confirm?Op.WatchConnect:Op.None;
            if(role==LanRole.Mobile || browser && role==LanRole.Host) return Op.None;
            if(browser) focus=1;
            else if(direction!=0) focus=Cycle(focus,direction,role==LanRole.Choose?(android?3:4):2);
            if(!confirm) return Op.None;
            if(role==LanRole.Choose) return focus==0?Op.LanHost:focus==1?Op.LanJoin:focus==2 && !android?Op.Mobile:Op.Spectate;
            return focus==0?Op.HostDuel:Op.HostRelay;
        }

        /// <summary>Translate keyboard and gamepad shortcuts through the same actions as pointer clicks.</summary>
        void Commands()
        {
            if(nickname.Editing)
            {
                if(!Composing && helm.Back) deck.Choose(Op.Back);
                else if(!Composing && helm.Accept) deck.Choose(Op.SaveName);
                return;
            }
            if(CanEditName && UnityEngine.InputSystem.Keyboard.current?.f2Key.wasPressedThisFrame==true)
            { deck.Choose(Op.EditName);return; }
            if(helm.Stats) { prefs.Stats=(prefs.Stats+1)%3; Save(); }
            if(watchOpen)
            {
                if(helm.Back || helm.Broadcast) deck.Choose(Op.Back);
                else if(helm.Accept) deck.Choose(SharingRace?Op.Copy:Op.WatchStart);
                else if(helm.Left || helm.Right) deck.Choose(helm.Left?Op.LanPrev:Op.LanNext);
                else if(helm.Tab) deck.Choose(Op.RefreshRooms);
                return;
            }
            if(helm.Broadcast && Desktop && (page==Page.Lobby || page==Page.Pause || page==Page.Race || page==Page.Finish))
                deck.Choose(Op.WatchOpen);
            if(helm.Sound && page!=Page.Lan) deck.Choose(Op.Mute);
            if(helm.Expand && Desktop) deck.Choose(Op.Expand);
            if(helm.Back || helm.Pause && (page==Page.Race || page==Page.Pause)) deck.Choose(Op.Back);
            if(helm.Ghost && (page==Page.Event || page==Page.Race || page==Page.Pause) &&
               GhostRecords.Allowed(run?.Race.Mode??EventMode)) deck.Choose(Op.Ghost);
            int side=helm.Left?-1:helm.Right?1:0;
            int vertical=helm.Up?-1:helm.Down?1:0;
            bool ok=helm.Accept;
            switch(page)
            {
                case Page.Atlas:
                    if(helm.Tab) deck.Choose(Op.Back);
                    if(side!=0 || vertical!=0)
                        deck.ChartFocus=Cycle(deck.ChartFocus,side+vertical*deck.ChartColumns,CourseSpec.Count);
                    if(ok) deck.Choose(Op.SelectCourse,deck.ChartFocus);
                    break;
                case Page.Home:
                    if(helm.Tab) deck.Choose(Op.Atlas);
                    if(ok) deck.Choose(Op.Start);
                    if(side!=0) deck.Choose(side>0?Op.NextCourse:Op.PreviousCourse);
                    break;
                case Page.Spectate:
                    if(side!=0) deck.Choose(Op.WatchPilot,side);
                    else if(vertical!=0 || helm.Camera) deck.Choose(Op.WatchView,vertical==0?1:vertical);
                    else if(helm.Tab) deck.Choose(Op.WatchLead);
                    break;
                case Page.Race:
                    if(ok && CanWatchCrew) deck.Choose(Op.WatchCrew);
                    if(helm.Camera) deck.Choose(Op.Camera);
                    if(helm.Auto && !Online) deck.Choose(Op.Assist);
                    break;
                case Page.Pause: if(ok) deck.Choose(Op.Resume);break;
                case Page.Exit: if(ok) deck.Choose(Op.Quit);break;
                case Page.Event:
                    if(vertical!=0) deck.Choose(Op.Pick,Cycle(prefs.Event,vertical,3));
                    if(side!=0 && prefs.Event!=2) deck.Choose(Op.Difficulty,side);
                    if(ok) deck.Choose(Op.Back);
                    break;
                case Page.Hangar:
                    if(vertical!=0 || helm.Tab) deck.Choose(Op.Inspect,Cycle(deck.Detail,helm.Tab?1:vertical,4));
                    if(side!=0) deck.Choose(Op.Pick,Cycle(prefs.Skin,side,6));
                    if(ok) deck.Choose(Op.Back);
                    break;
                case Page.Setting:
                    if(deck.Tab==3 && deck.Reading)
                    {
                        if(ok || helm.Info || helm.Tab) deck.Choose(Op.Back);
                        else if(vertical!=0) deck.Choose(Op.Browse,vertical);
                        else if(side!=0) deck.Choose(Op.Tune,side*(deck.Row+1));
                        break;
                    }
                    int count=deck.Tab==0?(Android?3:Horizon.HdrActive?8:6):deck.Tab==1?3:deck.TouchSettings?9:8;
                    if(helm.Tab) { deck.Choose(deck.Tab==3?Op.About:Op.Display,(deck.Tab+1)%5);break; }
                    if(deck.Tab==4) { if(ok) deck.Choose(Op.Back);break; }
                    if(deck.Tab==3)
                    {
                        if(helm.Info && deck.Row<(int)Effect.Count) { deck.Choose(Op.Guide,deck.Row);break; }
                        if(helm.GroupStep!=0) deck.SelectGroup(deck.Group+helm.GroupStep);
                        if(vertical!=0) deck.MoveChoice(vertical);
                        if(side!=0 || ok) deck.Choose(Op.Tune,(side<0?-1:1)*(deck.Row+1));
                        break;
                    }
                    if(vertical!=0) deck.Row=Cycle(deck.Row,vertical,count);
                    if(side!=0) deck.Choose(Op.Tune,side*(deck.Row+1));
                    if(ok) deck.Choose(Op.Back);
                    break;
                case Page.Story: if(ok) deck.Choose(Op.PlayStory);break;
                case Page.Manual: if(ok) deck.Choose(Op.Back);break;
                case Page.Finish:
                    if(helm.Replay && run.Race.Recap?.Ready==true) {deck.Choose(Op.Watch);break;}
                    if(!ok) break;
                    if(ClosedResult) {deck.Choose(Op.Home);break;}
                    if(run.Story!=null) deck.Choose(run.Story.Chapter==2?Op.Reply:Op.Next);
                    else if(run.Race.Mode==Mode.Cup && cup.Leg<2) deck.Choose(Op.Next);
                    else if(!Online || Hosting && room.CanStart) deck.Choose(Op.Retry);
                    break;
                case Page.Replay:
                    if(helm.Replay) deck.Choose(Op.Watch);
                    if(helm.Camera) deck.Choose(Op.Cut);
                    if(helm.Jump && !helm.PadCursor || ok) deck.Choose(Op.Freeze);
                    if(side!=0) deck.Choose(Op.Seek,RoundToInt(run.Race.Recap.Clock*1_000)+side*250);
                    break;
                case Page.Listening: if(helm.Jump || ok) deck.Choose(Op.Pick);break;
                case Page.Finale: if(ok) deck.Choose(Op.Home);break;
                case Page.Lan:
                    if(!Online)
                    {
                        var command=LanCommand(NetworkRole,Browser,side!=0?side:vertical,ok,ref deck.LanFocus,Android);
                        if(command!=Op.None) deck.Choose(command);
                    }
                    break;
                case Page.Lobby:
                    if(ok && Hosting && room.CanStart && deck.ReadyToLaunch && deck.CurrentGrid(room.Grid))
                        deck.Choose(Op.BeginRoom);
                    break;
            }
        }

        void Back()
        {
            switch(page)
            {
                case Page.Phone: page=Page.Home;break;
                case Page.Atlas: page=Page.Home;break;
                case Page.Home: if(!Browser) page=Page.Exit; break;
                case Page.Race: page=Page.Pause;break;
                case Page.Pause: page=Page.Race;break;
                case Page.Replay: page=Page.Finish;break;
                case Page.Setting: if(deck.Reading) deck.CloseGuide();else page=returnTo;break;
                case Page.Listening: reply=null; page=Page.Finish;break;
                case Page.Lan:
                    if(NetworkRole==LanRole.Choose) {GoHome();break;}
#if UNITY_STANDALONE || UNITY_EDITOR
                    if(NetworkRole==LanRole.Mobile) {BackFromMobile();break;}
#endif
                    if(NetworkRole==LanRole.Watch)
                    {
                        CloseFeed();
                        if(Browser) { GoHome();break; }
                        OpenLan();
                        deck.LanFocus=Android?2:3;
                        break;
                    }
                    if(peer!=null) Disconnect(true);
                    OpenLan();
                    break;
                case Page.Lobby: if(deck.MovingSeat) deck.CancelMove(); else LeaveLobby();break;
                case Page.Finish: if(Online) LeaveLobby(); else GoHome();break;
                default: GoHome();break;
            }
        }

        internal static int GraphicsRow(int row,int horizontal,int vertical)
        {
            if(horizontal!=0) row^=1;
            return Cycle(row,2*vertical,(int)Effect.Count+1);
        }

        void Tune(int change)
        {
            int step=change>0?1:-1;
            int row=Abs(change)-1;
            switch(deck.Tab)
            {
                case 0:
                    if(Android)
                    {
                        if(row>2) return;
                        if(row==2) row=4; // Telemetry follows quality and frame limit on Android.
                    }
                    switch(row)
                    {
                        case 0: prefs.Quality=Cycle(prefs.Quality,step,Preferences.Presets); break;
                        case 1:
                            if(Browser||prefs.VSync) return;
                            prefs.StepLimit(step);break;
                        case 2: if(Browser) return; prefs.VSync=!prefs.VSync;break;
                        case 3:
                            if(!Horizon.HdrAvailable && !Horizon.HdrActive) return;
                            prefs.HdrDisabled=Horizon.HdrActive; break;
                        case 4: prefs.Stats=Cycle(prefs.Stats,step,3);break;
                        case 5: Fullscreen();break;
                        case 6: if(Horizon.HdrActive) prefs.Peak=Cycle(prefs.Peak,step,Preferences.Peaks.Length);break;
                        case 7: if(Horizon.HdrActive) prefs.White=Cycle(prefs.White,step,Preferences.Whites.Length);break;
                    }
                    if(row<4) prefs.ApplyDisplay(world.Ocean,row==3);
                    break;
                case 3:
                    prefs.ChangeEffect(row,step);
                    GraphicsSupport.RetrySelection(prefs,(Effect)row);
                    world.Ocean.SetQuality(prefs.Quality);
                    break;
                case 1:
                    if(row==0) prefs.Muted=!prefs.Muted;
                    if(row==1) prefs.Music=Clamp(prefs.Music+step,0,10);
                    if(row==2) prefs.Fx=Clamp(prefs.Fx+step,0,10);
                    break;
                case 2:
                    switch(row)
                    {
                        case 0: prefs.Language=1-prefs.Language;break;
                        case 1: prefs.View=Cycle(prefs.View,step,4);break;
                        case 2: prefs.LessMotion=!prefs.LessMotion;world.Ocean.SetQuality(prefs.Quality);break;
                        case 3: prefs.Hint=!prefs.Hint;break;
                        case 4: prefs.Class=Cycle(prefs.Class,step,Race.SkillCount);break;
                        case 5: prefs.Bearings=(BearingMode)Cycle((int)prefs.Bearings,step,3);break;
                        case 6:
                            prefs.ChallengesOff=!prefs.ChallengesOff;
                            if(run!=null)
                            {
                                run.Race.SetChallenges(!prefs.ChallengesOff);
                                world.SetChallenges(run.Race.Challenges && !prefs.ChallengesOff);
                                run.StampNotice=0;
                            }
                            break;
                        case 7: SwitchGhost(); return;
                        case 8: prefs.DriveStyle=Cycle(prefs.DriveStyle,step,3);deck.Drive.Reset();break;
                    }
                    break;
            }
            Save();
        }

        void SwitchGhost()
        {
            var mode=run?.Race.Mode??EventMode;
            if(!GhostRecords.Allowed(mode)) return;
            prefs.ToggleGhost(mode);
            if(run!=null) run.GhostNotice=1.1f;
            Save();
        }

        void Retry()
        {
            if(ClosedResult) return;
            if(Online) {StartRoom();return;}
            var mode=run.Race.Mode;
            if(mode==Mode.Cup && run.Posted) cup.Start(cup.First);
            Launch(mode,mode==Mode.Cup?cup.Venue:Track.Id);
        }

        /// <summary>One owner for transitions. Single-player records never pass through the LAN state machine.</summary>
        internal void Act(Op action,int value=0)
        {
            if(nickname?.Editing==true) {NameAction(action);return;}
#if UNITY_STANDALONE || UNITY_EDITOR
            if(LanMenu(LanRole.Mobile) && MobileAction(action)) return;
            if(watchOpen) { ShareCommand(action);return; }
            if(action==Op.WatchOpen) {ShowShare();return;}
#endif
            if(page==Page.Spectate && action!=Op.Mute && action!=Op.Expand && action!=Op.Home)
            { ViewAction(action,value);return; }
            switch(action)
            {
                case Op.Back: Back();break;
                case Op.Home: GoHome();break;
                case Op.Close: page=Page.Exit;break;
                case Op.Quit: if(!Browser) Application.Quit();break;
                case Op.Start:
                    if(EventMode==Mode.Cup) cup.Start(prefs.Course);
                    Launch(EventMode,prefs.Course);break;
                case Op.Atlas:
                    for(int i=0;i<tracks.Length;i++) Venue(i);
                    deck.ChartFocus=prefs.Course;
                    page=Page.Atlas;break;
                case Op.SelectCourse:
                    if(value<0 || value>=tracks.Length) break;
                    prefs.Course=value;GoHome();Save();break;
                case Op.PreviousCourse: case Op.NextCourse:
                    prefs.Course=Cycle(prefs.Course,action==Op.NextCourse?1:-1,CourseSpec.Count);
                    ShowCourse(prefs.Course);Save();break;
                case Op.Manual: page=Page.Manual; break;
                case Op.Hangar: deck.Detail=0;page=Page.Hangar;break;
                case Op.Inspect: deck.Detail=Clamp(value,0,3);break;
                case Op.Guide: deck.OpenGuide(value);break;
                case Op.CopyMetal: if(page==Page.Setting && deck.Tab==3) deck.CopyMetal();break;
                case Op.Browse: deck.BrowseGuide(value);break;
                case Op.About:
                    if(page==Page.Home) {returnTo=page;page=Page.Setting;}
                    if(page==Page.Setting) {deck.CloseGuide();deck.Tab=4;deck.Row=0;}
                    break;
                case Op.Settings: deck.CloseGuide();deck.Tab=deck.Row=0; returnTo=page;page=Page.Setting;break;
                case Op.Display:
                    deck.CloseGuide();deck.Tab=Min(value,3);deck.Row=0;
                    if(value>=3) deck.SelectGroup(value-3);
                    break;
                case Op.Tune: Tune(value);break;
                case Op.Mute: prefs.Muted=!prefs.Muted;Save();break;
                case Op.Expand: Fullscreen();break;
                case Op.Event: page=Page.Event; break;
                case Op.Difficulty: prefs.Class=Cycle(prefs.Class,value,Race.SkillCount);Save();break;
                case Op.Pick:
                    if(page==Page.Listening) {if(reply.Tap()) radio.Cup();break;}
                    if(page==Page.Event) {prefs.Event=value;ShowCourse(prefs.Course);}
                    else if(page==Page.Hangar) prefs.Skin=value;
                    Save();break;
                case Op.Ghost: SwitchGhost();break;
                case Op.Camera: prefs.View=(prefs.View+1)%4;Save();break;
                case Op.Assist: if(!Online && page==Page.Race) run.Auto=!run.Auto;break;
                case Op.Pause: page=Page.Pause;break;
                case Op.Resume: page=Page.Race;break;
                case Op.Watch:
                    if((page==Page.Finish || page==Page.Replay) && run.Race.Recap?.Ready==true)
                    {
                        run.Race.Recap.Restart(prefs.LessMotion);
                        freezeTime=0;page=Page.Replay;
                    }
                    break;
                case Op.Freeze:
                    if(page==Page.Replay)
                    {
                        var roll=run.Race.Recap;
                        roll.Paused=!roll.Paused;
                        if(!roll.Paused && roll.Clock>=FinishReplay.Duration) {roll.Seek(0);freezeTime=0;}
                    }
                    break;
                case Op.Seek:
                    if(page==Page.Replay)
                    {
                        run.Race.Recap.Seek(value*.001f);
                        run.Race.Recap.Paused=true;
                        freezeTime=0;
                    }
                    break;
                case Op.Cut: if(page==Page.Replay) run.Race.Recap.Chase=!run.Race.Recap.Chase;break;
                case Op.Retry: Retry();break;
                case Op.Next:
                    if(run.Story!=null) Brief(run.Story.Chapter+1);
                    else {cup.Next();Launch(Mode.Cup,cup.Venue);}
                    break;
                case Op.Story:
                    if(prefs.StoryDone && prefs.Chapter==2) { page=Page.Finale;reply=null;playback=null; }
                    else Brief(prefs.Chapter);
                    break;
                case Op.ReplayStory: prefs.StoryDone=false;Brief(0);break;
                case Op.PlayStory: Launch(Mode.Story,prefs.Chapter);break;
                case Op.Reply: reply=new Reply();page=Page.Listening;break;
                case Op.LeaveBlank: SignOff("");break;
                case Op.Confirm: ListenBack();break;
                case Op.PhoneLink: if(phone!=null && page==Page.Home) page=Page.Phone;break;
                case Op.PhonePair:
                    if(page==Page.Phone && phone!=null && !phone.Active)
                    {
                        phone.Pair();
                        StartCoroutine(phone.Transmit());
                    }
                    break;
                case Op.PhoneEnd:
                    if(phone!=null && phone.Active)
                    {
                        StartCoroutine(phone.Leave());
                        if(page==Page.Phone) page=Page.Home;
                    }
                    break;
                case Op.Local:
                    if(page==Page.Home) OpenLan(Browser && watchAddress!=""?LanRole.Watch:LanRole.Choose);
                    break;
                case Op.Spectate: if(!Browser && LanMenu(LanRole.Choose)) OpenLan(LanRole.Watch);break;
                case Op.WatchConnect: TuneIn(watchAddress);break;
                case Op.WatchCrew: FollowCrew();break;
                case Op.Mobile: if(Desktop && LanMenu(LanRole.Choose)) OpenLan(LanRole.Mobile);break;
                case Op.LanHost: if(!Browser && LanMenu(LanRole.Choose)) OpenLan(LanRole.Host);break;
                case Op.LanJoin: if(LanMenu(LanRole.Choose)) OpenLan(LanRole.Join);break;
                case Op.HostDuel: Host(Mode.Versus);break;
                case Op.HostRelay: Host(Mode.Relay);break;
                case Op.LanNext: case Op.LanPrev: CycleAdapter(action==Op.LanNext?1:-1);break;
                case Op.RefreshRooms: if(CanSelectAdapter) OpenLan(NetworkRole);break;
                case Op.Visibility: if(LanMenu(LanRole.Host)) inviteOnly=!inviteOnly;break;
                case Op.RoomPage: if(CanBrowse) deck.RoomPage=value;break;
                case Op.PickRoom:
                    if(CanBrowse && value>=0 && value<nearby.Count)
                    {
                        var item=nearby[value];
                        if(item.Compatible) Connect(item.Url);
                        else {deck.RemoteRelease=item.Release;problem="version";}
                    }
                    break;
                case Op.EditInvite: EditInvite();break;
                case Op.EditName: BeginName();break;
                case Op.Join: Connect(Browser?invite:address);break;
                case Op.ToggleBot: case Op.MoveSeat: case Op.FillBots: case Op.ClearBots: case Op.BotSkill:
                    ArrangeRoom(action,value);break;
                case Op.EditCrews:
                    if(page==Page.Finish && Hosting && room.ReturnToLobby()) ReturnToCrew(false);
                    break;
                case Op.BeginRoom: if(page==Page.Lobby && Hosting) StartRoom();break;
                case Op.Leave: LeaveLobby();break;
                case Op.Copy: if(page==Page.Lobby && Hosting) CopyInvite();break;
            }
        }
    }
}
