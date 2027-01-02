using UnityEngine;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        string WatchLabel(bool live,bool compact=false)=>live?T("分享中","ON AIR"):
            compact?T("邀人观战","SHARE"):T("邀请观战","INVITE VIEWERS");

        /// <summary>A spectator link is separate from a race invitation. Never reserve a seat here.</summary>
        void WatchEntry(string typed,string problem,bool pending,bool browser)
        {
            bool touch=ui.TouchUI;
            Modal("LIVE    /    LAN",T("观看比赛","SPECTATE"),touch?1_114:878,touch?662:579);
            float x=px+45,w=panelW-90;
            ui.Text(T("从电脑的准备区或暂停菜单获取观战网址。","Ask a pilot for the spectator link from the lobby or pause menu."),
                x,py+202,touch?28:23,Ice,false,0,.3f,w);
            ui.Text(T("不占席位，可切换赛艇和机位。","Switch boats and cameras without taking a seat."),
                x,py+(touch?253:242),touch?25:21,Milk,false,0,.34f,w);
            if(touch)
            {
                if(browser || pending) ui.Text(typed,x,py+353,26,Milk,false,0,.23f,w);
                else TouchInvite(x,py+306,w,typed,android?T("点击输入或粘贴观战网址","Tap to enter or paste a spectator URL"):
                    T("粘贴观战网址","Paste the spectator link"),android);
            }
            else
            {
                ui.Rect(x,py+285,w,68,C(0x12344d));
                ui.Rect(x,py+351,w,2,Sky);
                if(android && !pending && ui.Click(x,py+285,w,68)) Choose(Op.EditInvite);
                string hint=android?T("点击输入或粘贴观战网址","Tap to enter or paste a spectator URL"):T("粘贴观战网址","Paste spectator link")+(Application.platform==RuntimePlatform.OSXPlayer?"   Cmd + V":"   Ctrl + V");
                ui.Text(typed==""?hint:typed+(!browser && !pending && Mathf.Repeat(Time.unscaledTime,1)<.55f?"|":""),
                    x+17,py+318,23,typed==""?Soft:Milk,false,0,.18f,w-34);
            }
            string tip=pending?T("正在连接比赛……","CONNECTING..."):problem switch {
                "code" or "address"=>T("请使用有效的观战网址，参赛邀请不能用于观战。","Please paste a valid spectator link."),
                "version"=>VersionNotice(),
                "closed"=>T("对方已停止分享比赛。","The pilot stopped sharing the race."),
                "timeout" or "expired"=>T("观战已断开。请确认对方还在分享。","Connection lost. Check that the pilot is still sharing."),
                "busy"=>T("观战连接已满，请稍后再试。","Spectator service busy. Try again shortly."),
                "" or null when android=>T("请确认与对方在同一网络。","Connect both devices to the same network."),
                "" or null=>T("手机可直接扫描电脑上的观战二维码。","On a phone, scan the spectator code on the computer."),
                _=>T("无法读取比赛，请确认双方游戏版本相同。","Cannot read the race. Check that both versions match.")
            };
            if(touch)
            {
                ui.Text(tip,x,py+454,25,string.IsNullOrEmpty(problem)?Sky:Lime,false,0,.26f,w);
                float left=w*.34f-19,b=ui.TapSize;
                Button(x,py+529,left,b,pending?T("取消","CANCEL"):T("返回","BACK"),Mark.Back,Op.Back);
                if(!pending && (!browser || !string.IsNullOrEmpty(typed)))
                    Button(x+left+24,py+529,w-left-40,b,browser?T("重新连接","RECONNECT"):T("进入观战","WATCH"),Mark.Next,Op.WatchConnect,true);
                return;
            }
            ui.Text(tip,x,py+402,21,string.IsNullOrEmpty(problem)?Sky:Lime,false,0,.26f,w);
            LabelButton(x+6,py+498,pending?T("取消","CANCEL"):T("返回","BACK"),Mark.Back,Op.Back,143);
            if(!pending) Button(x+w*.34f,py+462,w*.66f-14,72,
                browser?T("重新连接","RECONNECT"):T("进入观战","WATCH"),Mark.Next,Op.WatchConnect,true);
        }

        /// <summary>Make active sharing visible even after the invitation has been dismissed.</summary>
        internal void OnAir(bool racing)
        {
            // Keep the top-centre speed readout clear during a broadcast.
            float x=racing?W-Pad-156:M-78,y=racing?(Tall?229:126):5;
            ui.Rect(x,y,156,34,C(0x001729,210),4);
            ui.Dot(x+18,y+17,5,Ember);
            ui.Text(T("观战已开放","ON AIR")+"   F8",x+91,y+17,17,Milk,En,.5f,.48f,118);
            if(ui.Click(x,y,156,34)) Choose(Op.WatchOpen);
        }

        internal void FinishedEarly()
        {
            float width=ui.TouchUI?428:344;
            Button(M-width*.5f-7,H*.62f,width,ui.TouchUI?ui.TapSize:67,T("观战其他艇","WATCH RACE"),Mark.Replay,Op.WatchCrew,true);
        }
    }
}
