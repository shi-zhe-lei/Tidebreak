#if UNITY_STANDALONE || UNITY_EDITOR
using Tidebreak.Net;
using UnityEngine;

namespace Tidebreak
{
    public sealed partial class Regatta
    {
        int shownSession,slot,sentChange,seenAck;
        readonly System.Collections.Generic.Queue<(Op action,string restore)> edits=new();
        bool waiting,watching,previewSlow;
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
            edits.Clear();
            watching=waiting=previewSlow=false;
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
                bool left=shownSession!=0 && link.DepartedEpoch==shownSession;
                ForgetPhone();
                problem=left && session==0?"phoneleft":"";
                shownSession=session;
                if(session!=0) backup=MobileProfile.Load(slot);
            }
            if(switched) {needsPaint=true;waiting=link.Pending;}
            if(session==0) return switched;
            if(watching!=link.Preview)
            {
                watching=link.Preview;
                pictureAt=Now;previewSlow=false;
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
                    notice=ack>0?deck.T("手机已应用设置","Applied on phone"):deck.T("设置未生效，请检查版本","Check the game version");
                    sentChange=0;
                    if(ack<0) edits.Clear();
                    else SendNextEdit();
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
                    // Reuse a writable texture for subsequent frames, including a new size after rotation.
                    if(lastPicture.LoadImage(image,false)) {needsPaint=true;pictureAt=Now;previewSlow=false;}
                    else ClearPicture();
                }
                if(lastPicture && Now-pictureAt>2) ClearPicture();
                if(!lastPicture && !previewSlow && Now-pictureAt>3)
                {
                    previewSlow=true;
                    needsPaint=true;
                }
            }
            return switched;
        }

        void DrawPhone()
        {
            var link=mobile.Channel;
            string status=profile==null && !waiting?deck.T("等待手机发送设置","Waiting for phone settings"):notice;
            deck.CompanionPanel(mobileUrl,link.Code,waiting,watching,lastPicture,slot,backup!="",
                profile?.Quality??0,profile?.View??0,profile?.Muted??false,status,previewSlow);
        }

        /// <summary>Apply consecutive taps in order, using the values the phone returned with its last acknowledgement.</summary>
        void SendNextEdit()
        {
            if(sentChange!=0 || edits.Count==0 || !MobileProfile.TryRead(currentProfile,out var next)) return;
            var edit=edits.Dequeue();
            string change;
            switch(edit.action)
            {
                case Op.LoadMobile: change="P"+edit.restore;break;
                case Op.MobileQuality: next.Quality=Cycle(next.Quality,1,Preferences.Presets);change="Q"+next.Encode();break;
                case Op.MobileView: next.View=Cycle(next.View,1,4);change="V"+next.Encode();break;
                case Op.MobileMute: next.Muted=!next.Muted;change="M"+next.Encode();break;
                default: return;
            }
            sentChange=mobile.Channel.Send(shownSession,change);
            notice=deck.T("正在同步到手机…","Syncing to phone…");
        }

        /// <summary>Keep remote settings confined to the current pairing. Saving a backup affects only the desktop.</summary>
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
            if(profile==null) return;
            if(action==Op.SaveMobile)
            {
                if(sentChange!=0) {notice=deck.T("请等同步完成后再保存","Wait for sync before saving");return;}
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
            }
            if(action!=Op.MobileQuality && action!=Op.MobileView && action!=Op.MobileMute &&
                (action!=Op.LoadMobile || backup=="")) return;
            if(edits.Count>=12) {notice=deck.T("请稍等，手机正在同步","Please wait for the phone to sync");return;}
            edits.Enqueue((action,action==Op.LoadMobile?backup:""));
            SendNextEdit();
        }
    }
}
#endif
