using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Tidebreak.Net;
#if !UNITY_WEBGL || UNITY_EDITOR
using System.IO;
using System.Net.Sockets;
#endif

namespace Tidebreak
{
    public sealed partial class Regatta
    {
        Room room;
        Follower peer;
        bool Online=>Hosting || peer!=null;
        bool Hosting=>room!=null;
        internal bool ClosedResult=>!Online && problem=="closed" && run?.Posted==true && run.Race.Network && run.Race.Finished;
        internal LanRole NetworkRole {get;private set;}
        bool LanMenu(LanRole role)=>page==Page.Lan && NetworkRole==role && !Online;
        bool CanBrowse=>!Browser && LanMenu(LanRole.Join);
        bool CanSelectAdapter=>CanBrowse || !Browser && (LanMenu(LanRole.Host) || LanMenu(LanRole.Mobile));
        Keyboard bound;
        TouchScreenKeyboard inviteKeyboard;
        string invite="",address="",problem="",adapter="";
        bool canCycle,inviteOnly,discoveryFailed;
        double searchStart;
        IReadOnlyList<Listing> nearby=Array.Empty<Listing>();
#if !UNITY_WEBGL || UNITY_EDITOR
        Discovery discovery;
        double copied,retryDiscovery;
        bool explicitLoopback;
        List<LanAdapter> adapters;
        int device;
        Harbour server;
        // Android serves the native sync endpoint only. Share the existing host:port/code short form.
        string RoomInvite=>Android?adapter+":"+server.Port+"/"+room.Code:server.Url;
#endif

        /// <summary>Browser clients may join only a URL served by the selected room itself.</summary>
        void InitializeNetwork()
        {
            nickname=testing?new LanNickname(null):new LanNickname();
            if(!Browser) return;
            if(WatchFeed.Address(Application.absoluteURL,out _,out _))
            {
                OpenLan(LanRole.Watch);
                TuneIn(Application.absoluteURL);
                return;
            }
            if(!Wire.Address(Application.absoluteURL,out _,out _)) return;
            invite=Application.absoluteURL;
            OpenLan(LanRole.Join);
            if(nickname.Chosen && deck.CheckNickname(nickname.Value,out _)==NameIssue.None) Connect(invite);
        }

        /// <summary>The chooser never enumerates adapters. Only the native join form opens a receiver.</summary>
        void OpenLan(LanRole role=LanRole.Choose)
        {
            if(Online || Browser && role==LanRole.Host || !Desktop && role==LanRole.Mobile) return;
            UnbindKeyboard();
            StopDiscovery();
            if(role!=LanRole.Host || NetworkRole!=role) deck.LanFocus=Browser?1:0;
            NetworkRole=role;
            problem="";page=Page.Lan;
            deck.RoomPage=0;
            canCycle=discoveryFailed=false;
#if !UNITY_WEBGL || UNITY_EDITOR
            adapters=null;
            if(role==LanRole.Choose || role==LanRole.Watch) return;
#if UNITY_STANDALONE || UNITY_EDITOR
            if(role==LanRole.Mobile) BeginMobile();
#endif
            try { adapters=testing?new List<LanAdapter>{LanAdapter.Loopback}:LanAdapter.Available(); }
            catch(Exception error) when(LanAdapter.Unavailable(error))
            {
                adapters=new List<LanAdapter>{LanAdapter.Loopback};
                if(role==LanRole.Host) problem="host";
            }
            canCycle=adapters.Count>1;
            // Refresh should recover after Wi-Fi comes up, unless the player deliberately selected local play.
            device=!explicitLoopback && adapter=="127.0.0.1"?0:Math.Max(0,adapters.FindIndex(item=>item.Address.ToString()==adapter));
            CycleAdapter(0);
#endif
        }

        void CycleAdapter(int step)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if(!CanSelectAdapter || adapters==null) return;
            device=Cycle(device,step,adapters.Count);
            adapter=adapters[device].Address.ToString();
            if(step!=0) { explicitLoopback=adapter=="127.0.0.1";problem=""; }
            if(CanBrowse) StartDiscovery(false);
#endif
        }

        /// <summary>Stop listening on navigation or joining. Host disposal also withdraws the room.</summary>
        void StopDiscovery()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            discovery?.Dispose();
            discovery=null;
#endif
            nearby=Array.Empty<Listing>();
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        // Discovery is optional. A busy UDP port must not take down the race or the invite form.
        static bool DiscoveryError(Exception error)=>error is SocketException || error is NotSupportedException ||
            error is NotImplementedException;

        void StartDiscovery(bool host)
        {
            StopDiscovery();
            discoveryFailed=false;
            deck.RoomPage=0;
            searchStart=Now;
            if(host && inviteOnly) return;
            try
            {
                discovery=new Discovery(adapters[device],host);
                if(!host) nearby=discovery.Rooms;
            }
            catch(Exception error) when(DiscoveryError(error)) { DiscoveryUnavailable(); }
        }

        void DiscoveryUnavailable()
        {
            StopDiscovery();
            discoveryFailed=true;
            retryDiscovery=Now+4;
        }

        void UpdateDiscovery()
        {
            if(!Hosting && !CanBrowse) return;
            // A permission prompt or brief loss of connectivity must not make a room invisible forever.
            if(discoveryFailed && Now>=retryDiscovery && (!Hosting || !inviteOnly && room.Run==null && room.Seats<room.MaxSeats))
                StartDiscovery(Hosting);
            if(discovery==null) return;
            try
            {
                if(Hosting) discovery.Announce(room,server.Port,Now);
                else discovery.Poll(Now);
            }
            catch(Exception error) when(DiscoveryError(error)) { DiscoveryUnavailable(); }
        }
#endif

        /// <summary>Use the system editor for typing and pasting. Connecting remains a separate action.</summary>
        void EditInvite()
        {
            if(!Android || !CanType || !TouchScreenKeyboard.isSupported || inviteKeyboard!=null) return;
            UnbindKeyboard();
            inviteKeyboard=TouchScreenKeyboard.Open(WatchForm?watchAddress:address,TouchScreenKeyboardType.URL,
                false,false,false,false,WatchForm?"http://":"",96);
        }

        void UnbindKeyboard()
        {
            EndName();
            if(inviteKeyboard!=null) {inviteKeyboard.active=false;inviteKeyboard=null;}
            if(bound!=null) bound.onTextInput-=AddressKey;
            bound=null;
        }

        void AddressKey(char key)
        {
            if(!CanType) return;
            if(WatchForm)
            {
                if(watchAddress.Length<96 && "0123456789.:/?=htpwac".IndexOf(key)>=0) watchAddress+=key;
                return;
            }
            if(address.Length<96 && ("0123456789.:/?=htpjoin".IndexOf(key)>=0)) address+=key;
        }

        void HandleAddress()
        {
            if(nickname.Editing) {ReadName();return;}
            if(!CanType) {if(bound!=null || inviteKeyboard!=null) UnbindKeyboard();return;}
            if(inviteKeyboard!=null)
            {
                var status=inviteKeyboard.status;
                if(status==TouchScreenKeyboard.Status.Visible) return;
                if(status==TouchScreenKeyboard.Status.Done)
                {
                    var text=inviteKeyboard.text.Trim();
                    if(WatchForm) watchAddress=text;
                    else address=text;
                    problem="";
                }
                inviteKeyboard=null;
                return;
            }
            if(bound!=Keyboard.current)
            {
                UnbindKeyboard();bound=Keyboard.current;
                if(bound!=null) bound.onTextInput+=AddressKey;
            }
            if(bound==null) return;
            bool ctrl=bound.ctrlKey.isPressed || bound.leftMetaKey.isPressed;
            if(WatchForm)
            {
                if(bound.backspaceKey.wasPressedThisFrame && watchAddress.Length>0)
                    watchAddress=ctrl?"":watchAddress.Substring(0,watchAddress.Length-1);
                if(bound.deleteKey.wasPressedThisFrame || ctrl && bound.aKey.wasPressedThisFrame) watchAddress="";
                if(ctrl && bound.vKey.wasPressedThisFrame)
                {
                    string url=GUIUtility.systemCopyBuffer?.Trim();
                    if(WatchFeed.Address(url,out _,out _)) {watchAddress=url;problem="";}
                    else problem="address";
                }
                return;
            }
            if(bound.backspaceKey.wasPressedThisFrame && address.Length>0) address=ctrl?"":address.Substring(0,address.Length-1);
            if(bound.deleteKey.wasPressedThisFrame || ctrl && bound.aKey.wasPressedThisFrame) address="";
            if(ctrl && bound.vKey.wasPressedThisFrame)
            {
                string text=GUIUtility.systemCopyBuffer?.Trim();
                if(Wire.Address(text,out _,out _)) {address=text;problem="";}
                else problem="address";
            }
        }

        string OnlineName(bool host)=>nickname.Value;

        void Host(Mode mode)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if(!LanMenu(LanRole.Host) || adapters==null) return;
            problem="";
            int random=System.Security.Cryptography.RandomNumberGenerator.GetInt32(100_000,1_000_000);
            var match=new Room(random.ToString(),mode,Track,prefs.Skin,challenges:!prefs.ChallengesOff,hostName:OnlineName(true));
            try
            {
                server=new Harbour(match,adapters[device],WebFolder());
            }
            catch(SocketException) { problem="host";return; }
            room=match;
            room.SetDifficulty(prefs.Class);
            deck.ResetGrid();
            StartDiscovery(true);
            UpdateDiscovery();
            page=Page.Lobby;
#endif
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        /// <summary>Keep the browser files beside the app bundle and outside its code signature.</summary>
        static string WebFolder()
        {
            if(Android) return null;
            var dir=new DirectoryInfo(Application.dataPath);
            if(Application.platform==RuntimePlatform.OSXPlayer)
            {
                while(dir!=null && !dir.Name.EndsWith(".app",StringComparison.OrdinalIgnoreCase)) dir=dir.Parent;
            }
            return dir?.Parent==null?null:Path.Combine(dir.Parent.FullName,"Web");
        }
#endif

        // Only the host edits seats, on the same thread that accepts joins and releases stale guests.
        void ArrangeRoom(Op action,int value)
        {
            if(!Hosting || page!=Page.Lobby || room.Run!=null || !deck.CurrentGrid(room.Grid)) return;
            switch(action)
            {
                case Op.ToggleBot: room.ToggleBot(value);break;
                case Op.MoveSeat: room.Swap(value/6,value%6);break;
                case Op.FillBots: room.FillBots();break;
                case Op.ClearBots: room.ClearBots();break;
                case Op.BotSkill: room.SetDifficulty(Cycle(room.Difficulty,value,Race.SkillCount));break;
            }
            deck.CancelMove();
#if !UNITY_WEBGL || UNITY_EDITOR
            UpdateDiscovery();
#endif
        }

        void ReturnToCrew(bool aborted)
        {
            problem=aborted?"left":"";
            run=null; Track=Hosting?room.Course:peer.Track;
            world.Open(Track,true);
            deck.ResetGrid();
            page=Page.Lobby;
        }

        void StartRoom()
        {
            if(Hosting && room.Start()) JoinRace(room.Run);
        }

        void CopyInvite()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if(server==null) return;
            GUIUtility.systemCopyBuffer=RoomInvite;
            copied=Now+2;
#endif
        }

        void Connect(string link)
        {
            if(!LanMenu(LanRole.Join) || Browser && (string.IsNullOrEmpty(invite) || link!=invite)) return;
            if(!Wire.Address(link,out _,out _)) { problem="address";return; }
            UnbindKeyboard();
            StopDiscovery();
            if(Browser && !nickname.Chosen) {nickname.Begin();nickname.Commit();}
            peer=new Follower(link,Now,OnlineName(false));
            problem="";
        }

        void Disconnect(bool send)
        {
            UnbindKeyboard();
            StopDiscovery();
            NetworkRole=LanRole.Choose;
            watchOpen=false;
            CloseFeed();
            discoveryFailed=false;
#if !UNITY_WEBGL || UNITY_EDITOR
#if UNITY_STANDALONE || UNITY_EDITOR
            StopBroadcast();
            EndMobile();
#endif
            server?.Shutdown();server=null;copied=0;
#endif
            if(peer!=null)
            {
                if(send && isActiveAndEnabled) StartCoroutine(peer.Leave());
                else peer.Dispose();
            }
            peer=null;room=null;
        }

        void LeaveLobby(string warning="")
        {
            if(!Online) return;
            var role=NetworkRole;
            Disconnect(true);
            run=null;ShowCourse(prefs.Course);
            OpenLan(role);
            if(!string.IsNullOrEmpty(warning)) problem=warning;
        }

        /// <summary>Bind each heat to one local view, even when a client joins between two rendered frames.</summary>
        void PollNetwork(float dt,Controls input)
        {
            double now=Now;
            RegattaRun active;
            if(Hosting)
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                if(server.Fault!=null) { LeaveLobby("host");return; }
                server.Pump(now);
#endif
                room.Update(now,dt,input);
#if !UNITY_WEBGL || UNITY_EDITOR
                UpdateDiscovery();
#endif
                active=room.Run;
            }
            else
            {
                peer.Poll(now,dt,input);
                // A posted result and its replay belong to the pilot even after the host leaves.
                if(peer.Error=="closed" && run?.Posted==true && run.Race.Finished && peer.Run==run && peer.Last?.finished==true)
                {
                    Disconnect(false);
                    problem="closed";
                    if(page!=Page.Replay) page=Page.Finish;
                    return;
                }
                if(peer.Error!=null) { deck.RemoteRelease=peer.RemoteRelease;LeaveLobby(peer.Error);return; }
                if(!peer.Connected) return;
                active=peer.Run;
            }
            if(active!=null)
            {
                if(active!=run) JoinRace(active);
                return;
            }
            if(page==Page.Lobby) return;
            ReturnToCrew(Hosting?room.Alert=="left":peer.Last.aborted);
        }

        void DrawNetwork()
        {
            if(page==Page.Lan)
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                if(CanBrowse) UpdateDiscovery();
#endif
                if(nickname.Editing) {DrawName();return;}
                deck.Local(Track,adapter,canCycle,NetworkRole==LanRole.Watch?watchAddress:address,problem,peer!=null || audience!=null,invite,
                    nearby,inviteOnly,discoveryFailed,CanBrowse && Now-searchStart<1.8,NetworkRole,nickname.Value);
                return;
            }
            if(Hosting)
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                deck.Lobby(Track,true,room.Event==Mode.Relay,room.Grid,0,room.Difficulty,RoomInvite,Now<copied?"copied":room.Alert,
                    server.WebReady,0,inviteOnly,discoveryFailed,challenges:room.Challenges,share:Desktop,streaming:SharingRace,roster:room.Roster);
#endif
            }
            else
            {
                var msg=peer.Last;
                deck.Lobby(Track,false,msg.mode==(int)Mode.Relay,msg.Grid,msg.seat,msg.Skill,peer.Url,msg.departed?"departed":problem,true,peer.Ping,
                    challenges:msg.challenges,share:Desktop,streaming:SharingRace,roster:peer.Roster);
            }
        }
    }
}
