using UnityEngine;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        internal void ClearMobileFrame()=>ui.MobileFrame(null,0,0,0,0);

        /// <summary>Keep a disconnect control on the phone, including during live gameplay.</summary>
        internal void PhoneStatus(PhonePeer phone)
        {
            var ink=phone.Sharing?Ember:Sky;
            float x=M-92,y=H-46;
            ui.Rect(x,y,184,41,C(0x021a2a,220),5);
            ui.Dot(x+20,y+20,5,ink);
            string text=phone.Sharing?T("预览中  ×","LIVE   ×"):phone.Offer!=null?
                T("主菜单有配置  ×","REVIEW AT HOME   ×"):T("电脑连接  ×","PC LINK   ×");
            ui.Text(text,x+101,y+20,18,Milk,En,.5f,.5f,137);
            if(ui.Click(x,y,190,46)) Choose(Op.PhoneEnd);
        }

        /// <summary>Control and consent stay on the phone. No pending change interrupts a race.</summary>
        internal void PhonePanel(PhonePeer phone)
        {
            Modal("TIDEBREAK    /    MOBILE",T("连接电脑","CONNECT TO PC"),920,689);
            float x=px+44,w=panelW-93,half=(w-24)*.5f;
            void Line(float y,string text,Color32 tint,int size=23)
                =>ui.Text(text,M,py+y,size,tint,En,.5f,.4f,w-10);
            if(phone.Offer!=null)
            {
                var p=phone.Offer;
                Line(218,T("电脑请求修改手机设置","YOUR PC PROPOSES A CHANGE"),Lime,32);
                string view=p.View switch {0=>T("追尾","CHASE"),1=>T("艇首","BOW"),2=>T("远景","WIDE"),_=>T("座舱","COCKPIT")};
                Line(299,T("画质   ","QUALITY   ")+Preset(p.Quality),Ice,28);
                Line(350,T("视角   ","CAMERA   ")+view,Ice,28);
                Line(401,T("静音   ","MUTE   ")+Toggle(p.Muted),Ice,28);
                Line(487,phone.Change switch {
                    'Q'=>T("只修改画质预设。","Only the quality preset will change."),
                    'V'=>T("只修改驾驶视角。","Only the camera will change."),
                    'M'=>T("只修改静音设置。","Only mute will change."),
                    _=>T("将恢复整份配置，含音量、语言、涂装和高级画质。","Restore all options including sound, language, livery and graphics.")},Milk,20);
                Line(531,T("不会替换成绩和故事进度。","Your records and story progress stay intact."),Soft,19);
                Button(x,py+579,half,68,T("拒绝","DECLINE"),Mark.Close,Op.PhoneDecline);
                Button(x+half+20,py+579,half,68,T("应用","APPLY"),Mark.Next,Op.PhoneApply,true);
                return;
            }
            if(!phone.Active)
            {
                Line(228,T("可选连接","OPTIONAL LINK"),Sky,35);
                Line(307,T("配对后，电脑可保存手机游戏配置，","Pair to let the PC save game settings"),Milk);
                Line(350,T("并能开启游戏画面预览。","and start a live preview of this game."),Milk);
                Line(415,T("设置修改需你确认。仅在可信网络中配对。","You approve changes. Pair only on a trusted LAN."),Ice,20);
                Line(502,phone.Message switch {
                    "busy"=>T("已有手机连接，请先断开。","Another phone is connected."),
                    "gone"=>T("电脑已结束连接，可继续单机。","Connection closed. You can keep playing."),
                    "offline"=>T("请检查电脑是否仍在分享游戏。","Check that the PC is still sharing."),
                    _=>T("无需连接也能玩。","Play solo without pairing.")},Lime,21);
                Button(x,py+579,half,68,T("返回","BACK"),Mark.Back,Op.Back);
                Button(x+half+20,py+579,half,68,T("请求配对","PAIR"),Mark.Pin,Op.PhonePair,true);
                return;
            }
            Line(224,phone.Linked?T("已配对","PAIRED"):T("等待电脑确认","WAITING FOR YOUR PC"),Sky,30);
            Line(333,phone.Code,Lime,86);
            Line(428,phone.Linked?phone.Sharing?T("电脑正在预览游戏画面","GAME PREVIEW LIVE"):T("画面预览已关闭","GAME PREVIEW OFF"):
                T("请在电脑核对上方数字，再点同意配对。","Check this code on your PC and accept the request."),Milk,24);
            Line(494,T("断开后仍可在手机上继续游戏。","Disconnect at any time and keep playing."),Ice,20);
            Button(x,py+579,half,68,T("断开连接","DISCONNECT"),Mark.Stop,Op.PhoneEnd);
            Button(x+half+20,py+579,half,68,T("返回游戏","RETURN"),Mark.Home,Op.Back,true);
        }
    }
}
