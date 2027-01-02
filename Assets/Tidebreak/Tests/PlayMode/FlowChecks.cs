using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Tidebreak.Tests
{
    public class FlowChecks
    {
        Regatta app;

        [UnitySetUp]
        public IEnumerator BeginAtTheDock()
        {
            yield return SceneManager.LoadSceneAsync("Regatta");
            yield return null;
            app=GameObject.Find("TIDEBREAK").GetComponent<Regatta>();
            Assert.AreEqual(Page.Home,app.ScreenPage);
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        void ExpectLan(LanRole role)
        {
            Assert.AreEqual(Page.Lan,app.ScreenPage);
            Assert.AreEqual(role,app.NetworkRole);
        }

        void BackFromLan(LanRole role)
        {
            ExpectLan(role);
            app.Act(Op.Back);
            ExpectLan(LanRole.Choose);
            app.Act(Op.Back);
            Assert.AreEqual(Page.Home,app.ScreenPage);
        }

        [UnityTest]
        public IEnumerator ManualLanEntryAlwaysStartsWithRoleSelection()
        {
            if(!Application.isBatchMode) Assert.Ignore("Requires the batch Player's loopback-only network selection.");
            try
            {
                app.Act(Op.Local);
                yield return null;
                ExpectLan(LanRole.Choose);
                app.Act(Op.HostRelay);
                ExpectLan(LanRole.Choose);
                app.Act(Op.LanHost);
                app.Act(Op.RefreshRooms);
                yield return null;
                BackFromLan(LanRole.Host);
                app.Act(Op.Local);
                ExpectLan(LanRole.Choose);
                app.Act(Op.LanJoin);
                app.Act(Op.HostDuel);
                yield return null;
                BackFromLan(LanRole.Join);
                app.Act(Op.Local);
                ExpectLan(LanRole.Choose);
            }
            finally { app.Act(Op.Home); }
        }

        [UnityTest]
        public IEnumerator EditingANameDoesNotConfirmAnInvitationOrTransmitCancelledChanges()
        {
            if(!Application.isBatchMode) Assert.Ignore("Uses the loopback-only test room and in-memory names.");
            var keyboard=InputSystem.AddDevice<Keyboard>();
            try
            {
                app.Act(Op.Local);
                app.Act(Op.EditName);
                keyboard.OnTextInput('夜');keyboard.OnTextInput('航');
                app.Act(Op.LanHost);
                ExpectLan(LanRole.Choose);
                app.Act(Op.SaveName);
                app.Act(Op.LanJoin);
                app.Act(Op.EditName);
                keyboard.OnTextInput('X');
                app.Act(Op.Back);
                ExpectLan(LanRole.Join);
                app.Act(Op.Back);
                app.Act(Op.LanHost);
                app.Act(Op.HostDuel);
                yield return null;
                Assert.AreEqual(Page.Lobby,app.ScreenPage);
                app.Act(Op.FillBots);
                yield return null;
                app.Act(Op.BeginRoom);
                Assert.AreEqual(Page.Race,app.ScreenPage);
                Assert.AreEqual("夜航",Deck.SeatLabel(app.Current.Race,0));
            }
            finally
            {
                app.Act(Op.Home);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator MobileSetupIsLocalAndRestoresDesktopPacing()
        {
            if(!Application.isBatchMode) Assert.Ignore("Needs the loopback-only fixture.");
            int rate=Application.targetFrameRate,sync=QualitySettings.vSyncCount;
            int interval=UnityEngine.Rendering.OnDemandRendering.renderFrameInterval;
            bool pause=AudioListener.pause;
            app.Act(Op.Local);
            try
            {
                app.Act(Op.Mobile);
                yield return null;
                ExpectLan(LanRole.Mobile);
                Assert.IsFalse(app.MobileServing);
                Assert.AreEqual(0,app.Lens.cullingMask);
                Assert.IsTrue(AudioListener.pause);
                app.Act(Op.Start);
                app.Act(Op.RefreshRooms);
                yield return null;
                yield return null;
                ExpectLan(LanRole.Mobile);
                Assert.IsNull(app.Current);
                Assert.IsFalse(app.MobileServing);
                Assert.AreEqual(0,QualitySettings.vSyncCount);
                Assert.LessOrEqual(Application.targetFrameRate,12);
                app.Act(Op.Back);
                yield return null;
                ExpectLan(LanRole.Choose);
                Assert.AreEqual(rate,Application.targetFrameRate);
                Assert.AreEqual(sync,QualitySettings.vSyncCount);
                Assert.AreEqual(interval,UnityEngine.Rendering.OnDemandRendering.renderFrameInterval);
                Assert.AreEqual(pause,AudioListener.pause);
                Assert.AreNotEqual(0,app.Lens.cullingMask);
                app.Act(Op.LanHost);
                yield return null;
                ExpectLan(LanRole.Host);
            }
            finally {app.Act(Op.Home);}
        }

        [UnityTest]
        public IEnumerator SpectatorFollowsPausedAndNewHeatsWithoutOwningARace()
        {
            if(!Application.isBatchMode) Assert.Ignore("Uses an isolated loopback listener.");
            using var host=Net.Harbour.ServeWatch(Net.LanAdapter.Loopback,null,"142957");
            int view=app.Options.View,course=app.Options.Course;
            var track=new Course(1);
            var race=new Race(track,Mode.Sprint);
            var heat=new RegattaRun(race,false){Countdown=0};
            double TimeNow()=>Time.realtimeSinceStartupAsDouble;
            host.Publish(null,track,1,false,TimeNow());
            try
            {
                app.Act(Op.Local);
                app.Act(Op.Spectate);
                ExpectLan(LanRole.Watch);
                app.TuneIn(host.Url);
                double end=TimeNow()+6;
                while(app.ScreenPage!=Page.Spectate && TimeNow()<end) yield return null;
                Assert.AreEqual(Page.Spectate,app.ScreenPage);
                Assert.IsNull(app.Current);
                Assert.AreEqual(1,app.Track.Id);
                host.Publish(heat,track,2,true,TimeNow());
                end=TimeNow()+5;
                while(app.WatchingBoat==0 && TimeNow()<end)
                {
                    app.Act(Op.WatchPilot,1);
                    yield return null;
                }
                Assert.AreEqual(1,app.WatchingBoat);
                app.Act(Op.WatchView,-1);
                app.Act(Op.Start);
                yield return null;
                Assert.AreEqual(5,app.WatchingView);
                Assert.AreEqual(Page.Spectate,app.ScreenPage);
                Assert.IsNull(app.Current);
                Assert.AreEqual(0,race.Ticks);
                var trial=new RegattaRun(new Race(new Course(2),Mode.TimeTrial),false);
                host.Publish(trial,trial.Race.Track,3,false,TimeNow());
                end=TimeNow()+6;
                while(app.Track.Id!=2 && TimeNow()<end) yield return null;
                Assert.AreEqual(2,app.Track.Id);
                app.Act(Op.WatchPilot,-1);
                Assert.AreEqual(0,app.WatchingBoat);
                app.Act(Op.Back);
                ExpectLan(LanRole.Watch);
                Assert.IsFalse(app.InGrandstand);
                Assert.AreEqual(view,app.Options.View);
                Assert.AreEqual(course,app.Track.Id);
            }
            finally {app.Act(Op.Home);}
        }

        [UnityTest]
        public IEnumerator SoloShareResumesAndStopsWhenReturningHome()
        {
            if(!Application.isBatchMode) Assert.Ignore("Uses an isolated loopback listener.");
            app.Act(Op.Start);
            try
            {
                app.Act(Op.Pause);
                app.Act(Op.WatchOpen);
                Assert.IsFalse(app.SharingRace);
                app.Act(Op.WatchStart);
                Assert.IsTrue(app.SharingRace);
                string link=app.PublicWatchUrl;
                using var viewer=new Net.WatchFeed(link,Time.realtimeSinceStartupAsDouble);
                double end=Time.realtimeSinceStartupAsDouble+5;
                while(!viewer.Connected && Time.realtimeSinceStartupAsDouble<end)
                {
                    viewer.Poll(Time.realtimeSinceStartupAsDouble);
                    yield return null;
                }
                Assert.IsNull(viewer.Error);
                Assert.IsTrue(viewer.Connected);
                Assert.IsTrue(viewer.Last.paused);
                app.Act(Op.Back);
                app.Act(Op.Resume);
                app.Act(Op.Retry);
                int initial=viewer.Last.heat;
                end=Time.realtimeSinceStartupAsDouble+5;
                while(viewer.Last.heat==initial && Time.realtimeSinceStartupAsDouble<end)
                {
                    viewer.Poll(Time.realtimeSinceStartupAsDouble);
                    yield return null;
                }
                Assert.Greater(viewer.Last.heat,initial);
                Assert.IsFalse(viewer.Last.paused);
                Assert.AreEqual(link,app.PublicWatchUrl);
                app.Act(Op.Home);
                Assert.IsFalse(app.SharingRace);
            }
            finally {app.Act(Op.Back);app.Act(Op.Home);}
        }

        [UnityTest]
        public IEnumerator FinishedPilotCanWatchWithoutLosingTheirSeat()
        {
            if(!Application.isBatchMode) Assert.Ignore("Uses an isolated loopback listener.");
            try
            {
                app.Act(Op.Local);app.Act(Op.LanHost);app.Act(Op.HostDuel);
                yield return null;
                yield return null;
                app.Act(Op.ToggleBot,1);
                yield return null;
                yield return null;
                app.Act(Op.BeginRoom);
                var heat=app.Current;
                Assert.IsNotNull(heat);
                app.Act(Op.WatchCrew);
                Assert.AreEqual(Page.Race,app.ScreenPage);
                heat.Countdown=0;
                var p=heat.Race.Me;
                p.S=heat.Race.Total-.1f;p.V=65;p.Lap=Race.Laps;
                p.Next=heat.Race.Track.Lines.Length*Race.Laps;
                yield return null;
                yield return null;
                Assert.Greater(p.Finish,0);
                app.Act(Op.WatchCrew);
                yield return null;
                Assert.AreEqual(Page.Spectate,app.ScreenPage);
                Assert.AreEqual(1,app.WatchingBoat);
                app.Act(Op.WatchView,1);
                app.Act(Op.Back);
                Assert.AreEqual(Page.Race,app.ScreenPage);
                Assert.AreSame(heat,app.Current);
                Assert.AreSame(p,app.Current.Race.Me);
            }
            finally {app.Act(Op.Home);}
        }

        /// <summary>Use the real pointer, UDP listener and HTTP join, with no machine address or paste input.</summary>
        [UnityTest]
        public IEnumerator AClickOnTheFirstListingJoinsItsCourse()
        {
            if(!Application.isBatchMode) Assert.Ignore("Requires the batch Player's loopback-only network selection.");
            var settings=InputSystem.settings;
            var oldEditor=settings.editorInputBehaviorInPlayMode;
            var oldFocus=settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                var local=Net.LanAdapter.Loopback;
                var room=new Net.Room("157206",Mode.Relay,new Course(4),0);
                using var server=new Net.Harbour(room,local,null);
                using var advert=new Net.Discovery(local,true);
                app.Act(Op.Local);
                ExpectLan(LanRole.Choose);
                float scale=Screen.height>Screen.width?Mathf.Min(Screen.width/700f,Screen.height/1_000f):
                    Mathf.Min(Screen.width/1_260f,Screen.height/900f);
                scale=Mathf.Max(.1f,scale);
                var centre=new Vector2(Screen.width*.5f,Screen.height*.5f);
                // Pick the lower card in the stacked menu or the right card on a wide screen.
                var join=centre+(Screen.width/scale<840?new Vector2(0,-133):new Vector2(200,-36))*scale;
                InputSystem.QueueStateEvent(mouse,new MouseState {position=join,buttons=1});
                yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState {position=join});
                yield return null;
                ExpectLan(LanRole.Join);
                app.Act(Op.RefreshRooms);
                advert.Announce(room,server.Port,Time.realtimeSinceStartupAsDouble);
                yield return null;
                yield return null;
                ExpectLan(LanRole.Join);
                // Mouse coordinates start at the bottom. The first row starts 225 units below the panel top.
                const float offset=849*.5f-225-75*.5f;
                var position=centre+Vector2.up*(offset*scale);
                InputSystem.QueueStateEvent(mouse,new MouseState {position=position,buttons=1});
                yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState {position=position});
                double until=Time.realtimeSinceStartupAsDouble+4;
                while(app.ScreenPage==Page.Lan && Time.realtimeSinceStartupAsDouble<until)
                {
                    server.Pump(Time.realtimeSinceStartupAsDouble);
                    yield return null;
                }
                Assert.AreEqual(Page.Lobby,app.ScreenPage);
                Assert.AreEqual(2,room.Seats);
                Assert.AreEqual(4,app.Track.Id);
                app.Act(Op.Leave);
                BackFromLan(LanRole.Join);
            }
            finally
            {
                app.Act(Op.Home);
                InputSystem.RemoveDevice(mouse);
                settings.backgroundBehavior=oldFocus;
                settings.editorInputBehaviorInPlayMode=oldEditor;
            }
        }

        [UnityTest]
        public IEnumerator ViewingEndsImmediatelyOnEitherSideWithoutChangingTheGrid()
        {
            double Clock()=>Time.realtimeSinceStartupAsDouble;
            using var host=Net.Harbour.ServeWatch(Net.LanAdapter.Loopback,null,"937561");
            host.Publish(null,app.Track,1,false,Clock());
            using var first=new Net.WatchFeed(host.Url,Clock());
            double deadline=Clock()+4;
            while(host.Viewers==0 && Clock()<deadline) { first.Poll(Clock());yield return null; }
            Assert.AreEqual(1,host.Viewers);
            yield return first.Leave();
            Assert.AreEqual(0,host.Viewers);
            using var second=new Net.WatchFeed(host.Url,Clock());
            deadline=Clock()+4;
            while(host.Viewers==0 && Clock()<deadline) { second.Poll(Clock());yield return null; }
            Assert.AreEqual(1,host.Viewers);
            host.Shutdown();
            deadline=Clock()+2;
            while(second.Error==null && Clock()<deadline) {second.Poll(Clock());yield return null;}
            Assert.AreEqual("closed",second.Error);
            Assert.IsNull(host.Match);
            Assert.AreEqual(Page.Home,app.ScreenPage);
        }

        [UnityTest]
        public IEnumerator HostShutdownNotifiesTheGuestWithoutAConnectionTimeout()
        {
            var room=new Net.Room("779922",Mode.Versus,app.Track,0);
            using var host=new Net.Harbour(room,Net.LanAdapter.Loopback,null);
            double Clock()=>Time.realtimeSinceStartupAsDouble;
            using var guest=new Net.Follower(host.Url,Clock());
            double deadline=Clock()+4;
            while(!guest.Connected && Clock()<deadline)
            {
                host.Pump(Clock());
                guest.Poll(Clock(),0,default);
                yield return null;
            }
            Assert.IsTrue(guest.Connected);
            host.Shutdown();
            deadline=Clock()+2;
            while(guest.Error==null && Clock()<deadline) {guest.Poll(Clock(),0,default);yield return null;}
            Assert.AreEqual("closed",guest.Error);
        }

        [UnityTest]
        public IEnumerator CancellingAfterVersionCheckBeforeJoinReplyReleasesTheLastSeat()
        {
            var room=new Net.Room("341506",Mode.Relay,app.Track,0);
            using var server=new Net.Harbour(room,Net.LanAdapter.Loopback,null);
            using var guest=new Net.Follower(server.Url,0);
            double until=Time.realtimeSinceStartupAsDouble+4;
            while(room.Seats==1 && Time.realtimeSinceStartupAsDouble<until)
            {
                // Let the version probe complete. Stop polling as soon as the host grants the seat.
                guest.Poll(0,0,default);
                server.Pump(0);
                yield return null;
            }
            Assert.AreEqual(2,room.Seats);
            Assert.IsNull(guest.Last);
            var leave=guest.Leave();
            while(leave.MoveNext())
            {
                server.Pump(0);
                yield return null;
            }
            Assert.AreEqual(1,room.Seats);
        }

        [UnityTest]
        public IEnumerator InviteOnlyDoesNotAdvertiseAndChangingVisibilityRestoresDiscovery()
        {
            if(!Application.isBatchMode) Assert.Ignore("Requires the batch Player's loopback-only network selection.");
            try
            {
                app.Act(Op.Local);
                ExpectLan(LanRole.Choose);
                app.Act(Op.LanHost);
                ExpectLan(LanRole.Host);
                app.Act(Op.Visibility);
                app.Act(Op.HostDuel);
                Assert.AreEqual(Page.Lobby,app.ScreenPage);
                using var observer=new Net.Discovery(Net.LanAdapter.Loopback,false);
                double until=Time.realtimeSinceStartupAsDouble+Net.Discovery.Interval*1.3;
                while(Time.realtimeSinceStartupAsDouble<until)
                {
                    observer.Poll(0);
                    Assert.IsEmpty(observer.Rooms);
                    yield return null;
                }
                app.Act(Op.Leave);
                ExpectLan(LanRole.Host);
                app.Act(Op.Visibility);
                app.Act(Op.HostRelay);
                yield return null;
                observer.Poll(0);
                Assert.AreEqual(1,observer.Rooms.Count);
                Assert.IsTrue(observer.Rooms[0].Relay);
                app.Act(Op.Leave);
                BackFromLan(LanRole.Host);
                yield return null;
                observer.Poll(0);
                Assert.IsEmpty(observer.Rooms);
            }
            finally { app.Act(Op.Home); }
        }
#endif

        [UnityTest]
        public IEnumerator HangarKeepsTheSurfaceAnchoredAsTheLiveryChanges()
        {
            app.Act(Op.Hangar);
            yield return null;
            Assert.AreEqual(Page.Hangar,app.ScreenPage);
            Vector4 ocean=Shader.GetGlobalVector("_SurfaceTravel");
            float time=Shader.GetGlobalVector("_Motion").x;
            for(int i=0;i<6;i++)
            {
                app.Act(Op.Pick,i);
                yield return null;
                Assert.AreEqual(i,app.Options.Skin);
                Assert.AreEqual(1,Shader.GetGlobalVector("_Motion").z);
                Assert.AreEqual(ocean,Shader.GetGlobalVector("_SurfaceTravel"));
            }
            Assert.Greater(Shader.GetGlobalVector("_Motion").x,time);
            app.Act(Op.Back);
            yield return null;
            Assert.AreEqual(0,Shader.GetGlobalVector("_Motion").z);
            app.Act(Op.Start);
            yield return null;
            Assert.AreEqual(Vector4.zero,Shader.GetGlobalVector("_SurfaceTravel"));
        }

        [UnityTest]
        public IEnumerator MouseAndTouchPullTheNearSideOfTheHullWithThePointer()
        {
            var settings=InputSystem.settings;
            var oldEditor=settings.editorInputBehaviorInPlayMode;
            var oldFocus=settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var mouse=InputSystem.AddDevice<Mouse>();
            var screen=InputSystem.AddDevice<Touchscreen>();
            try
            {
                app.Act(Op.Hangar);
                yield return null;
                var hull=System.Array.Find(app.GetComponentsInChildren<MeshRenderer>(),
                    r=>r.enabled && r.name.StartsWith("TB")).transform;
                var point=new Vector2(Screen.width*.62f,Screen.height*.54f);
                var step=Vector2.right*56;
                var current=Shader.GetGlobalVector("_SurfaceTravel");
                foreach(bool touch in new[]{false,true})
                {
                    app.Options.LessMotion=touch;
                    void Drag(Vector2 p,Vector2 delta, UnityEngine.InputSystem.TouchPhase phase)
                    {
                        if(touch) InputSystem.QueueStateEvent(screen,new TouchState { touchId=1,position=p,delta=delta,phase=phase });
                        else InputSystem.QueueStateEvent(mouse,new MouseState {position=p,delta=delta,
                            buttons=(ushort)(phase==UnityEngine.InputSystem.TouchPhase.Ended?0:1)});
                    }
                    Drag(point,Vector2.zero,UnityEngine.InputSystem.TouchPhase.Began);
                    yield return null;
                    // Project a point on the side facing the player, not the stern or a particular compass direction.
                    var mark=hull.InverseTransformPoint(hull.position+Vector3.back*2);
                    float ScreenX()=>app.Lens.WorldToViewportPoint(hull.TransformPoint(mark)).x;
                    float before=ScreenX(),initialYaw=hull.eulerAngles.y;
                    Drag(point+step,step,UnityEngine.InputSystem.TouchPhase.Moved);
                    yield return null;
                    Assert.Greater(ScreenX(),before+.001f);
                    float angle=hull.eulerAngles.y;
                    yield return null;
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(angle,hull.eulerAngles.y)),.05f);
                    Drag(point-step,-2*step,UnityEngine.InputSystem.TouchPhase.Moved);
                    yield return null;
                    Assert.Less(ScreenX(),before-.001f);
                    Drag(point,step,UnityEngine.InputSystem.TouchPhase.Moved);
                    yield return null;
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(initialYaw,hull.eulerAngles.y)),.05f);
                    Drag(point,Vector2.zero,UnityEngine.InputSystem.TouchPhase.Ended);
                    yield return null;
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(initialYaw,hull.eulerAngles.y)),.05f);
                    Assert.AreEqual(current,Shader.GetGlobalVector("_SurfaceTravel"));
                }
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(screen);
                settings.backgroundBehavior=oldFocus;
                settings.editorInputBehaviorInPlayMode=oldEditor;
            }
        }

        /// <summary>Drive the actual input loop with touch events, without calling menu commands directly.</summary>
        [UnityTest]
        public IEnumerator TouchPilotCanEquipStartChangeCameraAndPauseWhileDriving()
        {
            var settings=InputSystem.settings;
            var oldEditor=settings.editorInputBehaviorInPlayMode;
            var oldFocus=settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var screen=InputSystem.AddDevice<Touchscreen>();
            try
            {
                bool tall=Screen.height>Screen.width;
                float scale=tall?Mathf.Min(Screen.width/700f,Screen.height/1_000f):Mathf.Min(Screen.width/1_260f,Screen.height/900f);
                float w=Screen.width/scale,h=Screen.height/scale,pad=Canvas2D.Padding(w);
                void Finger(int id,Vector2 p,bool down)
                {
                    InputSystem.QueueStateEvent(screen,new TouchState {
                        touchId=id,phase=down?UnityEngine.InputSystem.TouchPhase.Began:UnityEngine.InputSystem.TouchPhase.Ended,
                        position=new Vector2(p.x,h-p.y)*scale
                    });
                }
                IEnumerator Tap(int id,Vector2 p)
                {
                    Finger(id,p,true);yield return null;
                    Finger(id,p,false);yield return null;
                }

                // Switch from desktop mouse to touch, then use the displayed control centres.
                yield return Tap(1,new Vector2(w*.63f,139));
                float block=tall?w-2*pad-16:Mathf.Min(568,w*.416f);
                yield return Tap(2,new Vector2(pad+.75f*block,h-(tall?243:89)));
                Assert.AreEqual(Page.Hangar,app.ScreenPage);
                float line=h-(tall?150:42)-84;
                yield return Tap(3,new Vector2(pad+Mathf.Min(w-2*pad,676)*.75f,line+42));
                Assert.AreEqual(4,app.Options.Skin);
                yield return Tap(4,new Vector2(tall?w*.5f:w-pad-138,h-77));
                Assert.AreEqual(Page.Home,app.ScreenPage);
                yield return Tap(5,new Vector2(pad+118,h-(tall?456:302)));
                Assert.AreEqual(Page.Race,app.ScreenPage);
                var layout=new TouchLayout(w,h,98,autoGas:true);
                int view=app.Options.View;
                Finger(6,layout.Boost,true);yield return null;
                yield return Tap(7,layout.Camera);
                Assert.AreEqual((view+1)%4,app.Options.View);
                Assert.AreEqual(Page.Race,app.ScreenPage);
                yield return Tap(8,layout.Pause);
                Assert.AreEqual(Page.Pause,app.ScreenPage);
                Finger(6,layout.Boost,false);yield return null;
                Assert.AreEqual(Page.Pause,app.ScreenPage);
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
                settings.backgroundBehavior=oldFocus;
                settings.editorInputBehaviorInPlayMode=oldEditor;
            }
        }

        [UnityTest]
        public IEnumerator ARealMouseEdgeStartsOneHeatAndEscapeFreezesIt()
        {
            // A batch editor has no focused Game view. Route this fixture's devices to the Player only.
            var settings=InputSystem.settings;
            var oldEditor=settings.editorInputBehaviorInPlayMode;
            var oldFocus=settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var mouse=InputSystem.AddDevice<Mouse>();
            var key=InputSystem.AddDevice<Keyboard>();
            try
            {
                bool tall=Screen.height>Screen.width;
                float scale=tall?Mathf.Min(Screen.width/700f,Screen.height/1_000f):Mathf.Min(Screen.width/1_260f,Screen.height/900f);
                var position=new Vector2(Screen.width*.237f,tall?370*scale:Screen.height*.398f-36*scale);
                Debug.Log($"TIDEBREAK_IO input={position} s={scale} size={Screen.width}x{Screen.height} focus={Application.isFocused} current={Mouse.current==mouse} mode={InputSystem.settings.updateMode}");
                InputSystem.QueueStateEvent(mouse,new MouseState{position=position,buttons=1});
                for(int i=0;i<3 && app.ScreenPage==Page.Home;i++)
                {
                    yield return null;
                    Debug.Log($"TIDEBREAK_IO frame={Time.frameCount} current={Mouse.current==mouse} down={mouse.leftButton.isPressed} edge={mouse.leftButton.wasPressedThisFrame} pos={mouse.position.ReadValue()} page={app.ScreenPage}");
                }
                Assert.AreEqual(Page.Race,app.ScreenPage);
                var session=app.Current;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=position});
                InputSystem.QueueStateEvent(key,new KeyboardState(Key.Escape));
                yield return null;
                Assert.AreEqual(Page.Pause,app.ScreenPage);
                float countdown=session.Countdown;
                InputSystem.QueueStateEvent(key,new KeyboardState());
                yield return null;yield return null;
                Assert.AreEqual(countdown,session.Countdown);
                InputSystem.QueueStateEvent(key,new KeyboardState(Key.Enter));
                yield return null;
                Assert.AreSame(session,app.Current);
                Assert.AreEqual(Page.Race,app.ScreenPage);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(key);
                settings.backgroundBehavior=oldFocus;
                settings.editorInputBehaviorInPlayMode=oldEditor;
            }
        }

        [UnityTest]
        public IEnumerator AtlasChangesCupAndInspectionLeavesNoVisorInTheDriversView()
        {
            app.Act(Op.Atlas);yield return null;
            Assert.AreEqual(Page.Atlas,app.ScreenPage);
            app.Act(Op.Back);Assert.AreEqual(0,app.Track.Id);
            app.Act(Op.Atlas);app.Act(Op.SelectCourse,5);
            yield return null;
            Assert.AreEqual(5,app.Track.Id);
            app.Act(Op.NextCourse); Assert.AreEqual(0,app.Track.Id);
            app.Act(Op.PreviousCourse);Assert.AreEqual(5,app.Track.Id);
            yield return null;
            app.Act(Op.Hangar);
            yield return null;
            var current=Shader.GetGlobalVector("_SurfaceTravel");
            for(int i=0;i<4;i++)
            {
                app.Act(Op.Inspect,i);
                app.Act(Op.Pick,i);
                yield return null;
                Assert.AreEqual(current,Shader.GetGlobalVector("_SurfaceTravel"));
                if(i!=0) Assert.Less(app.Lens.fieldOfView,34);
            }
            app.Act(Op.Back);app.Act(Op.Start);yield return null;
            Assert.AreEqual(11_368,app.Current.Race.Track.Length);
            var rig=GameObject.Find("Flight surfaces");
            Assert.NotNull(rig);
            app.Act(Op.Camera);yield return null;
            Assert.IsFalse(rig.activeSelf);
            app.Act(Op.Camera);app.Act(Op.Camera);yield return null;
            Assert.AreEqual(3,app.Options.View);
            Assert.IsTrue(rig.activeSelf);
            var helmet=System.Array.Find(rig.GetComponentsInChildren<MeshRenderer>(),x=>x.name.StartsWith("Pilot /"));
            Assert.NotNull(helmet);Assert.IsFalse(helmet.enabled);
            Assert.Less(Vector3.Distance(helmet.transform.position,app.Lens.transform.position),.16f);
            app.Act(Op.Camera);yield return null;
            Assert.AreEqual(0,app.Options.View);Assert.IsTrue(helmet.enabled);
        }

        /// <summary>Reject a stray support, quay, rock or aerial tram inside the playable channel.</summary>
        [UnityTest]
        public IEnumerator AllCoastsLeaveTheDrivingCorridorClear()
        {
            app.Options.ChallengesOff=false;
            app.Options.Event=0;
            var venueLight=Resources.Load<Shader>("VenueLight");
            Assert.IsNotNull(venueLight);
            Assert.AreEqual("Tidebreak/Venue light",venueLight.name);
            for(int id=0;id<CourseSpec.Count;id++)
            {
                app.Act(Op.SelectCourse,id);app.Act(Op.Start);
                yield return null;
                var track=app.Track;
                var root=GameObject.Find("Course / "+track.Spec.Code);
                Assert.IsNotNull(root);
                var channel=new System.Collections.Generic.HashSet<Vector2Int>();
                Vector2Int Cell(Vector3 v)=>new Vector2Int(Mathf.RoundToInt(v.x*.5f),Mathf.RoundToInt(v.z*.5f));
                for(int s=0;s<track.Length;s++)
                    for(int x=-(int)track.Width+1;x<track.Width;x++) channel.Add(Cell(track.Frame(s,x).Pos));
                int verts=0,faces=0,draws=0,hits=0,paths=0,signals=0;
                string first="";
                foreach(var part in root.GetComponentsInChildren<MeshFilter>())
                {
                    var mesh=part.sharedMesh;
                    verts+=mesh.vertexCount;faces+=(int)mesh.GetIndexCount(0)/3;draws++;
                    // These are non-solid light projections. All shoreline signal geometry is tested below.
                    if(part.GetComponent<MeshRenderer>().sharedMaterial.shader==venueLight)
                    {
                        Assert.AreEqual(4,part.gameObject.layer);
                        StringAssert.StartsWith("Light path ",part.name);
                        paths++;
                        continue;
                    }
                    if(part.name.StartsWith("Shore signals ")) signals++;
                    if(part.name.StartsWith("Buoys ") || part.name.StartsWith("Timing buoys") || part.name=="Arrival") continue;
                    var matrix=part.transform.localToWorldMatrix;
                    foreach(var pos in mesh.vertices)
                    {
                        var v=matrix.MultiplyPoint3x4(pos);
                        if(v.y<-.5f || v.y>10 || !channel.Contains(Cell(v))) continue;
                        if(hits++==0) first=part.name+" at "+v;
                    }
                }
                Debug.Log($"COAST {id} vertices={verts} faces={faces} batches={draws} intrusions={hits} {first}");
                Assert.Zero(hits,first);
                int sites=id==0?0:CourseChallenge.PerLap;
                Assert.AreEqual(id!=0,app.Current.Race.Challenges);
                Assert.AreEqual(sites,paths);Assert.AreEqual(sites,signals);
                app.Act(Op.Home);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator PausedEventToggleOnlyReplacesOptionalArt()
        {
            app.Options.ChallengesOff=false;
            app.Options.Event=0;
            app.Act(Op.SelectCourse,1);app.Act(Op.Start);
            yield return null;
            var coast=GameObject.Find("Course / "+app.Track.Spec.Code);
            var race=app.Current.Race;
            app.Act(Op.Pause);app.Act(Op.Settings);app.Act(Op.Display,2);
            var eye=app.Lens.transform.position;
            var aim=app.Lens.transform.rotation;
            var ticks=race.Ticks;
            Assert.IsNotNull(coast.transform.Find("Course signals"));
            app.Act(Op.Tune,7);
            Assert.IsTrue(app.Options.ChallengesOff);
            Assert.IsNull(coast.transform.Find("Course signals"));
            yield return null;
            app.Act(Op.Tune,7);
            Assert.IsFalse(app.Options.ChallengesOff);
            var markers=coast.transform.Find("Course signals");
            Assert.IsNotNull(markers);
            Assert.AreEqual(2*CourseChallenge.PerLap,markers.GetComponentsInChildren<MeshFilter>().Length);
            Assert.AreSame(coast,GameObject.Find("Course / "+app.Track.Spec.Code));
            Assert.AreSame(race,app.Current.Race);
            Assert.AreEqual(ticks,race.Ticks);
            Assert.Less(Vector3.Distance(eye,app.Lens.transform.position),.001f);
            Assert.Less(Quaternion.Angle(aim,app.Lens.transform.rotation),.1f);
            app.Act(Op.Home);
        }

        [UnityTest]
        public IEnumerator AllRenderingPresetsPreserveThePausedRaceAndReturnToTheCorrectMenu()
        {
            app.Act(Op.Start);app.Current.Countdown=0;
            app.Current.Advance(1,new Controls {Throttle=true});
            app.Act(Op.Pause);app.Act(Op.Settings);
            int before=app.Current.Race.Ticks;
            var old=app.Options.Quality;
            for(int i=0;i<Preferences.Presets;i++)
            {
                app.Act(Op.Tune,1);
                yield return null;
                Assert.AreEqual((old+i+1)%Preferences.Presets,app.Options.Quality);
                var limits=app.Lens.layerCullDistances;
                Assert.AreEqual(new[]{540,690,840,1_060,1_060}[app.Options.Quality],limits[0]);
                Assert.Zero(limits[4],"Water keeps its full horizon.");
                Assert.Zero(limits[5],"Interface visibility is independent of the detail preset.");
                var reflected=System.Array.Find(app.GetComponentsInChildren<Camera>(true),c=>c.name=="Planar reflection");
                Assert.NotNull(reflected);
                Assert.AreEqual(limits[0]*.77f,reflected.layerCullDistances[0],.01f);
                Assert.AreEqual(before,app.Current.Race.Ticks);
            }
            app.Act(Op.Back);
            Assert.AreEqual(Page.Pause,app.ScreenPage);
            app.Act(Op.Resume);
            app.Act(Op.Assist);
            yield return null;
            Assert.IsTrue(app.Current.Auto);
            app.Act(Op.Pause);app.Act(Op.Retry);
            Assert.IsFalse(app.Current.Auto);Assert.Greater(app.Current.Countdown,0);
            app.Act(Op.Home);
            yield return null;
            Assert.IsNull(app.Current);
        }

        [UnityTest]
        public IEnumerator AudioBusesAndAllViewsArePresentInTheBuiltScene()
        {
            app.Act(Op.Start);app.Current.Countdown=0;
            app.Current.Advance(3,new Controls{Throttle=true});
            yield return null;
            var start=app.Lens.transform.position;
            app.Act(Op.Camera);
            yield return null;
            Assert.Greater(Vector3.Distance(start,app.Lens.transform.position),5);
            app.Act(Op.Camera);
            yield return null;
            Assert.Greater(Vector3.Distance(start,app.Lens.transform.position),2);
            Assert.GreaterOrEqual(app.GetComponentsInChildren<AudioSource>().Length,6);
            for(int i=0;i<=CourseSpec.Count;i++)
            {
                var track=Resources.Load<AudioClip>("Radio/Station"+i);
                Assert.IsNotNull(track);
                Assert.Greater(track.length,30);
            }
            app.Act(Op.Mute); Assert.IsTrue(app.Options.Muted);
        }

        [UnityTest]
        public IEnumerator FinishReplayCanPauseChangeAngleAndReturnWithoutReposting()
        {
            app.Act(Op.Start);app.Current.Countdown=0;app.Current.Auto=true;
            app.Current.Advance(300,default);
            yield return null;
            var run=app.Current;
            Assert.IsTrue(run.Posted);
            int ticks=run.Race.Ticks;
            app.Act(Op.Watch);app.Act(Op.Seek,3_415);
            yield return null;
            Assert.AreEqual(Page.Replay,app.ScreenPage);
            Assert.AreEqual(3.415f,run.Race.Recap.Clock,.001f);
            var eye=app.Lens.transform.position;
            app.Act(Op.Cut);yield return null;
            Assert.Greater(Vector3.Distance(eye,app.Lens.transform.position),5);
            Assert.AreEqual(3.415f,run.Race.Recap.Clock,.001f);
            app.Act(Op.Freeze);yield return null;
            Assert.Greater(run.Race.Recap.Clock,3.415f);
            app.Act(Op.Back);yield return null;
            Assert.AreEqual(Page.Finish,app.ScreenPage);
            Assert.AreSame(run,app.Current);
            Assert.AreEqual(ticks,run.Race.Ticks);
        }

        [UnityTest]
        public IEnumerator StoryCanBeCompletedWithoutAnAudioDeviceOrAnyTimingChallenge()
        {
            app.Act(Op.Story);
            for(int part=0;part<3;part++)
            {
                app.Act(Op.PlayStory);
                Assert.AreEqual(part,app.Track.Id);
                app.Current.Advance(260,new Controls{Throttle=true});
                yield return null;
                Assert.AreEqual(Page.Finish,app.ScreenPage);
                Assert.IsFalse(app.Current.Story.Heard);
                if(part<2) app.Act(Op.Next);
            }
            app.Act(Op.LeaveBlank);yield return null;
            Assert.AreEqual("",app.Options.Reply);Assert.IsTrue(app.Options.StoryDone);
            app.Act(Op.Home);yield return null;
            Assert.AreEqual(app.Options.Course,app.Track.Id);
        }
    }
}
