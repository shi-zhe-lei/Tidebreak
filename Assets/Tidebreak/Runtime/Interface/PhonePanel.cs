using UnityEngine;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        internal void ClearMobileFrame()=>ui.MobileFrame(null,0,0,0,0);

        internal void PhoneEnded(string reason)
        {
            float w=Mathf.Min(W-2*Pad,614),y=H*.15f;
            ui.Rect(M-w*.5f,y,w,57,C(0x03172b,239),5);
            ui.Text(PhoneMessage(reason),M,y+29,21,Lime,En,.5f,.38f,w-30);
        }

        string PhoneMessage(string reason)=>reason switch {
            "busy"=>T("已有手机连接，请先断开。","Another phone is connected."),
            "version"=>T("版本不一致，请重新扫码打开电脑上的新版。","Versions differ. Scan the PC code again to reload."),
            "gone"=>T("电脑已结束连接，可继续单机。","PC disconnected. You can keep playing."),
            "closed"=>T("电脑已停止服务，可继续单机。","Sharing ended. You can keep playing."),
            "offline"=>T("电脑连接中断，可继续单机。","Connection lost. You can keep playing."),
            _=>T("无需连接也能玩。","Play solo without pairing.")};

        /// <summary>Keep a disconnect control on the phone, including during live gameplay.</summary>
        internal void PhoneStatus(PhonePeer phone)
        {
            var ink=phone.Sharing?Ember:Sky;
            float x=M-92,y=H-46;
            ui.Rect(x,y,184,41,C(0x021a2a,220),5);
            ui.Dot(x+20,y+20,5,ink);
            string text=phone.Sharing?T("预览中  ×","LIVE   ×"):T("电脑连接  ×","PC LINK   ×");
            ui.Text(text,x+101,y+20,18,Milk,En,.5f,.5f,137);
            if(ui.Click(x,y,190,46)) Choose(Op.PhoneEnd);
        }

        /// <summary>Explain the scope once before pairing. Disconnection stays available during play.</summary>
        internal void PhonePanel(PhonePeer phone)
        {
            Modal("TIDEBREAK    /    MOBILE",T("连接电脑","CONNECT TO PC"),920,689);
            float x=px+44,w=panelW-93,half=(w-24)*.5f;
            void Line(float y,string text,Color32 tint,int size=23)
                =>ui.Text(text,M,py+y,size,tint,En,.5f,.4f,w-10);
            if(!phone.Active)
            {
                Line(228,T("可选连接","OPTIONAL LINK"),Sky,35);
                Line(307,T("配对后，电脑可保存、修改或恢复游戏设置，","Pair to let the PC save, change or restore game settings"),Milk);
                Line(350,T("并能开启游戏画面预览。","and start a live preview of this game."),Milk);
                Line(415,T("设置直接生效，断开即停止。仅与可信电脑配对。","Changes apply immediately. Disconnect at any time."),Ice,20);
                Line(502,PhoneMessage(phone.Message),Lime,21);
                Button(x,py+579,half,68,T("返回","BACK"),Mark.Back,Op.Back);
                Button(x+half+20,py+579,half,68,T("同意并配对","AGREE & PAIR"),Mark.Pin,Op.PhonePair,true);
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
