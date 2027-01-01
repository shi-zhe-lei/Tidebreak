#if !UNITY_WEBGL || UNITY_EDITOR
using Tidebreak.Net;
using UnityEngine;

namespace Tidebreak
{
    public sealed partial class Regatta
    {
        int shownSession,slot,sentChange,seenAck;
        bool waiting,watching;
        Texture2D lastPicture;
        double pictureAt,confirmSaveUntil;
        string currentProfile="",backup="",notice="";
        MobileProfile profile;

        /// <summary>Reject oversized or truncated JPEG headers before asking Unity to allocate image storage.</summary>
        internal static bool SmallJpeg(byte[] image)
        {
            if(image==null || image.Length<16 || image.Length>MobileChannel.MaxFrame ||
               image[0]!=255 || image[1]!=216 || image[^2]!=255 || image[^1]!=217) return false;
            bool sized=false;
            int i=2;
            while(i+4<image.Length)
            {
                if(image[i++]!=255) return false;
                int type=image[i++];
                int n=image[i]*256+image[i+1];
                if(n<2 || i+n>image.Length-2) return false;
                if(type==218) return sized;
                if(type==192 || type==194)
                {
                    if(sized || n<11 || image[i+2]!=8) return false;
                    int height=image[i+3]*256+image[i+4],width=image[i+5]*256+image[i+6];
                    if(width<1 || width>480 || height<1 || height>480) return false;
                    sized=true;
                }
                else if(type!=196 && type!=219 && type!=221 && type!=254 && (type<224 || type>239)) return false;
                i+=n;
            }
            return false;
        }

        void ClearPicture()
        {
            if(!lastPicture) return;
            deck.ClearMobileFrame();
            Destroy(lastPicture);lastPicture=null;
            needsPaint=true;
        }

        void ForgetPhone()
        {
            ClearPicture();
            currentProfile=backup=notice="";
            shownSession=sentChange=seenAck=0;
            watching=waiting=false;
            profile=null;
            confirmSaveUntil=0;
        }

        /// <summary>Consume at most one recent frame. Keep the button bound to the code the pilot actually saw.</summary>
        bool ReadPhone()
        {
            var link=mobile?.Channel;
            if(link==null) return false;
            link.Expire();
            int session=link.Epoch;
            bool switched=shownSession!=session || waiting!=link.Pending;
            if(shownSession!=session)
            {
                ForgetPhone();
                shownSession=session;
                if(session!=0) backup=MobileProfile.Load(slot);
            }
            if(switched) {needsPaint=true;waiting=link.Pending;}
            if(session==0) return switched;
            if(watching!=link.Preview)
            {
                watching=link.Preview;
                if(!watching) ClearPicture();
                needsPaint=true;
            }
            string packet=link.Settings;
            if(packet!=currentProfile)
            {
                currentProfile=packet;
                MobileProfile.TryRead(packet,out profile);
                needsPaint=true;
            }
            if(confirmSaveUntil>0 && Now>confirmSaveUntil)
            {
                confirmSaveUntil=0;
                notice="";
                needsPaint=true;
            }
            int ack=link.Ack;
            if(ack!=seenAck)
            {
                seenAck=ack;
                if(sentChange>0 && (sentChange==ack || sentChange==-ack))
                {
                    notice=ack>0?deck.T("手机已应用设置","Applied on phone"):deck.T("手机已拒绝修改","Declined on phone");
                    sentChange=0;
                    needsPaint=true;
                }
            }
            if(watching)
            {
                var image=link.TakeFrame();
                if(SmallJpeg(image))
                {
                    if(!lastPicture) lastPicture=new Texture2D(2,2,TextureFormat.RGB24,false)
                        {name="Phone preview",wrapMode=TextureWrapMode.Clamp};
                    if(lastPicture.LoadImage(image,true)) {needsPaint=true;pictureAt=Now;}
                    else ClearPicture();
                }
                if(lastPicture && Now-pictureAt>2) ClearPicture();
            }
            return switched;
        }

        void DrawPhone()
        {
            var link=mobile.Channel;
            string status=profile==null && !waiting?deck.T("等待手机发送设置","Waiting for phone settings"):notice;
            deck.CompanionPanel(mobileUrl,link.Code,waiting,watching,lastPicture,slot,backup!="",
                profile?.Quality??0,profile?.View??0,profile?.Muted??false,status);
        }

        /// <summary>Propose a single change or a whole backup. Only the paired phone can apply it.</summary>
        void PhoneAction(Op action)
        {
            var link=mobile?.Channel;
            if(link==null || shownSession==0 || shownSession!=link.Epoch) return;
            if(action!=Op.SaveMobile && confirmSaveUntil!=0) { confirmSaveUntil=0;notice=""; }
            if(action==Op.DropMobile) { link.Drop(shownSession);return; }
            if(action==Op.AllowMobile) { link.Allow(shownSession);return; }
            if(!link.Connected) return;
            if(action==Op.PreviewMobile) {link.SetPreview(shownSession,!watching);return;}
            if(action==Op.MobileSlot)
            {
                slot=(slot+1)%3;
                backup=MobileProfile.Load(slot);notice="";return;
            }
            if(!MobileProfile.TryRead(currentProfile,out var next)) return;
            string change;
            switch(action)
            {
                case Op.SaveMobile:
                    if(backup!="" && backup!=currentProfile && Now>=confirmSaveUntil)
                    {
                        notice=deck.T("再次点击保存，覆盖这个槽位","Press SAVE again to overwrite this slot");
                        confirmSaveUntil=Now+4;
                        return;
                    }
                    MobileProfile.Save(slot,currentProfile);
                    backup=MobileProfile.Load(slot);
                    confirmSaveUntil=0;
                    notice=deck.T("手机配置已保存到电脑","Phone settings saved on this computer");
                    return;
                case Op.LoadMobile: if(backup=="") return;change="P"+backup;break;
                case Op.MobileQuality: next.Quality=Cycle(next.Quality,1,Preferences.Presets);change="Q"+next.Encode();break;
                case Op.MobileView: next.View=Cycle(next.View,1,4);change="V"+next.Encode();break;
                case Op.MobileMute: next.Muted=!next.Muted;change="M"+next.Encode();break;
                default: return;
            }
            if(sentChange==0) sentChange=link.Send(shownSession,change);
            notice=deck.T("请在手机主菜单打开电脑连接并确认","Review the request on the phone's main menu");
        }
    }
}
#endif
