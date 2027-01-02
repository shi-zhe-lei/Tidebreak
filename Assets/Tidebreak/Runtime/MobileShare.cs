#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.IO;
using System.Net.Sockets;
using Tidebreak.Net;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tidebreak
{
    public sealed partial class Regatta
    {
        // Deliberately separate from the multiplayer transport and its host / guest state.
        Harbour mobile;
        bool mobileIdle,confirmStop,oldPause,oldBackground,needsPaint;
        int oldInterval,oldRate,oldSync;
        string mobileUrl="";
        bool[,] mobileQr;
        Vector2 cursor;
        Vector2Int pixels;
        long sent;
        int transfers;
        bool copyNotice,wasPad;
        internal bool MobileServing=>mobile!=null;

        void MobilePacing(bool focused)
        {
            needsPaint=true;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=focused?12:2;
        }

        /// <summary>Entering setup does not open a socket. Refresh leaves the original pacing snapshot intact.</summary>
        void BeginMobile()
        {
            needsPaint=true;
            if(mobileIdle) return;
            mobileIdle=true;
            oldPause=AudioListener.pause;
            oldRate=Application.targetFrameRate;
            oldSync=QualitySettings.vSyncCount;
            oldInterval=OnDemandRendering.renderFrameInterval;
            oldBackground=Application.runInBackground;
            Application.runInBackground=true;
            AudioListener.pause=true;
            world.Ocean.MobileDisplay(true);
            MobilePacing(Application.isFocused);
        }

        void CloseShare()
        {
            ForgetPhone();
            mobile?.Shutdown();
            mobile=null;
            mobileQr=null;
            mobileUrl="";
            copied=0;
            confirmStop=false;
            needsPaint=true;
        }

        void EndMobile()
        {
            if(!mobileIdle) return;
            CloseShare();
            mobileIdle=false;
            OnDemandRendering.renderFrameInterval=oldInterval;
            Application.runInBackground=oldBackground;
            AudioListener.pause=oldPause;
            QualitySettings.vSyncCount=oldSync;
            Application.targetFrameRate=oldRate;
            world.Ocean.MobileDisplay(false);
            if(!testing) prefs.UpdateRate(true);
            stats.Reset();
        }

        /// <summary>Only this explicit action binds an adapter. Invalid exports never leave a listener open.</summary>
        void StartShare()
        {
            if(adapters==null || mobile!=null) return;
            problem="";
            try
            {
                mobile=Harbour.ServeSolo(adapters[device],WebFolder());
                mobileUrl=mobile.Url;
                mobileQr=LocalQr.Encode(mobileUrl);
            }
            catch(SocketException) { problem="host"; }
            catch(UnauthorizedAccessException) { problem="files"; }
            catch(IOException) { problem="files"; }
        }

        void BackFromMobile()
        {
            if(confirmStop) { confirmStop=false;needsPaint=true;return; }
            if(mobile!=null && mobile.Transfers>0) { confirmStop=true;needsPaint=true;return; }
            EndMobile();
            OpenLan();
            deck.LanFocus=2;
        }

        /// <summary>Freeze adapter selection during transfer and avoid accidental navigation into a race.</summary>
        bool MobileAction(Op action)
        {
            needsPaint=true;
            switch(action)
            {
                case Op.ShareMobile:
                    if(confirmStop) { EndMobile();OpenLan();deck.LanFocus=2; }
                    else StartShare();
                    break;
                case Op.Copy:
                    if(mobile!=null && !confirmStop)
                    {
                        GUIUtility.systemCopyBuffer=mobileUrl;
                        copied=Now+2;
                    }
                    break;
                case Op.LanPrev: case Op.LanNext: case Op.RefreshRooms: return mobile!=null;
                case Op.Back: case Op.Expand: case Op.Quit: return false;
                case Op.Home: if(mobile==null) return false;BackFromMobile();break;
            }
            PhoneAction(action);
            return true;
        }

        /// <summary>Poll only input and tiny transfer counters. No race, audio mix or scene updates on this page.</summary>
        void MobileTick(float dt)
        {
            if(mobile?.Fault!=null) { CloseShare();problem="fault"; }
            bool sessionChange=ReadPhone();
            helm.Read(dt,false);
            var size=new Vector2Int(Screen.width,Screen.height);
            bool notice=Now<copied;
            long bytes=mobile?.BytesSent??0;
            int active=mobile?.Transfers??0;
            if(!needsPaint && !helm.Click && !helm.Back && !helm.Accept && !helm.Expand &&
               !helm.Left && !helm.Right && !helm.Tab && helm.Point==cursor && helm.PadCursor==wasPad &&
               size==pixels && notice==copyNotice && active==transfers && bytes==sent)
            {
                // Keep the last presented image until an interaction, resize or focus event.
                OnDemandRendering.renderFrameInterval=int.MaxValue;
                return;
            }
            OnDemandRendering.renderFrameInterval=1;
            needsPaint=false;cursor=helm.Point;wasPad=helm.PadCursor;
            pixels=size;sent=bytes;transfers=active;copyNotice=notice;
            deck.Begin(cursor,helm.Click && !sessionChange);
            if(shownSession!=0 && !confirmStop) DrawPhone();
            else deck.MobilePanel(adapter,canCycle,mobileUrl,mobileQr,problem,active,bytes,notice,confirmStop);
            if(helm.PadCursor) deck.CursorMark();
            deck.End();
            if(helm.Back) deck.Choose(Op.Back);
            if(helm.Expand) deck.Choose(Op.Expand);
            if(!sessionChange && helm.Accept && (shownSession==0 || confirmStop)) deck.Choose(mobile==null || confirmStop?Op.ShareMobile:Op.Copy);
            if(helm.Left || helm.Right) deck.Choose(helm.Left?Op.LanPrev:Op.LanNext);
            if(helm.Tab) deck.Choose(Op.RefreshRooms);
            if(deck.Command!=Op.None) Act(deck.Command,deck.Value);
        }
    }
}
#endif
