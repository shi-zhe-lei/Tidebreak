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
            float height=ui.TouchUI?76:57;
            ui.Rect(M-w*.5f,y,w,height,C(0x03172b,239),5);
            ui.Text(PhoneMessage(reason),M,y+height*.5f,ui.TouchUI?26:21,Lime,En,.5f,.38f,w-30);
        }

        string PhoneMessage(string reason)=>reason switch {
            "busy"=>T("已有手机连接，请先断开。","Another phone is connected."),
            "version"=>T("版本不一致，请重新扫码打开电脑上的新版。","Versions differ. Scan the PC code again to reload."),
            "gone"=>T("电脑已结束连接，可继续单机。","PC disconnected. You can keep playing."),
            "closed"=>T("电脑已停止服务，可继续单机。","Sharing ended. You can keep playing."),
            "offline"=>T("电脑连接中断，可继续单机。","Connection lost. You can keep playing."),
            _=>T("无需连接也能玩。","Play solo without pairing.")};

        // A pilot may start a steering swipe over the disconnect icon. Commit only a short tap.
        internal struct PhoneTap
        {
            int owner;
            Vector2 start;
            bool active;

            internal bool Read(bool pressed,int id,Vector2 down,Vector2 position,bool held,bool ended,Rect box)
            {
                if(pressed) {owner=id;start=down;active=box.Contains(down);}
                if(!active) return false;
                if(id!=owner || !box.Contains(position) || (position-start).sqrMagnitude>box.width*box.width*.09f)
                    active=false;
                bool tap=active && ended;
                if(!held || ended) active=false;
                return tap;
            }
        }
        PhoneTap phoneTap;

        bool EndPhoneTap(Rect area)
        {
            bool click=ui.ExactClick(area.x,area.y,area.width,area.height);
            var screen=UnityEngine.InputSystem.Touchscreen.current;
            if(screen==null) {phoneTap=default;return click;}
            var finger=screen.primaryTouch;
            bool held=finger.press.isPressed;
            bool up=screen.wasUpdatedThisFrame && finger.phase.ReadValue()==UnityEngine.InputSystem.TouchPhase.Ended;
            if(!held && !up) {phoneTap=default;return click;}
            var position=Logical(finger.position.ReadValue(),ui.Origin,H,ui.Scale);
            return phoneTap.Read(click,finger.touchId.ReadValue(),ui.Pointer,position,held,up,area);
        }

        /// <summary>Keep a disconnect control on the phone, including during live gameplay.</summary>
        internal void PhoneStatus(PhonePeer phone,bool racing=true)
        {
            var ink=phone.Sharing?Ember:Sky;
            if(ui.TouchUI)
            {
                // Keep the status label inert. Steering over it must not end a linked session.
                float b=ui.TapSize,w=b+132,left=M-w*.5f,top=H-b-15;
                if(!racing)
                {
                    phoneTap=default;
                    // The menu below owns all touches. Preserve the visible live-preview indicator.
                    ui.Rect(M-80,0,160,33,C(0x021a2a,235),4);
                    ui.Dot(M-59,16,5,ink);
                    ui.Text(phone.Sharing?T("预览中","LIVE"):T("已连接","LINKED"),M+11,16,20,Milk,En,.5f,.33f,116);
                    return;
                }
                ui.Rect(left,top,w,b,C(0x021a2a,225),4);
                ui.Dot(left+66,top+b*.29f,6,ink);
                ui.Text(phone.Sharing?T("预览中","LIVE"):T("已连接","LINKED"),left+66,top+b*.68f,23,Milk,En,.5f,.42f,110);
                bool hot=ui.ExactHot(left+132,top,b,b);
                ui.Rect(left+132,top,b,b,hot?Ember:A(ink,38));
                marks.Draw(Mark.Close,left+132+b*.5f,top+b*.5f,b*.39f,Milk);
                if(EndPhoneTap(new Rect(left+132,top,b,b))) Choose(Op.PhoneEnd);
                return;
            }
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
            bool touch=ui.TouchUI;
            float b=touch?ui.TapSize:68;
            Modal("TIDEBREAK    /    MOBILE",T("连接电脑","CONNECT TO PC"),touch?1_046:920,touch?759:689);
            float x=px+44,w=panelW-93,half=(w-24)*.5f;
            float action=py+(touch?759-b-44:579);
            if(touch && !phone.Active) half=(w-28)*.39f;
            float next=x+half+(touch?25:20),second=touch?w-half-36:half;
            void Line(float y,string text,Color32 tint,int size=23)
                =>ui.Text(text,M,py+y,touch?size+5:size,tint,En,.5f,.4f,w-10);
            if(!phone.Active)
            {
                Line(228,T("可选连接","OPTIONAL LINK"),Sky,35);
                Line(307,T("配对后，电脑可保存、修改或恢复游戏设置，","Pair to let the PC save, change or restore game settings"),Milk);
                Line(350,T("并能开启游戏画面预览。","and start a live preview of this game."),Milk);
                Line(415,T("设置直接生效，断开即停止。仅与可信电脑配对。","Changes apply immediately. Disconnect at any time."),Ice,20);
                Line(502,PhoneMessage(phone.Message),Lime,21);
                Button(x,action,half,b,T("返回","BACK"),Mark.Back,Op.Back);
                Button(next,action,second,b,T("同意并配对","AGREE & PAIR"),Mark.Pin,Op.PhonePair,true);
                return;
            }
            Line(224,phone.Linked?T("已配对","PAIRED"):T("等待电脑确认","WAITING FOR YOUR PC"),Sky,30);
            if(touch)
            {
                ui.Shade(M,py+332,w*.46f,104,A(Sky,32));
                ui.Text(phone.Code,M,py+332,103,Lime,true,.5f,9,w*.83f,hullDigits:true);
            }
            else Line(333,phone.Code,Lime,86);
            Line(touch?456:428,phone.Linked?phone.Sharing?T("电脑正在预览游戏画面","GAME PREVIEW LIVE"):T("画面预览已关闭","GAME PREVIEW OFF"):
                T("请在电脑核对上方数字，再点同意配对。","Check this code on your PC and accept the request."),Milk,24);
            Line(touch?529:494,T("断开后仍可在手机上继续游戏。","Disconnect at any time and keep playing."),Ice,20);
            Button(x,action,half,b,T("断开连接","DISCONNECT"),Mark.Stop,Op.PhoneEnd);
            Button(next,action,second,b,T("返回游戏","RETURN"),Mark.Home,Op.Back,true);
        }
    }
}
