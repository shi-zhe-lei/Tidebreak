using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        // The feed can come from another device. Seat 0 is never labelled "you" on a broadcast.
        static string WatchName(Race race,Pilot boat)=>
            race.Network?SeatLabel(race,boat.Id):boat.Id==0?"P1":Race.Names[boat.Id];

        string WatchLens(int view)=>view switch
        {
            0=>T("追尾","CHASE"),1=>T("座舱","COCKPIT"),2=>T("贴水侧拍","WATERLINE"),
            3=>T("高空俯瞰","AERIAL"),4=>T("前方回望","LOOK BACK"),_=>T("自动导播","DIRECTOR")
        };

        /// <summary>Only the two arrows have actions. Neither the live picture nor the label steers a boat.</summary>
        void WatchPicker(float x,float y,float width,string label,string value,Color32 color,Op op,bool enabled)
        {
            bool touch=ui.TouchUI;
            float h=touch?ui.TapSize+12:88,top=y-h*.5f;
            ui.Shade(x+width*.5f,y,width*.62f,h*.81f,C(0x02142a,158));
            ui.Fade(x,top,width*.5f,2,A(color,0),A(color,153));
            ui.Fade(x+width*.5f,top,width*.5f,2,A(color,153),A(color,0));
            float middle=x+width*.5f,button=touch?ui.TapSize:Min(84,width*.23f);
            float fit=width-(enabled?2*button:0)-12;
            ui.Text(label,middle,y-h*.19f,touch?22:18,Ice,En,.5f,.75f,fit);
            ui.Text(value,middle,y+h*.19f,touch?En?36:30:En?32:26,Milk,En,.5f,.75f,fit);
            if(!enabled) return;
            for(int d=-1;d<=1;d+=2)
            {
                float left=d<0?x:x+width-button;
                bool hot=ui.ExactHot(left,top,button,h);
                if(hot) ui.Shade(left+button*.5f,y,button*.58f,h*.52f,A(color,55));
                ui.Chevron(left+button*.5f,y+1,touch?29:24,d,hot?Lime:color,4);
                if(ui.ExactClick(left,top,button,h)) Choose(op,d);
            }
        }

        /// <summary>Render a read-only broadcast from the selected boat, independent of the local pilot.</summary>
        internal void WatchHud(Race race,int pilot,int view,float countdown,bool paused,bool stalled,int ping,bool autoLead)
        {
            var boat=race.Pilots[Clamp(pilot,0,race.Pilots.Length-1)];
            var livery=Livery.All[boat.Skin];
            bool pair=race.Mode==Mode.Relay,finished=race.Finished,stack=W<1_160;
            bool touch=ui.TouchUI;
            int total=race.Pilots.Length;
            float edge=Min(Pad,72),right=W-edge,span=right-edge;
            ui.ScreenFade(0,0,W,225,C(0x011127,251),A(Ink,0),true);
            ui.ScreenFade(0,0,W,173,C(0x03122c,160),A(Ink,0),true);
            float shade=touch && stack?460:323;
            ui.ScreenFade(0,H-shade,W,shade,A(Ink,0),C(0x02142a,245),true);
            ui.ScreenFade(0,H-233,W,233,A(Ink,0),C(0x02142a,181),true);

            string state=stalled?T("重连中","RETRY"):finished?T("已结束","FINAL"):
                paused?T("已暂停","PAUSE"):T("观战","LIVE");
            var tint=stalled?Ember:finished?Lime:paused?Sky:C(0xff5331);
            ui.Rect(edge,36,108,40,tint,6);
            ui.Dot(edge+19,56,5,Ink);
            ui.Text(state,edge+66,56,En?25:21,Ink,En,.5f,1,70);
            ui.Text(T(race.Track.Spec.Chinese,race.Track.Spec.English),edge+137,56,En?34:30,Milk,En,
                0,.7f,span-(touch?459:436));
            float close=touch?ui.TapSize:64;
            ui.Text(Timecode(boat.Finish>0?boat.Finish:race.Time),right-close-(touch?16:24),56,
                touch && stack?36:42,Milk,true,1,.45f,touch?192:204);
            IconButton(right-close*.5f,56,Mark.Close,Op.Back,close);

            ui.Text(T("名次","POS")+"   "+boat.Place+" / "+total,edge,117,26,Lime,En,0,.48f,134);
            ui.Text(T("圈数","LAP")+"   "+boat.Lap+" / "+race.LapCount,edge+165,117,24,Milk,En,0,.55f,123);
            string net=ping<0?"":ping+" ms";
            ui.Text(net,right,touch?127:117,touch?23:21,stalled?Ember:Ice,false,1,.35f,97);
            float start=edge+316,length=span-440;
            ui.Rect(start,114,length,6,A(Ice,72));
            ui.Rect(start,114,length*Clamp01(boat.S/race.Total),6,Lime);
            if(race.LapCount>1) ui.Rect(start+length*.5f-1,109,2,16,Milk);

            if(finished) WatchStandings(race,boat,edge);
            if(stalled) Banner(T("画面已停留，正在重新连接","FEED INTERRUPTED    /    RECONNECTING"),H*(finished?.64f:.29f),Ember);
            else if(!finished)
            {
                if(paused) Banner(T("比赛已暂停","RACE PAUSED"),H*.28f,Sky);
                else if(countdown>0)
                {
                    string count=CeilToInt(countdown).ToString();
                    ui.Text(count,M,H*.39f+5,147,A(Ink,191),true,.5f);
                    ui.Text(count,M,H*.39f,147,Milk,true,.5f);
                }
                else if(boat.Finish>0) Banner(T("已冲线，等待其他赛艇","FINISHED    /    WAITING FOR OTHER BOATS"),H*.27f,Lime);
            }

            // In portrait each selector gets its own row. Keep the arrows outside the live image.
            float bar=touch?ui.TapSize+12:88,w=Min(span,touch?1_424:1_116),x=M-w*.5f;
            float y=touch?H-25-bar*.5f:H-87;
            float cell=touch && stack?w:(w-(stack?14:touch?268:240))*.5f;
            float pilotY=touch && stack?y-bar-13:y;
            float speedY=touch?pilotY-(stack?bar+13:bar*.5f+53):y-99;
            float digits=ui.Text(RoundToInt(boat.V*3.6f).ToString("000"),x,speedY,57,Milk,true,0,.5f,112,.065f);
            ui.Text("KM/H",x+digits+9,speedY+6,22,Sky,true,0,.55f,61);
            string detail=pair?PairLabel(race,boat.Id)+T("   同步门 ","   LINKS ")+
                race.TeamLinks[race.TeamOf(boat.Id)]+" / "+race.LinkTarget:
                boat.Finish>0?T("已冲线","FINISHED"):T("剩余 ","TO GO  ")+CeilToInt(Max(0,race.Total-boat.S))+" M";
            ui.Text(detail,stack?x+191:x+w,speedY,25,pair?CrewInk(race.Grid.Team(boat.Id)):Milk,
                En,stack?0:1,.6f,stack?w-411:340);
            string paint=T(livery.Chinese,livery.English);
            WatchPicker(x,pilotY,cell,paint+"    #"+Index(livery.Number),WatchName(race,boat),
                Color32.Lerp(C(livery.Body),Milk,.36f),Op.WatchPilot,total>1);
            WatchPicker(x+w-cell,y,cell,T("机位  ","CAM  ")+Index(view+1)+" / 06",WatchLens(view),Sky,Op.WatchView,true);
            if(total>1)
            {
                float bw=touch?stack?202:226:stack?190:202,bh=touch?bar:stack?65:88;
                float left=stack?x+w-bw:M-bw*.5f;
                float top=touch?(stack?speedY:y)-bh*.5f:stack?y-131:y-44;
                bool hot=ui.ExactHot(left,top,bw,bh);
                var ink=autoLead?Lime:hot?Sky:Milk;
                ui.Shade(left+bw*.5f,top+bh*.5f,bw*.75f,bh*.76f,autoLead?A(Lime,37):A(Ink,206));
                marks.Draw(Mark.Cup,left+30,top+bh*.5f,27,ink);
                ui.Text(autoLead?T("跟随中","FOLLOWING"):T("跟随头名","FOLLOW FIRST"),
                    left+55,top+bh*.5f,touch?26:22,ink,En,0,.53f,bw-68);
                if(ui.ExactClick(left,top,bw,bh)) Choose(Op.WatchLead);
                if(!touch && !stack && Application.platform!=RuntimePlatform.WebGLPlayer)
                    ui.Text(T("← →  换艇     /     ↑ ↓  机位     /     TAB  跟随头名","← →  BOAT     /     ↑ ↓  CAMERA     /     TAB  FOLLOW FIRST"),
                        M,H-21,17,Ice,En,.5f,.93f,span);
            }
        }

        // The finish overlay leaves the centre open for the selected camera. A dash means no finish time.
        void WatchStandings(Race race,Pilot target,float x)
        {
            bool teams=race.Mode==Mode.Relay;
            int rows=teams?race.TeamCount:race.Order.Length;
            float width=Min(362,W*.46f),y=193;
            ui.Fade(x,y-25,width,59+rows*43,C(0x041831,223),C(0x041831,139));
            ui.Rect(x,y-25,5,46,Lime);
            ui.Text(teams?T("队伍排名","TEAM RESULTS"):T("冲线顺序","FINISH ORDER"),x+17,y,20,Lime,En,0,.8f,width-32);
            for(int i=0;i<rows;i++)
            {
                var pilot=teams?race.Pilots[2*i]:race.Order[i];
                int place=teams?race.TeamPlace(i):i+1;
                float finish=teams?race.TeamTime(i):pilot.Finish;
                string name=teams?PairLabel(race,pilot.Id)+"   "+race.TeamLinks[i]+"/"+race.LinkTarget:
                    race.Network?SeatLabel(race,pilot.Id,true):WatchName(race,pilot)+"   #"+Index(Livery.All[pilot.Skin].Number);
                float ry=y+place*43;
                bool selected=teams?i==race.TeamOf(target.Id):target.Id==pilot.Id;
                if(selected) ui.Fade(x,ry-20,width,40,A(Lime,62),A(Lime,0));
                ui.Text(Index(place),x+14,ry,22,selected?Lime:Ice,true);
                ui.Text(name,x+53,ry,20,teams?CrewInk(race.Grid.Team(pilot.Id)):Milk,En,0,.4f,width-193);
                ui.Text(finish>0?Timecode(finish):"—",x+width-14,ry,22,selected?Lime:Milk,true,1,.4f,117);
            }
        }

        /// <summary>Show the next venue without offering a seat, readiness button or driving controls.</summary>
        internal void WatchWaiting(Course course,bool stalled,int ping)
        {
            MobileBackdrop();
            float width=Min(W-2*Pad,841),x=M-width*.5f,y=(H-661)*.5f;
            Emblem(x,y);
            ui.Text(T("观战席","SPECTATOR"),x+width,y,24,Sky,En,1,1,width-377);
            ui.Postcard(course?.Id??0,x,y+63,width,322);
            ui.Fade(x,y+167,width,218,A(Ink,0),C(0x021428,236),true);
            if(course!=null) ui.Text(T(course.Spec.Chinese,course.Spec.English),x+37,y+334,En?54:42,Milk,En,
                0,1,width-74,.05f);
            ui.Rect(x,y+385,width,4,Lime);
            ui.Text(stalled?T("正在重新连接","RECONNECTING"):T("等待比赛开始","WAITING FOR THE START"),
                x,y+459,En?46:37,stalled?Ember:Lime,En,0,.85f,width-126);
            if(ping>=0) ui.Text(ping+" ms",x+width,y+459,22,Ice,false,1,.6f,109);
            ui.Text(T("观战不占参赛席位，比赛开始后将自动切入。","The feed opens at the start. Watching takes no race seat."),
                x,y+520,23,Milk,false,0,.4f,width);
            Button(x,y+594,width-(ui.TouchUI?19:12),ui.TouchUI?ui.TapSize:64,T("退出观战","LEAVE SPECTATOR MODE"),Mark.Back,Op.Back);
        }

        /// <summary>Closing this sheet leaves the feed running. Only the explicit stop action ends it.</summary>
        internal void WatchShare(string adapter,bool cycle,string url,bool[,] qr,string problem,bool copied,bool webReady,int viewers=0)
        {
            bool live=!string.IsNullOrEmpty(url),local=adapter=="127.0.0.1",stack=W<1_160;
            float h=live?(stack?865:661):568;
            Modal("LAN   /   SPECTATOR",live?T("观战已开启","SPECTATORS ON"):T("分享观战","SHARE THE RACE"),1_026,h);
            float x=px+45,w=panelW-90,right=x+w;
            float foot=py+h-65;
            ui.Rect(x,foot-62,w,1,A(Ice,68));
            LabelButton(x+10,foot,T("返回","BACK"),Mark.Back,Op.Back,133);
            if(!live)
            {
                ui.Text(T("选择分享网络","NETWORK"),x,py+212,24,Milk,En,0,.6f,w-318);
                AdapterPicker(adapter,cycle,right,py+212);
                ui.Rect(x,py+257,w,1,A(Ice,58));
                ui.Text(T("观众可以切换赛艇和机位，不占参赛席位。","Spectators can switch boats and cameras without taking a seat."),
                    x,py+304,23,Milk,false,0,.3f,w);
                ui.Text(T("同网设备可通过链接观看，请仅在可信局域网使用。","Anyone on the LAN with the link can watch. Use a trusted network."),
                    x,py+349,21,Ice,false,0,.3f,w);
                string hint=problem=="host"?T("开启失败，请切换网卡或刷新重试。","Cannot start. Switch adapters or refresh."):
                    local?NetworkHint(cycle):!webReady?T("网页文件不完整，仅支持桌面版观战。","Web files unavailable. Desktop spectators only."):"";
                ui.Text(hint,x,py+396,21,Lime,false,0,.3f,w);
                float start=Min(w-177,405);
                Button(right-start-12,foot-34,start,68,T("开启观战","START SHARING"),Mark.Resume,Op.WatchStart,true);
                return;
            }

            float art=stack?278:335,box=py+180;
            float center=stack?M:x+art*.5f;
            ui.Rect(center-art*.5f,box,art,art,C(0x123957));
            if(webReady && qr!=null) ScanSquare(center,box+art*.5f,art-4,qr);
            else
            {
                marks.Draw(Mark.Expand,center,box+art*.42f,82,Sky);
                ui.Text(T("桌面版","DESKTOP"),center,box+art*.72f,25,Milk,En,.5f,.75f,art-27);
            }
            float u=stack?x:x+art+37,v=stack?box+art+31:box+21,span=right-u;
            ui.Text(T("观战地址","SPECTATOR URL"),u,v,19,Sky,En,0,.95f,span*.56f);
            ui.Text(T("正在观看  ","VIEWERS  ")+viewers,right,v,19,Lime,En,1,.75f,span*.42f);
            ui.Text(url,u,v+48,28,Milk,false,0,.2f,span);
            string tip=local?T("地址仅本机可用。请先停止观战，再切换网卡。","Local test only. Stop sharing before switching networks."):
                webReady?T("手机扫码，或在桌面版中输入完整地址。","Scan on a phone or use the full URL in the desktop app."):
                    T("仅支持桌面版。请在观战入口粘贴完整地址。","Desktop only. Paste this link into the spectator menu.");
            ui.Text(tip,u,v+99,20,local?Lime:Ice,false,0,.23f,span);
            ui.Text(T("请仅在可信局域网分享。观战不占参赛席位。","Use a trusted LAN. Spectators take no race seats."),
                u,v+138,20,Ice,false,0,.23f,span);
            Button(u,v+(stack?170:207),span-13,63,copied?T("已复制","COPIED"):T("复制地址","COPY URL"),Mark.Pin,Op.Copy,true);
            Button(right-244,foot-29,231,58,T("停止分享","STOP SHARING"),Mark.Stop,Op.WatchStop);
        }
    }
}
