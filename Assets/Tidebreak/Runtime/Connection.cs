using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Tidebreak.Net;
#if !UNITY_WEBGL || UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Net.NetworkInformation;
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
        Keyboard bound;
        string invite="",address="",problem="",adapter="";
        bool canCycle;
#if !UNITY_WEBGL || UNITY_EDITOR
        double copied;
        List<LanAdapter> adapters;
        int device;
        Harbour server;
#endif

        /// <summary>Browser clients may join only a URL served by the selected room itself.</summary>
        void InitializeNetwork()
        {
            if(!Browser || !Wire.Address(Application.absoluteURL,out _,out _)) return;
            invite=Application.absoluteURL;
            OpenLan();Connect(invite);
        }

        void OpenLan()
        {
            problem="";page=Page.Lan;
#if !UNITY_WEBGL || UNITY_EDITOR
            try { adapters=LanAdapter.Available(); }
            catch(Exception error) when(error is NetworkInformationException || error is PlatformNotSupportedException ||
                                        error is NotImplementedException || error is SocketException)
            {
                adapters=new List<LanAdapter>{LanAdapter.Loopback}; problem="host";
            }
            if(testing) adapters=new List<LanAdapter>{LanAdapter.Loopback};
            canCycle=adapters.Count>1;
            device=0;CycleAdapter(0);
#endif
        }

        void CycleAdapter(int step)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if(adapters==null) return;
            device=Cycle(device,step,adapters.Count);
            adapter=adapters[device].Address.ToString();
#endif
        }

        void UnbindKeyboard()
        {
            if(bound!=null) bound.onTextInput-=AddressKey;
            bound=null;
        }

        void AddressKey(char key)
        {
            if(page!=Page.Lan || peer!=null || Browser) return;
            if(address.Length<96 && ("0123456789.:/?=htpjoin".IndexOf(key)>=0)) address+=key;
        }

        void HandleAddress()
        {
            if(Browser || page!=Page.Lan || peer!=null) {if(bound!=null) UnbindKeyboard();return;}
            if(bound!=Keyboard.current)
            {
                UnbindKeyboard();bound=Keyboard.current;
                if(bound!=null) bound.onTextInput+=AddressKey;
            }
            if(bound==null) return;
            bool ctrl=bound.ctrlKey.isPressed || bound.leftMetaKey.isPressed;
            if(bound.backspaceKey.wasPressedThisFrame && address.Length>0) address=ctrl?"":address.Substring(0,address.Length-1);
            if(bound.deleteKey.wasPressedThisFrame || ctrl && bound.aKey.wasPressedThisFrame) address="";
            if(ctrl && bound.vKey.wasPressedThisFrame)
            {
                string text=GUIUtility.systemCopyBuffer?.Trim();
                if(Wire.Address(text,out _,out _)) {address=text;problem="";}
                else problem="address";
            }
        }

        void Host(Mode mode)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if(Online || adapters==null) return;
            problem="";
            int random=System.Security.Cryptography.RandomNumberGenerator.GetInt32(100_000,1_000_000);
            var match=new Room(random.ToString(),mode,Track,prefs.Skin);
            try
            {
                server=new Harbour(match,adapters[device],WebFolder());
            }
            catch(SocketException) { problem="host";return; }
            room=match;
            page=Page.Lobby;
#endif
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        /// <summary>Keep the browser files beside the app bundle and outside its code signature.</summary>
        static string WebFolder()
        {
            var dir=new DirectoryInfo(Application.dataPath);
            if(Application.platform==RuntimePlatform.OSXPlayer)
            {
                while(dir!=null && !dir.Name.EndsWith(".app",StringComparison.OrdinalIgnoreCase)) dir=dir.Parent;
            }
            return dir?.Parent==null?null:Path.Combine(dir.Parent.FullName,"Web");
        }
#endif

        void StartRoom()
        {
            if(Hosting && room.Start()) JoinRace(room.Run);
        }

        void CopyInvite()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if(server==null) return;
            GUIUtility.systemCopyBuffer=server.Url;
            copied=Now+2;
#endif
        }

        void Connect(string link)
        {
            if(Online || string.IsNullOrEmpty(link) && Browser) return;
            peer=new Follower(link,Now);
            problem="";
        }

        void Disconnect(bool send)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            server?.Dispose();server=null;copied=0;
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
            Disconnect(true);
            run=null;ShowCourse(prefs.Course);
            OpenLan();problem=warning;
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
                active=room.Run;
            }
            else
            {
                peer.Poll(now,dt,input);
                if(peer.Error!=null) { LeaveLobby(peer.Error);return; }
                if(!peer.Connected) return;
                active=peer.Run;
            }
            if(active!=null)
            {
                if(active!=run) JoinRace(active);
                return;
            }
            if(page==Page.Lobby) return;
            problem=run==null?"":"left";
            run=null; Track=Hosting?room.Course:peer.Track;
            world.Open(Track,true);
            page=Page.Lobby;
        }

        void DrawNetwork()
        {
            if(page==Page.Lan)
            {
                deck.Local(Track,adapter,canCycle,address,problem,peer!=null,invite);
                return;
            }
            if(Hosting)
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                deck.Lobby(Track,true,room.Event==Mode.Relay,room.Seats,0,server.Url,Now<copied?"copied":room.Alert,server.WebReady,0);
#endif
            }
            else
            {
                var msg=peer.Last;
                deck.Lobby(Track,false,msg.mode==(int)Mode.Relay,msg.slots,msg.seat,peer.Url,problem,true,peer.Ping);
            }
        }
    }
}
