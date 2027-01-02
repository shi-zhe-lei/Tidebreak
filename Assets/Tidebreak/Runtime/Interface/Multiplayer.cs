using System.Collections.Generic;
using Tidebreak.Net;
using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        internal string RemoteRelease="";
        string VersionNotice()
        {
            string local="v"+Wire.Release;
            if(Application.platform==RuntimePlatform.WebGLPlayer)
                return T("本机 "+local+" 版本不匹配，请关闭旧页面并重新扫码。",
                    "Version mismatch ("+local+"). Close this tab and scan again.");
            string remote=string.IsNullOrEmpty(RemoteRelease)?T("未知版本","unknown version"):"v"+RemoteRelease;
            return T("版本不匹配   本机 "+local+"   /   对方 "+remote+"。请使用相同版本。",
                "Version mismatch   "+local+"   /   "+remote+". Install the same release.");
        }

        string Explain(string error)=>error switch
        {
            "code"=>T("房间码不对，请重新复制邀请地址。","Wrong room code. Copy the new invite."),
            "closed"=>T("房主已关闭房间。","The host closed the room."),
            "departed"=>T("有船员已离开房间。","A pilot left the room."),
            "expired" or "timeout"=>T("连接中断。请确认在同一局域网，房间仍然开放。","Connection lost. Check the LAN and that the room is open."),
            "full"=>T("这个房间已经满员。","That room is full."),
            "version"=>VersionNotice(),
            "malformed"=>T("房间数据异常，请重新加入。","Invalid room data. Try rejoining."),
            "started"=>T("比赛已经开始，请等房主重新开房。","Race in progress. Ask the host to open a new room."),
            "address"=>T("地址无效，粘贴房主发来的完整网址即可。","Invalid address. Paste the host's full invite URL."),
            "host"=>T("无法创建房间。请检查网卡或尝试另一个地址。","Could not host a room. Check the selected network."),
            "left"=>T("有船员离开，已返回准备区。","A pilot left. Back in the lobby."),
            "copied"=>T("邀请网址已复制。","Invite link copied."),
            "" or null=>"",
            _=>T("暂时无法加入，请重试。","Could not join. Try again.")
        };

        /// <summary>Choosing a role is local. Adapters, discovery and network input live in the selected branch.</summary>
        public void Local(Course track,string adapter,bool canCycle,string typed,string problem,bool pending,string invite,
                          IReadOnlyList<Listing> rooms,bool privateRoom,bool failed,bool searching,LanRole role)
        {
            bool browser=Application.platform==RuntimePlatform.WebGLPlayer;
            if(role==LanRole.Choose) { RoleMenu(browser);return; }
            if(role==LanRole.Watch) { WatchEntry(typed,problem,pending,browser);return; }
            if(browser)
            {
                Modal("LAN    /    WEB",T("加入房间","JOIN A ROOM"),904,537);
                float x=px+45,w=panelW-90;
                ui.Text(T("在同一网络下，打开房主发来的完整网址。","On the same LAN, open the host's invite URL."),x,py+213,25,Milk,false,0,.32f,w);
                ui.Text(T("桌面版可以创建房间，浏览器可以加入。","Host from the desktop edition. Join from a browser."),x,py+270,21,Ice,false,0,.32f,w);
                ui.Text(pending?T("正在连接……","CONNECTING..."):Explain(problem),x,py+359,21,Lime,false,0,.3f,w);
                if(!pending)
                    Button(x,py+430,w-11,64,invite==""?T("返回","BACK"):T("重新加入","REJOIN"),Mark.Next,invite==""?Op.Back:Op.Join,true);
                return;
            }
            if(role==LanRole.Host) HostMenu(track,adapter,canCycle,privateRoom,problem);
            else JoinMenu(adapter,canCycle,typed,problem,pending,rooms,failed,searching);
        }

        // A radio beacon and a receiver distinguish the two paths without using real room data.
        void RoleMark(float x,float y,bool host,Color32 ink)
        {
            ui.Shade(x,y,114,79,A(ink,41));
            if(host)
            {
                for(int i=0;i<3;i++)
                {
                    float radius=23+i*15;
                    ui.Arc(x,y-11,radius,4,-40,40,ink);
                    ui.Arc(x,y-11,radius,4,140,220,ink);
                }
                ui.Dot(x,y-11,9,ink);
                ui.Line(P(x,y),P(x-17,y+41),4,ink);
                ui.Line(P(x,y),P(x+17,y+41),4,ink);
                ui.Line(P(x-11,y+27),P(x+11,y+27),4,ink);
                ui.Line(P(x-32,y+42),P(x+32,y+42),3,ink);
            }
            else
            {
                for(int i=1;i<=3;i++) ui.Arc(x,y,i*17,2,0,360,A(ink,65+i*45),56);
                ui.Rect(x-61,y-1,122,2,A(ink,81));
                ui.Rect(x-1,y-61,2,122,A(ink,81));
                for(int i=0;i<18;i++) ui.Arc(x,y,49,48,-39-i*4,-35-i*4,A(ink,107-i*6),2);
                ui.Line(P(x,y),P(x+42,y-32),3,ink);
                ui.Dot(x,y,4,ink);ui.Dot(x+26,y-24,6,Milk);ui.Dot(x-23,y+12,5,ink);
            }
        }

        void RoleMenu(bool browser)
        {
            bool stack=W<840;
            Modal("TIDEBREAK   /   LAN",T("局域网","LAN PLAY"),1_020,(stack?684:592)+(browser?0:118));
            float x=px+45,w=panelW-90,cell=stack?w:(w-24)/2,h=stack?183:297;
            for(int i=0;i<2;i++)
            {
                bool host=i==0,enabled=!browser || !host;
                float u=x+(stack?0:(cell+24)*i),v=py+183+(stack?(h+18)*i:0);
                bool hot=enabled && ui.Hot(u,v,cell,h);
                bool focus=enabled && (hot || LanFocus==i);
                var ink=!enabled?Soft:host?Lime:Sky;
                ui.Rect(u,v,cell,h,hot?Over:focus?C(0x143651):C(0x0d2a45));
                ui.Fade(u,v,cell,h,A(ink,hot?34:15),A(ink,0),true);
                ui.Rect(u,v,cell,focus?4:2,focus?ink:A(ink,130));
                ui.Text(host?"01   /   HOST":"02   /   JOIN",u+23,v+30,16,ink,true,0,1.7f);
                RoleMark(u+(stack?86:cell*.5f),v+(stack?105:109),host,ink);
                float left=u+(stack?167:25),ty=v+(stack?82:208);
                ui.Text(host?T("我是房主","HOST A ROOM"):T("加入房间","JOIN A ROOM"),left,ty,
                    En?41:34,enabled?Milk:Soft,En,0,.85f,u+cell-left-80);
                string tip=host?browser?T("请使用桌面版创建房间","Hosting needs the desktop app"):
                    T("选择赛制，邀请朋友或添加电脑","Pick a mode, invite friends or add AI"):
                    browser?T("打开房主分享的邀请网址","Open your host's invite URL"):
                    T("搜索附近房间或粘贴邀请网址","Find nearby rooms or paste an invite URL");
                ui.Text(tip,left,ty+48,20,Ice,false,0,.4f,u+cell-left-18);
                if(!enabled) continue;
                marks.Draw(Mark.Arrows,u+cell-40,ty,33,ink);
                if(focus) ui.Rect(u,v+h-4,cell,4,ink);
                if(ui.Click(u,v,cell,h)) Choose(host?Op.LanHost:Op.LanJoin);
            }
            float footer=py+(stack?628:536);
            if(!browser)
            {
                int first=android?1:0;
                float v=footer-36,span=android?w:(w-20)*.5f;
                for(int i=first;i<2;i++)
                {
                    float left=x+(span+20)*(i-first);
                    bool hot=ui.Hot(left,v,span,96),focus=hot || LanFocus==2+i-first;
                    var accent=focus?Lime:Sky;
                    ui.Rect(left,v,span,96,hot?Over:focus?C(0x143651):C(0x0d2a45));
                    ui.Fade(left,v,span,96,A(accent,26),A(accent,0));
                    ui.Rect(left,v,4,96,accent);
                    float inset=stack?20:77;
                    if(!stack)
                    {
                        if(i==0)
                        {
                            ui.Rect(left+24,v+20,33,56,accent,5);
                            ui.Rect(left+27,v+24,27,45,Panel,4);
                            ui.Rect(left+37,v+71,8,2,Ink);
                            ui.Line(P(left+30,v+51),P(left+51,v+42),2.5f,accent);
                        }
                        else
                        {
                            ui.Arc(left+40,v+48,22,2,0,360,accent);
                            ui.Dot(left+40,v+48,7,accent);
                            ui.Line(P(left+40,v+20),P(left+40,v+33),3,accent);
                            ui.Line(P(left+40,v+63),P(left+40,v+76),3,accent);
                        }
                    }
                    ui.Text(i==0?T("手机单机","MOBILE SOLO"):T("观看比赛","SPECTATE"),
                        left+inset,v+31,En?31:27,Milk,En,0,.8f,span-inset-60);
                    ui.Text(i==0?T("扫码在手机上玩","Scan to play solo"):T("粘贴观战网址，自选机位","Paste a link and choose a view"),
                        left+inset,v+68,19,Ice,false,0,.27f,span-inset-18);
                    marks.Draw(Mark.Arrows,left+span-34,v+32,27,accent);
                    if(ui.Click(left,v,span,96)) Choose(i==0?Op.Mobile:Op.Spectate);
                }
                footer+=118;
            }
            LabelButton(x+8,footer,T("返回","BACK"),Mark.Back,Op.Back,118);
            if(!android) ui.Text(T("方向键选择   /   回车确认","ARROWS   /   ENTER TO SELECT"),x+w,footer,17,Soft,false,1,.65f,w-138);
        }

        void AdapterPicker(string adapter,bool canCycle,float right,float y)
        {
            string ip=adapter=="127.0.0.1"?T("仅本机","THIS DEVICE"):adapter;
            float mid=right-173;
            ui.Text(ip,mid,y,20,Milk,false,.5f,.4f,153);
            if(canCycle)
                for(int d=-1;d<=1;d+=2)
                {
                    float at=mid+d*98;
                    ui.Chevron(at,y,15,d,Milk,3);
                    if(ui.Click(at-21,y-22,42,44)) Choose(d==1?Op.LanNext:Op.LanPrev);
                }
            IconButton(right-22,y,Mark.Replay,Op.RefreshRooms,44);
        }

        string NetworkHint(bool canCycle)=>canCycle?
            T("仅本机测试。与朋友联机请切换网卡。","Local test only. Switch adapters to play with friends."):
            T("未找到局域网网卡。联网后请点刷新。","No LAN adapter. Connect to a network and refresh.");

        void HostMenu(Course track,string adapter,bool canCycle,bool privateRoom,string problem)
        {
            Modal("LAN    /    HOST",T("创建房间","HOST A ROOM"),1_020,759);
            float x=px+45,w=panelW-90;
            float art=Min(w*.39f,232);
            ui.Postcard(track.Id,x,py+176,art,116);
            ui.Rect(x+art,py+176,4,116,Lime);
            ui.Text(T("当前海域","COURSE"),x+art+26,py+203,18,Soft,false,0,.86f);
            ui.Text(T(track.Spec.Chinese,track.Spec.English.ToUpperInvariant()),x+art+25,py+255,En?40:33,Milk,En,0,1,w-art-30);
            ui.Text(T("联机地址","NETWORK"),x,py+339,22,Milk,false,0,.5f,w-326);
            AdapterPicker(adapter,canCycle,x+w,py+339);
            ui.Rect(x,py+376,w,1,A(Ice,75));
            ui.Text(T("房间可见性","VISIBILITY"),x,py+412,22,Milk,false,0,.5f,w-263);
            float tx=x+w-53;
            ui.Text(privateRoom?T("仅邀请","INVITE ONLY"):T("同网可见","VISIBLE ON LAN"),tx-15,py+412,19,
                privateRoom?Ice:Sky,false,1,.6f,169);
            ui.Rect(tx,py+401,49,22,privateRoom?Over:Sky,3);
            ui.Rect(tx+(privateRoom?5:30),py+405,16,14,privateRoom?Milk:Ink,2);
            if(ui.Click(x,py+387,w,50)) Choose(Op.Visibility);
            string tip=privateRoom?T("仅邀请的房间不会出现在列表中。","Invite-only rooms stay off the list."):
                T("同一网络的玩家可以看到并加入你的房间。","Anyone on this network can see and join your room.");
            ui.Text(tip,x,py+459,19,Ice,false,0,.25f,w);
            ui.Text(T("选择赛制创建房间","CHOOSE A MODE TO HOST"),x,py+508,19,Lime,false,0,.7f,w);
            float col=(w-27)*.5f;
            for(int i=0;i<2;i++)
            {
                bool pair=i==1;
                float u=x+i*(col+19),y=py+537;
                bool hot=ui.Hot(u,y,col,99);
                var accent=pair?Sky:Lime;
                ui.Rect(u,y,col,99,hot?Over:C(0x133452),8);
                ui.Rect(u+8,y,col,LanFocus==i?4:1,accent);
                marks.Draw(pair?Mark.Crew:Mark.Race,u+36,y+35,31,accent);
                ui.Text(pair?T("双艇组队","TEAM PAIRS"):T("竞速对战","VERSUS"),u+65,y+35,En?30:24,Milk,En,0,1,col-88);
                ui.Text(pair?T("1–3 队   /   可加电脑","1–3 PAIRS   /   AI optional"):T("2–6 艘   /   可加电脑","2–6 BOATS   /   AI optional"),
                    u+22,y+72,18,Ice,false,0,.2f,col-42);
                if(ui.Click(u,y,col,99)) Choose(pair?Op.HostRelay:Op.HostDuel);
            }
            LabelButton(x+8,py+697,T("返回","BACK"),Mark.Back,Op.Back,118);
            string note=Explain(problem);
            if(note=="" && adapter=="127.0.0.1") note=NetworkHint(canCycle);
            ui.Text(note,x+w,py+697,18,Lime,false,1,.21f,w-147);
        }

        void JoinMenu(string adapter,bool canCycle,string typed,string problem,bool pending,
            IReadOnlyList<Listing> rooms,bool failed,bool searching)
        {
            Modal("LAN    /    JOIN",T("加入房间","JOIN A ROOM"),1_020,849);
            float x=px+45,w=panelW-90;
            float header=py+189;
            ui.Text(T("附近房间","NEARBY ROOMS"),x,header,23,Lime,false,0,.75f,w-326);
            int pages=Max(1,(rooms.Count+2)/3);
            RoomPage=Clamp(RoomPage,0,pages-1);
            if(!pending) AdapterPicker(adapter,canCycle,x+w,header);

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
                rooms.Count==0?T("自动搜索中","SCANNING"):rooms.Count+T(" 个附近房间"," NEARBY");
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
            ui.Text(android?T("邀请地址","INVITE"):T("邀请网址","INVITE URL"),x,py+566,22,Milk,false,0,.7f,w);
            if(!pending)
            {
                float entry=w-169;
                ui.Rect(x,py+597,entry,60,C(0x142f4a));
                ui.Rect(x,py+655,entry,2,Sky);
                if(android && ui.Click(x,py+597,entry,60)) Choose(Op.EditInvite);
                string hint=android?T("点击输入或粘贴邀请地址","Tap to enter or paste an invite"):T("粘贴邀请网址","Paste invite URL")+(Application.platform==RuntimePlatform.OSXPlayer?"  /  Cmd + V":"  /  Ctrl + V");
                string cursor=Repeat(Time.unscaledTime,1)<.58f?"|":"";
                ui.Text(typed==""?hint:typed+cursor,x+18,py+627,21,typed==""?Soft:Milk,false,0,0,entry-36);
                Button(x+entry+13,py+597,145,60,T("加入","JOIN"),Mark.Next,Op.Join);
            }
            string tip=adapter=="127.0.0.1"?NetworkHint(canCycle):
                T("仅邀请的房间不会出现在列表中。","Invite-only rooms stay off the list.");
            ui.Text(pending?typed:string.IsNullOrEmpty(problem)?tip:Explain(problem),x,py+(pending?624:699),19,
                string.IsNullOrEmpty(problem)?Soft:Lime,false,0,.21f,w);
            LabelButton(x+8,py+782,pending?T("取消","CANCEL"):T("返回","BACK"),Mark.Back,Op.Back,160);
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
                T("请确认与房主在同一网络，或粘贴邀请网址。","Check your network or paste an invite URL.");
            ui.Text(title,cx,y+161,En?31:26,Milk,En,.5f,.9f,w-40);
            ui.Text(hint,cx,y+205,20,Ice,false,.5f,.25f,w-40);
        }

        // Avoid accepting a click if the room at that position changed during this frame.
        readonly (string url,string release)[] lastShown=new (string,string)[3];
        internal int RoomPage;

        void RoomRow(Listing item,int index,float x,float y,float w)
        {
            bool hot=ui.Hot(x,y,w,75);
            bool narrow=w<706;
            var accent=!item.Compatible?Soft:item.Relay?Sky:Lime;
            float art=narrow?86:133,mode=x+w*(narrow?.51f:.49f),join=x+w-(narrow?89:126);
            ui.Rect(x,y,w,75,hot?Over:C(0x102f4b));
            ui.Postcard(item.Course,x,y,art,75);
            ui.Rect(x+art,y,3,75,accent);
            var spec=CourseSpec.List[item.Course];
            ui.Text(T(spec.Chinese,spec.English),x+art+19,y+24,23,Milk,false,0,.3f,mode-x-art-43);
            string release=item.Release==""?T("旧版","OLDER"):"v"+item.Release;
            ui.Text("#"+item.Code+"   /   "+release,x+art+19,y+55,18,item.Compatible?Ice:Lime,false,0,.5f,mode-x-art-32);
            if(!narrow) marks.Draw(item.Relay?Mark.Crew:Mark.Race,mode-10,y+38,29,accent);
            ui.Text(item.Relay?T("双艇组队","TEAM PAIRS"):T("竞速对战","VERSUS"),mode+(narrow?0:17),y+38,20,accent,false,0,.25f,narrow?75:117);
            float countX=join-(narrow?44:70);
            ui.Text(item.Seats+" / "+item.Capacity,countX,y+(item.Bots>0?25:38),22,Milk,false,.5f);
            if(item.Bots>0) ui.Text("AI × "+item.Bots,countX,y+53,16,Sky,false,.5f);
            ui.Rect(join,y+12,x+w-join-20,51,hot?Milk:accent,5);
            ui.Text(item.Compatible?T("加入","JOIN"):T("版本不同","MISMATCH"),join+(x+w-join-15)/2,y+38,
                En?24:20,Ink,En,.5f,.65f,x+w-join-28);
            var identity=(item.Url,item.Release);
            if(ui.Click(x,y,w,75) && lastShown[index%3]==identity) Choose(Op.PickRoom,index);
            lastShown[index%3]=identity;
        }

        public void Reconnecting()=>Banner(T("正在恢复连接……","RECONNECTING..."),H*.39f,Lime);
    }
}
