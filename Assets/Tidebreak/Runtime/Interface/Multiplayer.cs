using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        string Explain(string error)=>error switch
        {
            "code"=>T("房间码不对，请重新复制邀请地址。","Wrong room code. Copy the new invite."),
            "expired" or "timeout"=>T("连接中断。请确认在同一局域网，房间仍然开放。","Connection lost. Check the LAN and that the room is open."),
            "full"=>T("这个房间已经满员。","That room is full."),
            "version" or "malformed"=>T("无法识别房间，请使用相同的游戏版本。","Use the same game version as the host."),
            "started"=>T("比赛已经开始，请等房主重新开房。","Race in progress. Ask the host to open a new room."),
            "address"=>T("地址无效，粘贴房主发来的完整网址即可。","Invalid address. Paste the host's full invite URL."),
            "host"=>T("无法创建房间。请检查网卡或尝试另一个地址。","Could not host a room. Check the selected network."),
            "left"=>T("有船员离开，已返回准备区。","A pilot left. Back in the lobby."),
            "copied"=>T("邀请网址已复制。","Invite link copied."),
            "" or null=>"",
            _=>T("暂时无法加入，请重试。","Could not join. Try again.")
        };

        public void Local(Course track,string adapter,bool canCycle,string typed,string problem,bool pending,string invite)
        {
            bool browser=Application.platform==RuntimePlatform.WebGLPlayer;
            Modal("LAN    /    "+T(track.Spec.Chinese,track.Spec.English.ToUpperInvariant()),T("局域网","LAN PLAY"),904,browser?537:750);
            float x=px+45,w=panelW-90;
            if(browser)
            {
                ui.Text(T("在同一网络下，打开房主发来的完整网址。","On the same LAN, open the host's invite URL."),x,py+213,25,Milk,false,0,.32f,w);
                ui.Text(T("桌面版可以创建房间，浏览器可以加入。","Host from the desktop edition. Join from a browser."),x,py+270,21,Ice,false,0,.32f,w);
                ui.Text(pending?T("正在连接……","CONNECTING..."):Explain(problem),x,py+359,21,Lime,false,0,.3f,w);
                if(!pending)
                    Button(x,py+430,w-11,64,invite==""?T("返回","BACK"):T("重新加入","REJOIN"),Mark.Next,invite==""?Op.Back:Op.Join,true);
                return;
            }

            ui.Text(T("创建房间","HOST"),x,py+191,23,Lime,false,0,1.1f);
            string ip=adapter=="127.0.0.1"?T("仅本机","THIS DEVICE"):adapter;
            ui.Text(ip,x+w-192,py+191,21,Milk,false,.5f,1,230);
            if(canCycle)
                for(int d=-1;d<=1;d+=2)
                {
                    float at=x+w-192+d*145;
                    ui.Chevron(at,py+191,18,d,Milk,3);
                    if(ui.Click(at-22,py+168,44,46)) Choose(d==1?Op.LanNext:Op.LanPrev);
                }
            float col=(w-30)*.5f;
            void Card(float u,bool pair)
            {
                float y=py+229;
                bool hot=ui.Hot(u,y,col,153);
                ui.Rect(u,y,col,153,hot?Over:C(0x133452),9);
                ui.Rect(u+9,y,col,3,pair?Sky:Lime);
                marks.Draw(pair?Mark.Crew:Mark.Race,u+42,y+50,39,pair?Sky:Lime);
                ui.Text(pair?T("双人合作","TEAM UP"):T("竞速对战","VERSUS"),u+79,y+48,En?38:29,Milk,En,0,1,col-103);
                ui.Text(pair?T("2 人   /   四秒内穿同一扇门","2 PILOTS   /   Link gates within 4 s"):T("2–6 人   /   两圈争先","2–6 PILOTS   /   Two laps"),
                    u+27,y+110,20,Ice,false,0,.2f,col-50);
                if(!pending && ui.Click(u,y,col,153)) Choose(pair?Op.HostRelay:Op.HostDuel);
            }
            Card(x,false); Card(x+col+20,true);
            ui.Text(T("邀请同一网络的朋友，用游戏或浏览器加入。","Share the invite URL with friends on the same LAN."),x,py+422,20,Soft,false,0,.26f,w);
            ui.Rect(x,py+462,w,1.4f,A(Ice,90));
            ui.Text(T("加入房间","JOIN"),x,py+509,23,Lime,false,0,1);
            float entry=w-201;
            ui.Rect(x,py+552,entry,66,C(0x142f4a));
            ui.Rect(x,py+616,entry,2,Sky);
            string hint=T("粘贴邀请网址  /  Ctrl + V","Paste invite URL  /  Ctrl + V");
            string cursor=Repeat(Time.unscaledTime,1)<.58f?"|":"";
            ui.Text(typed==""?hint:typed+cursor,x+19,py+586,22,typed==""?Soft:Milk,false,0,0,entry-39);
            if(!pending) Button(x+entry+14,py+552,175,66,T("加入","JOIN"),Mark.Next,Op.Join);
            ui.Text(pending?T("正在连接……","CONNECTING..."):Explain(problem),x,py+675,21,Lime,false,0,.37f,w);
        }

        public void Lobby(Course track,bool host,bool pair,int seats,int seat,string url,string problem,bool hasWeb,int ping)
        {
            Modal("LAN    /    "+T(track.Spec.Chinese,track.Spec.English.ToUpperInvariant()),pair?T("双人合作","TEAM UP"):T("竞速对战","VERSUS"),924,721);
            float x=px+47,w=panelW-94;
            string text=pair?T("两艇在四秒内穿过同一扇门，累计同步 ","Cross each gate together within 4 s. Target  ")+(6+track.Id*2)+T(" 次。"," links."):
                T("和朋友赛两圈。最先过终点的艇获胜。","Two laps. First across the line wins.");
            ui.Text(text,x,py+195,23,Ice,false,0,.43f,w);
            int capacity=pair?2:6;
            for(int i=0;i<capacity;i++)
            {
                float step=w/capacity, sx=x+i*step;
                bool filled=i<seats, you=i==seat;
                ui.Rect(sx,py+247,step-11,116,filled?(you?Lime:Over):C(0x132a43),6);
                var fg=filled?(you?Ink:Milk):A(Ice,97);
                ui.Text(filled?"P"+(i+1):"+",sx+step*.5f-3,py+287,44,fg,true,.5f);
                string title=!filled?T("空位","OPEN"):you?T("你","YOU"):i==0?T("房主","HOST"):T("就绪","READY");
                ui.Text(title,sx+step*.5f-3,py+332,18,fg,false,.5f,1);
            }
            if(host)
            {
                ui.Text(hasWeb?T("邀请网址  ·  浏览器可直接打开","INVITE URL    /    Browser ready"):T("邀请网址  ·  仅原生版","INVITE URL    /    Native only"),
                    x,py+412,20,Soft,false,0,.62f,w);
                ui.Text(url,x,py+468,24,Milk,false,0,.26f,w-194);
                Button(x+w-174,py+441,159,57,T("复制","COPY"),Mark.Next,Op.Copy);
            }
            else
            {
                ui.Text(T("等待房主开始","WAITING FOR THE HOST"),x,py+436,26,Lime);
                ui.Text("RTT   /   "+ping+" ms",x+w,py+436,21,Ice,false,1);
            }
            string note=host&&seats==1?T("还需要 1 位船员。","Waiting for one more pilot."):"";
            if(host && url.Contains("127.0.0.1")) note=T("仅限本机测试，其他设备请在上页选择局域网地址。","Local test only. Choose a LAN address for other devices.");
            ui.Text(string.IsNullOrEmpty(problem)?note:Explain(problem),x,py+548,20,Lime,false,0,.29f,w);
            float half=(w-44)*.54f;
            if(host && seats>=2) Button(x,py+609,half,67,T("出发","START"),Mark.Race,Op.BeginRoom,true);
            Button(x+half+25,py+609,w-half-38,67,T("离开房间","LEAVE"),Mark.Back,Op.Leave);
        }

        public void Reconnecting()=>Banner(T("正在恢复连接……","RECONNECTING..."),H*.39f,Lime);
    }
}
