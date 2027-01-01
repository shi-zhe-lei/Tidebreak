using System.Collections.Generic;
using Tidebreak.Net;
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

        /// <summary>Desktop room browser with direct invitations retained on both platforms.</summary>
        public void Local(Course track,string adapter,bool canCycle,string typed,string problem,bool pending,string invite,
                          IReadOnlyList<Listing> rooms,bool privateRoom,bool failed,bool searching)
        {
            bool browser=Application.platform==RuntimePlatform.WebGLPlayer;
            Modal("LAN    /    "+T(track.Spec.Chinese,track.Spec.English.ToUpperInvariant()),T("局域网","LAN PLAY"),browser?904:1_020,browser?537:849);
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

            float header=py+189;
            string ip=adapter=="127.0.0.1"?T("仅本机","THIS DEVICE"):adapter;
            ui.Text(T("附近房间","NEARBY ROOMS"),x,header,23,Lime,false,0,.75f,w-326);
            int pages=Max(1,(rooms.Count+2)/3);
            RoomPage=Clamp(RoomPage,0,pages-1);
            if(!pending)
            {
                float ax=x+w-173;
                ui.Text(ip,ax,header,20,Milk,false,.5f,.4f,153);
                if(canCycle)
                    for(int d=-1;d<=1;d+=2)
                    {
                        float at=ax+d*98;
                        ui.Chevron(at,header,15,d,Milk,3);
                        if(ui.Click(at-21,header-22,42,44)) Choose(d==1?Op.LanNext:Op.LanPrev);
                    }
                IconButton(x+w-22,header,Mark.Replay,Op.RefreshRooms,44);
            }

            if(pending || rooms.Count==0)
                EmptyRooms(x,py+225,w,pending,failed,searching,adapter=="127.0.0.1");
            else
            {
                int first=RoomPage*3;
                for(int i=first;i<Min(rooms.Count,first+3);i++)
                    RoomRow(rooms[i],i,x,py+225+(i-first)*83,w);
            }
            float status=py+496;
            ui.Dot(x+6,status,4.5f,failed?Ember:Sky);
            string summary=pending?T("正在连接……","CONNECTING..."):
                failed?T("搜索不可用，可通过邀请网址加入。","Discovery unavailable. Use an invite URL."):
                rooms.Count==0?T("自动搜索中","SCANNING"):rooms.Count+T(" 个房间可加入"," AVAILABLE");
            ui.Text(summary,x+23,status,18,Ice,false,0,.65f,w-175);
            if(pages>1 && !pending)
            {
                float cx=x+w-82;
                ui.Text((RoomPage+1)+" / "+pages,cx,status,19,Milk,false,.5f);
                for(int d=-1;d<=1;d+=2)
                {
                    float at=cx+62*d;
                    ui.Chevron(at,status,16,d,Sky,3);
                    if(ui.Click(at-22,status-22,44,44)) Choose(Op.RoomPage,(RoomPage+pages+d)%pages);
                }
            }
            ui.Rect(x,py+525,w,1.4f,A(Ice,69));
            ui.Text(T("创建房间","HOST"),x,py+565,23,Lime,false,0,1);
            float tx=x+w-53;
            ui.Text(privateRoom?T("仅邀请","INVITE ONLY"):T("同网可见","VISIBLE ON LAN"),tx-15,py+565,19,
                privateRoom?Ice:Sky,false,1,.6f,169);
            ui.Rect(tx,py+554,49,22,privateRoom?Over:Sky,3);
            ui.Rect(tx+(privateRoom?5:30),py+558,16,14,privateRoom?Milk:Ink,2);
            if(!pending && ui.Click(tx-183,py+540,239,48)) Choose(Op.Visibility);

            float col=(w-27)*.5f;
            void Card(float u,bool pair)
            {
                float y=py+601;
                bool hot=!pending && ui.Hot(u,y,col,95);
                var accent=pair?Sky:Lime;
                ui.Rect(u,y,col,95,hot?Over:C(0x133452),8);
                ui.Rect(u+8,y,col,2,accent);
                marks.Draw(pair?Mark.Crew:Mark.Race,u+36,y+32,31,accent);
                ui.Text(pair?T("双人合作","TEAM UP"):T("竞速对战","VERSUS"),u+65,y+32,En?30:24,Milk,En,0,1,col-88);
                ui.Text(pair?T("2 人   /   四秒内穿同一扇门","2 PILOTS   /   Link gates within 4 s"):T("2–6 人   /   两圈争先","2–6 PILOTS   /   Two laps"),
                    u+22,y+69,18,Ice,false,0,.2f,col-42);
                if(!pending && ui.Click(u,y,col,95)) Choose(pair?Op.HostRelay:Op.HostDuel);
            }
            Card(x,false);Card(x+col+19,true);
            float entry=w-169;
            ui.Rect(x,py+721,entry,60,C(0x142f4a));
            ui.Rect(x,py+779,entry,2,Sky);
            string hint=T("粘贴邀请网址","Paste invite URL")+(Application.platform==RuntimePlatform.OSXPlayer?"  /  Cmd + V":"  /  Ctrl + V");
            string cursor=Repeat(Time.unscaledTime,1)<.58f?"|":"";
            ui.Text(typed==""?hint:typed+cursor,x+18,py+751,21,typed==""?Soft:Milk,false,0,0,entry-36);
            if(!pending) Button(x+entry+13,py+721,145,60,T("加入","JOIN"),Mark.Next,Op.Join);
            string tip=privateRoom?T("仅邀请的房间不会出现在列表中。","Invite-only rooms stay off the list."):
                T("同一网络的玩家可以看到并加入你的房间。","Anyone on this network can see and join your room.");
            if(adapter=="127.0.0.1")
                tip=canCycle?T("仅本机测试。与朋友联机请切换网卡。","Local test only. Switch adapters to play with friends."):
                    T("未找到局域网网卡。联网后请点右上角刷新。","No LAN adapter found. Connect to a network and refresh.");
            ui.Text(string.IsNullOrEmpty(problem)?tip:Explain(problem),x,py+814,18,string.IsNullOrEmpty(problem)?Soft:Lime,false,0,.21f,w);
        }

        /// <summary>Animated sonar and a next step for each empty state, including a machine with no LAN interface.</summary>
        void EmptyRooms(float x,float y,float w,bool pending,bool failed,bool searching,bool local)
        {
            ui.Rect(x,y,w,241,C(0x0d2944));
            float cx=x+w/2,cy=y+77;
            var accent=failed?Ember:Sky;
            for(int i=1;i<=3;i++) ui.Arc(cx,cy,i*16,1.5f,0,360,A(accent,95),44);
            ui.Dot(cx,cy,4,Milk);
            if(!failed)
            {
                float angle=options.LessMotion?312:Repeat(Time.unscaledTime*133,360);
                for(int i=1;i<=12;i++) ui.Arc(cx,cy,48,46,angle-i*6,angle-i*6+6,A(accent,(byte)(87-i*7)),2);
                ui.Line(new Vector2(cx,cy),new Vector2(cx+Cos(angle*Deg2Rad)*48,cy+Sin(angle*Deg2Rad)*48),2,Sky);
            }
            string title=pending?T("正在加入房间","JOINING ROOM"):failed?T("无法搜索房间","SEARCH UNAVAILABLE"):
                searching?T("正在搜索附近房间","LOOKING FOR ROOMS"):T("暂时没有可加入的房间","NO OPEN ROOMS YET");
            string hint=pending?T("正在等待房主回应","Waiting for the host"):failed?T("请刷新或粘贴邀请网址。","Refresh or paste an invite URL."):
                local?T("当前仅限本机，联机请选择局域网地址。","Local only. Select a LAN address to play with friends."):
                T("请确认在同一网络，或创建房间等朋友加入。","Check your network or host a room for friends.");
            ui.Text(title,cx,y+161,En?31:26,Milk,En,.5f,.9f,w-40);
            ui.Text(hint,cx,y+205,20,Ice,false,.5f,.25f,w-40);
        }

        // Avoid accepting a click if the room at that position changed during this frame.
        readonly string[] lastShown=new string[3];
        internal int RoomPage;

        void RoomRow(Listing item,int index,float x,float y,float w)
        {
            bool hot=ui.Hot(x,y,w,75);
            bool narrow=w<706;
            var accent=item.Relay?Sky:Lime;
            float art=narrow?86:133,mode=x+w*(narrow?.51f:.49f),join=x+w-(narrow?89:126);
            ui.Rect(x,y,w,75,hot?Over:C(0x102f4b));
            ui.Postcard(item.Course,x,y,art,75);
            ui.Rect(x+art,y,3,75,accent);
            var spec=CourseSpec.List[item.Course];
            ui.Text(T(spec.Chinese,spec.English),x+art+19,y+24,23,Milk,false,0,.3f,mode-x-art-43);
            ui.Text("#"+item.Code,x+art+19,y+55,18,Ice,false,0,1.4f);
            if(!narrow) marks.Draw(item.Relay?Mark.Crew:Mark.Race,mode-10,y+38,29,accent);
            ui.Text(item.Relay?T("双人合作","TEAM UP"):T("竞速对战","VERSUS"),mode+(narrow?0:17),y+38,20,accent,false,0,.25f,narrow?81:117);
            ui.Text(item.Seats+" / "+item.Capacity,join-(narrow?48:77),y+38,22,Milk,false,.5f);
            ui.Rect(join,y+12,x+w-join-20,51,hot?Milk:accent,5);
            ui.Text(T("加入","JOIN"),join+(x+w-join-15)/2,y+38,En?24:20,Ink,En,.5f,1);
            if(ui.Click(x,y,w,75) && lastShown[index%3]==item.Url) Choose(Op.PickRoom,index);
            lastShown[index%3]=item.Url;
        }

        public void Lobby(Course track,bool host,bool pair,int seats,int seat,string url,string problem,bool hasWeb,int ping,
                          bool privateRoom=false,bool failed=false,bool challenges=false)
        {
            Modal("LAN    /    "+T(track.Spec.Chinese,track.Spec.English.ToUpperInvariant()),pair?T("双人合作","TEAM UP"):T("竞速对战","VERSUS"),924,721);
            float x=px+47,w=panelW-94;
            string text=pair?T("两艇在四秒内穿过同一扇门，累计同步 ","Cross each gate together within 4 s. Target  ")+(6+track.Id*2)+T(" 次。"," links."):
                T("和朋友赛两圈。最先过终点的艇获胜。","Two laps. First across the line wins.");
            ui.Text(text,x,py+195,23,Ice,false,0,.43f,w);
            if(track.Challenges.Length!=0)
            {
                string rule=challenges?VenueName(track.Id):T("关闭","OFF");
                if(challenges && options.ChallengesOff) rule+=T("  /  本机隐藏","  /  HIDDEN HERE");
                ui.Text(T("海域特色  /  ","COURSE EVENTS  /  ")+rule,x,py+225,18,
                    challenges?VenueInk(track.Id):Soft,false,0,.6f,w);
            }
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
                    x,py+412,20,Soft,false,0,.62f,w-192);
                string visibility=seats>=capacity?T("已满员","FULL"):failed?T("搜索不可用","UNLISTED"):
                    privateRoom?T("仅邀请","INVITE ONLY"):url.Contains("127.0.0.1")?T("仅本机","THIS DEVICE"):T("同网可见","VISIBLE ON LAN");
                ui.Text(visibility,x+w-5,py+412,19,Sky,false,1,.6f,180);
                ui.Text(url,x,py+468,24,Milk,false,0,.26f,w-194);
                Button(x+w-174,py+441,159,57,T("复制","COPY"),Mark.Next,Op.Copy);
            }
            else
            {
                ui.Text(T("等待房主开始","WAITING FOR THE HOST"),x,py+436,26,Lime);
                ui.Text("RTT   /   "+ping+" ms",x+w,py+436,21,Ice,false,1);
            }
            string note=host&&seats==1?T("还需要 1 位船员。","Waiting for one more pilot."):"";
            if(host && failed && seats<capacity) note=T("无法公布房间，请分享邀请网址。","Cannot list the room. Share the invite URL.");
            if(host && url.Contains("127.0.0.1")) note=T("仅限本机测试，其他设备请在上页选择局域网地址。","Local test only. Choose a LAN address for other devices.");
            ui.Text(string.IsNullOrEmpty(problem)?note:Explain(problem),x,py+548,20,Lime,false,0,.29f,w);
            float half=(w-44)*.54f;
            if(host && seats>=2) Button(x,py+609,half,67,T("出发","START"),Mark.Race,Op.BeginRoom,true);
            Button(x+half+25,py+609,w-half-38,67,T("离开房间","LEAVE"),Mark.Back,Op.Leave);
        }

        public void Reconnecting()=>Banner(T("正在恢复连接……","RECONNECTING..."),H*.39f,Lime);
    }
}
