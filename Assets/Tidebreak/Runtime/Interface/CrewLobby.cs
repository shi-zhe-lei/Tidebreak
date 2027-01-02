using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        SeatGrid lastGrid;
        int moving=-1;
        internal bool MovingSeat=>moving>0;
        internal bool ReadyToLaunch { get; private set; }
        internal void CancelMove()=>moving=-1;
        internal void ResetGrid() { lastGrid=default;ReadyToLaunch=false;CancelMove(); }
        internal bool CurrentGrid(SeatGrid grid)=>lastGrid.Filled==grid.Filled && lastGrid.Bots==grid.Bots;
        internal static string CrewLetter(int team)=>team switch {0=>"A",1=>"B",_=>"C"};
        internal static Color32 CrewInk(int team)=>team switch {0=>Sky,1=>C(0xffbd61),_=>C(0xe5a1ff)};

        // A click on a human never kicks anyone. Pick a destination or click the same seat to cancel.
        void SlotCard(SeatGrid grid,int slot,int local,bool host,bool interactive,float x,float y,float w,Color32 color,PilotNames roster)
        {
            bool mine=slot==local,bot=grid.Cpu(slot),occupied=grid.Occupied(slot);
            bool edit=host && slot!=0, active=moving==slot;
            bool swap=MovingSeat && edit;
            bool touch=ui.TouchUI;
            float h=touch?ui.TapSize:55,mid=y+h*.5f;
            bool hot=edit && ui.ExactHot(x,y,w,h);
            var ink=mine?Lime:active?color:Milk;
            if(mine || active || hot)
            {
                var accent=mine || hot?Lime:color;
                ui.Fade(x,y,w,h,A(accent,41),A(accent,0));
                ui.Rect(x,mid-h*.27f,4,h*.54f,accent,3);
            }
            if(slot%2==0) ui.Fade(x+9,y+h+4,w-18,2,A(color,68),A(color,8));
            if(!occupied && !swap)
            {
                if(host)
                {
                    ui.Rect(x+17,mid-(touch?2:1),touch?22:14,touch?4:2,hot?Lime:color);
                    ui.Rect(x+(touch?26:23),mid-(touch?11:7),touch?4:2,touch?22:14,hot?Lime:color);
                    ui.Text(T("添加电脑","ADD AI"),x+(touch?51:44),mid,touch?25:19,hot?Milk:Ice,touch && En,0,.6f,w-(touch?62:54));
                }
                else ui.Text(T("空位","OPEN"),x+w*.5f,mid,touch?24:18,A(Ice,touch?191:137),touch && En,.5f,1);
            }
            else
            {
                string id=(bot?"AI":occupied?"P":"#")+(slot+1);
                string role=active?T("取消","CANCEL"):swap?T("换到这里","SWAP HERE"):
                    mine?slot==0?T("房主 · 你","YOU · HOST"):T("你","YOU"):
                    slot==0?T("房主","HOST"):host?bot?T("移除","REMOVE"):T("换位","MOVE"):
                    bot?T("电脑","BOT"):T("玩家","PILOT");
                var shade=mine||active?ink:swap||hot?Lime:bot?color:Ice;
                string name=occupied && !bot?roster?.Label(slot):null;
                if(name!=null)
                {
                    if(ui.Measure(name,16)>w-25) name=roster.Label(slot,true);
                    ui.Text(name,x+14,y+h*.31f,touch?26:21,ink,false,0,.25f,w-25);
                    ui.Text(id,x+14,y+h*.73f,touch?20:17,shade,true,0,.8f);
                    ui.Text(role,x+w-12,y+h*.73f,touch?21:15,shade,touch && En,1,.47f,w-67);
                }
                else
                {
                    ui.Text(id,x+15,mid,touch?35:29,ink,true,0,.6f,w*.34f);
                    ui.Text(role,x+w-13,mid,touch?25:18,shade,touch && En,1,.45f,w*.54f);
                }
            }
            if(!edit || !interactive || !ui.ExactClick(x,y,w,h)) return;
            if(swap)
            {
                if(!active) Choose(Op.MoveSeat,moving*6+slot);
                CancelMove();
            }
            else if(occupied && !bot) moving=slot;
            else Choose(Op.ToggleBot,slot);
        }

        void CrewColumn(SeatGrid grid,int column,int local,bool pair,bool host,bool interactive,float x,float y,float w,PilotNames roster)
        {
            int first=column*2;
            int entries=(grid.Filled>>first)&3;
            var color=pair?CrewInk(column):Sky;
            if(pair)
            {
                bool pending=entries==1 || entries==2;
                string state=pending?T("缺 1 艘","NEEDS 1"):entries==0?T("未组队","OPEN"):
                    (grid.Bots>>first&3)==3?T("电脑队","AI PAIR"):T("已就绪","READY");
                ui.Fade(x+9,y+41,w-18,2,A(color,165),A(color,29));
                ui.Text(CrewLetter(column)+T(" 队"," TEAM"),x+14,y+20,ui.TouchUI?23:20,color,ui.TouchUI && En,0,.95f,w*.42f);
                ui.Text(state,x+w-11,y+20,ui.TouchUI?21:16,pending?C(0xffc179):entries==0?Soft:color,false,1,.65f,w*.47f);
            }
            else
            {
                ui.Text("0"+(first+1)+"    /    0"+(first+2),x+10,y+25,ui.TouchUI?19:14,Soft,true,0,1.8f);
                ui.Fade(x+113,y+24,w-124,2,A(Ice,77),A(Ice,0));
            }
            SlotCard(grid,first,local,host,interactive,x,y+47,w,color,roster);
            SlotCard(grid,first+1,local,host,interactive,x,y+(ui.TouchUI?57+ui.TapSize:110),w,color,roster);
        }

        void CrewAction(string label,float x,float y,float w,bool active,Op action)
        {
            float h=ui.TouchUI?ui.TapSize:50;
            bool hot=active && ui.ExactHot(x,y,w,h);
            if(hot) ui.Shade(x+w*.5f,y+h*.5f,w*.55f,h*.68f,A(Sky,56));
            if(action==Op.ClearBots) ui.Line(P(x-1,y+h*.26f),P(x-10,y+h*.74f),2,A(Ice,69));
            ui.Text(label,x+w*.5f,y+h*.5f,ui.TouchUI?25:20,active?hot?Lime:Sky:A(Ice,99),ui.TouchUI && En,.5f,.6f,w-19);
            if(active && ui.ExactClick(x,y,w,h)) Choose(action);
        }

        void BotControls(SeatGrid grid,bool host,bool pair,bool interactive,int skill,float x,float y,float w)
        {
            string name=skill switch {0=>T("新秀","ROOKIE"),2=>T("高手","EXPERT"),_=>T("标准","SPORT")};
            if(!host)
            {
                ui.Text(T("等待房主开始","WAITING FOR HOST"),x,y+(ui.TouchUI?ui.TapSize*.5f:25),ui.TouchUI?27:22,Lime,false,0,.6f,w*.48f);
                if(grid.Bots!=0) ui.Text(T("电脑难度   /   ","AI SKILL   /   ")+name,x+w,y+(ui.TouchUI?ui.TapSize*.5f:25),ui.TouchUI?24:20,Ice,false,1,.55f,w*.47f);
                return;
            }
            bool fill=pair && grid.Missing!=0;
            float u=ui.TouchUI?Min(w*.245f,(w-2*ui.TapSize-141)*.5f):w*.245f;
            bool allow=interactive && !MovingSeat;
            CrewAction(fill?T("补齐队友","PAIR UP"):T("电脑补满","FILL WITH AI"),x,y,u,allow && grid.Count<6,Op.FillBots);
            CrewAction(T("清空电脑","CLEAR AI"),x+u+11,y,u,allow && grid.BotCount>0,Op.ClearBots);
            float left=x+u*2+35, span=x+w-left;
            if(ui.TouchUI)
            {
                float b=ui.TapSize;
                LanArrow(left,y,b,-1,Op.BotSkill,-1,allow);
                LanArrow(x+w-b,y,b,1,Op.BotSkill,1,allow);
                ui.Text(T("电脑难度","AI SKILL"),left+span*.5f,y+b*.29f,20,Ice,En,.5f,.3f,span-2*b-10);
                ui.Text(name,left+span*.5f,y+b*.71f,26,allow?Lime:Soft,En,.5f,.4f,span-2*b-10);
                return;
            }
            ui.Text(T("电脑难度","AI SKILL"),left,y+25,19,Ice,false,0,.4f,span*.36f);
            float mid=left+span*.70f;
            ui.Text(name,mid,y+25,20,allow?Lime:Soft,false,.5f,.6f,span*.32f);
            for(int dir=-1;dir<=1;dir+=2)
            {
                float tx=mid+dir*(span*.30f-21);
                bool hot=ui.Hot(tx-21,y,42,50);
                ui.Chevron(tx,y+25,16,dir,allow && hot?Lime:Ice,3);
                if(allow && ui.Click(tx-21,y,42,50)) Choose(Op.BotSkill,dir);
            }
        }

        string Help(SeatGrid grid,bool host,bool pair)
        {
            if(MovingSeat)
                return T("选择目标位置，或再点 P","Pick a destination, or tap P")+(moving+1)+T(" 取消换位。"," again to cancel.");
            if(pair && grid.Missing!=0)
            {
                string list="";
                for(int i=0;i<3;i++) if((grid.Missing&(3<<(i*2)))!=0)
                    list+=(list==""?"":" / ")+CrewLetter(i);
                return list+T(" 队还缺队友。"," needs a partner.")+
                    (host?T("可以等朋友加入，或点「补齐队友」。"," Wait for a friend or use PAIR UP."):"");
            }
            if(grid.Count<2) return T("等朋友加入，或点空位添加电脑即可出发。","Invite a friend or add a bot to race.");
            if(!host) return pair?T("每列两艇同队。认准自己的队友。","The two boats in your column are teammates."):
                T("每艘艇独立排名。","Each boat races for its own position.");
            return T("点空位加电脑，点电脑移除。选中玩家后可换位。","Tap an open slot to add AI, a bot to remove it, or a pilot to move them.");
        }

        /// <summary>Keep the physical seat grid, its AI controls and the start action in separate touch rows.</summary>
        void TouchLobby(Course track,bool host,bool pair,SeatGrid grid,bool stable,int local,int skill,
            string url,string problem,bool hasWeb,int ping,bool privateRoom,bool failed,bool challenges,
            bool share,bool streaming,PilotNames roster)
        {
            float b=ui.TapSize,pad=W<840?26:42;
            Modal("LAN    /    "+T(track.Spec.Chinese,track.Spec.English.ToUpperInvariant()),
                pair?T("双艇组队","TEAM PAIRS"):T("竞速对战","VERSUS"),1_236,388+5*b);
            float x=px+pad,w=panelW-2*pad,right=x+w;
            bool ready=grid.Ready(pair);
            string pilots=(grid.Count-grid.BotCount)+T(" 真人   ·   "," PILOTS   ·   ")+grid.BotCount+T(" 电脑"," AI");
            string rule=pair?T("同队相隔 4 秒内过门，目标 ","Cross together within 4 s. Target  ")+(6+track.Id*2)+T(" 次"," links"):
                T("两圈竞速，最先冲线获胜","Two laps. First across the line wins.");
            float countWidth=Min(w*.30f,267);
            ui.Text(rule,x,py+178,ui.Tablet?23:26,Milk,false,0,.38f,w-countWidth-16);
            ui.Text(pilots,right,py+178,23,Sky,En,1,.48f,countWidth);
            string subtitle=pair?T("达标队按完赛时间排名，其余按同步数排名。","Qualified pairs rank by time, others by links."):
                T("最多六艘，开赛后锁定阵容。","Up to six boats. The grid locks at the start.");
            string venue=track.Challenges.Length==0?"":challenges?VenueName(track.Id):T("特色关闭","EVENTS OFF");
            if(challenges && options.ChallengesOff) venue+=T(" · 本机隐藏"," · HIDDEN HERE");
            float badge=venue==""?0:Min(w*.29f,250);
            ui.Text(subtitle,x,py+210,21,Ice,false,0,.27f,w-badge-11);
            if(badge>0) ui.Text(venue,right,py+210,20,challenges?VenueInk(track.Id):Soft,En,1,.42f,badge);

            float cell=(w-30)/3;
            for(int i=0;i<3;i++) CrewColumn(grid,i,local,pair,host,stable,x+i*(cell+15),py+230,cell,roster);
            float controls=py+300+2*b,invite=py+349+3*b,buttons=py+363+4*b;
            ui.Fade(x,controls-6,w,2,A(Ice,79),A(Ice,20));
            BotControls(grid,host,pair,stable,skill,x,controls,w);
            string note=Explain(problem);
            if(note=="" && host && failed && grid.Count<6) note=T("无法公布房间，请分享邀请地址。","Room unlisted. Share the invite.");
            if(note=="" && host && url.Contains("127.0.0.1")) note=NetworkHint(true);
            if(note=="" && host && grid.Count==6 && grid.BotCount>0) note=T("移除电脑可给朋友留位。","Remove an AI to make room for a friend.");
            if(MovingSeat || string.IsNullOrEmpty(note))
                note=host && ready && !MovingSeat?T("点空位加电脑，点电脑移除，点玩家换位。","Tap a slot to add AI, a bot to remove or a pilot to move."):Help(grid,host,pair);
            ui.Text(note,x,controls+b+25,ui.Tablet?21:24,MovingSeat || !ready || problem!=""?Lime:Ice,false,0,.26f,w);

            if(host)
            {
                bool hot=ui.ExactHot(x,invite,w,b);
                ui.Fade(x,invite-2,w,2,A(Ice,75),A(Ice,18));
                string label=grid.Count==6?T("已满员","FULL"):privateRoom?T("仅邀请","INVITE ONLY"):
                    failed?T("搜索不可用","UNLISTED"):url.Contains("127.0.0.1")?T("仅本机","THIS DEVICE"):T("同网可见","VISIBLE ON LAN");
                string format=hasWeb?T("浏览器可加入","BROWSER READY"):T("在游戏中加入","JOIN IN GAME");
                ui.Text(label+"   /   "+format,x+16,invite+b*.27f,21,Sky,En,0,.43f,w-204);
                ui.Text(url,x+16,invite+b*.70f,ui.Tablet?24:28,Milk,false,0,.18f,w-204);
                var tint=hot || problem=="copied"?Lime:Sky;
                marks.Draw(Mark.Pin,right-146,invite+b*.5f,31,tint);
                ui.Text(problem=="copied"?T("已复制","COPIED"):T("复制","COPY"),right-71,invite+b*.5f,26,tint,En,.5f,.5f,104);
                if(ui.ExactClick(x,invite,w,b)) Choose(Op.Copy);
            }
            else
            {
                string id="P"+(local+1);
                if(roster?.Label(local)!=null) id+="   /   "+roster.Label(local);
                ui.Fade(x,invite-2,w,2,A(Ice,75),A(Ice,18));
                string who=pair?T("你的队伍   /   ","YOUR CREW   /   ")+CrewLetter(local/2)+"     "+id:
                    T("你的席位   /   ","YOUR SLOT   /   ")+id;
                ui.Text(who,x+20,invite+b*.5f,28,Milk,false,0,.7f,w-220);
                ui.Text("RTT   /   "+ping+" ms",right-20,invite+b*.5f,23,Ice,false,1,.3f,158);
            }
            ReadyToLaunch=stable && host && ready && !MovingSeat;
            float first=share?w*.42f:(w-44)*.54f;
            if(ReadyToLaunch)
                Button(x,buttons,first,b,T("出发","START"),Mark.Race,Op.BeginRoom,true);
            else
            {
                string why=!host?T("等待房主","WAITING FOR HOST"):MovingSeat?T("请选择位置","CHOOSE SLOT"):
                    ready?T("正在更新","UPDATING"):pair?T("请补齐队伍","PAIR UP FIRST"):T("等待船员","NEED A PILOT");
                ui.Text(why,x+first*.5f,buttons+b*.5f,26,Soft,En,.5f,.65f,first-28);
            }
            if(share)
            {
                float mid=w*.30f;
                Button(x+first+23,buttons,mid,b,WatchLabel(streaming,true),Mark.Pin,Op.WatchOpen);
                Button(x+first+mid+46,buttons,w-first-mid-62,b,T("离开","LEAVE"),Mark.Back,Op.Leave);
            }
            else Button(x+first+27,buttons,w-first-44,b,T("离开房间","LEAVE"),Mark.Back,Op.Leave);
        }

        /// <summary>Stable three-column grid. Avoid a stale action if a guest joins or leaves under the cursor.</summary>
        public void Lobby(Course track,bool host,bool pair,SeatGrid grid,int seat,int skill,string url,string problem,
            bool hasWeb,int ping,bool privateRoom=false,bool failed=false,bool challenges=false,bool share=false,bool streaming=false,PilotNames roster=null)
        {
            bool stable=CurrentGrid(grid);
            if(!stable || !host) CancelMove();
            lastGrid=grid;
            int local=grid.Slot(seat);
            if(ui.TouchUI)
            {
                TouchLobby(track,host,pair,grid,stable,local,skill,url,problem,hasWeb,ping,privateRoom,failed,
                    challenges,share,streaming,roster);
                return;
            }
            bool ready=grid.Ready(pair);
            Modal("LAN    /    "+T(track.Spec.Chinese,track.Spec.English.ToUpperInvariant()),
                pair?T("双艇组队","TEAM PAIRS"):T("竞速对战","VERSUS"),1_030,852);
            float x=px+47,w=panelW-94;
            string crew=(grid.Count-grid.BotCount)+T(" 真人   /   "," HUMAN   /   ")+grid.BotCount+T(" 电脑"," AI");
            ui.Text(crew,x+w,py+105,21,Ice,false,1,.8f,w*.40f);
            string rule=pair?T("队友相隔不超过 4 秒穿过同一扇门，目标 ","Cross the same gate within 4 s of your partner. Target  ")+
                (6+track.Id*2)+T(" 次。"," links."):T("两圈竞速，最先冲线的艇获胜。","Two laps. First across the line wins.");
            ui.Text(rule,x,py+182,22,Milk,false,0,.37f,w);
            if(pair)
                ui.Text(T("达标队优先，按全队完赛时间排名。未达标先比同步数。",
                    "Qualified pairs race the clock. Other pairs rank by links, then time."),x,py+215,18,Ice,false,0,.38f,w);
            else
                ui.Text(T("真人与电脑同场，最多六艘。开赛后锁定阵容。",
                    "Up to six pilots and bots. The grid locks at the start."),x,py+215,18,Ice,false,0,.38f,w);
            float cell=(w-30)/3;
            for(int i=0;i<3;i++) CrewColumn(grid,i,local,pair,host,stable,x+i*(cell+15),py+242,cell,roster);
            BotControls(grid,host,pair,stable,skill,x,py+428,w);
            ui.Text(Help(grid,host,pair),x,py+510,19,MovingSeat||!ready?Lime:Ice,false,0,.27f,w);
            ui.Rect(x,py+538,w,1,A(Ice,73));
            if(host)
            {
                ui.Text(android?T("邀请地址  ·  在游戏中加入","INVITE   /   Join from the game"):
                    hasWeb?T("邀请网址  ·  浏览器可加入","INVITE URL   /   Browser ready"):T("邀请网址  ·  仅原生版","INVITE URL   /   Native only"),
                    x,py+570,19,Soft,false,0,.5f,w-182);
                string label=grid.Count==6?T("已满员","FULL"):privateRoom?T("仅邀请","INVITE ONLY"):
                    failed?T("搜索不可用","UNLISTED"):url.Contains("127.0.0.1")?T("仅本机","THIS DEVICE"):T("同网可见","VISIBLE ON LAN");
                ui.Text(label,x+w,py+570,18,Sky,false,1,.45f,173);
                ui.Text(url,x,py+625,23,Milk,false,0,.26f,w-184);
                Button(x+w-163,py+599,151,53,T("复制","COPY"),Mark.Next,Op.Copy);
            }
            else
            {
                string id="P"+(local+1);
                if(roster?.Label(local)!=null) id+="   /   "+roster.Label(local);
                string who=pair?T("你的队伍   /   ","YOUR CREW   /   ")+CrewLetter(local/2)+"     "+id:
                    T("你的席位   /   ","YOUR SLOT   /   ")+id;
                ui.Text(who,x,py+592,25,Milk,false,0,.7f,w-176);
                ui.Text("RTT   /   "+ping+" ms",x+w,py+592,20,Ice,false,1);
            }
            if(track.Challenges.Length!=0)
            {
                string value=challenges?VenueName(track.Id):T("关闭","OFF");
                if(challenges && options.ChallengesOff) value+=T("  /  本机隐藏","  /  HIDDEN HERE");
                ui.Text(T("海域特色   /   ","COURSE EVENTS   /   ")+value,x,py+679,18,
                    challenges?VenueInk(track.Id):Soft,false,0,.55f,w);
            }
            string note=Explain(problem);
            if(note=="" && host && failed && grid.Count<6) note=T("无法公布房间，请分享邀请地址。","Cannot list this room. Share the invitation.");
            if(note=="" && host && url.Contains("127.0.0.1")) note=T("仅本机可见，其他设备需要局域网地址。","Local only. Select a LAN adapter to invite another device.");
            if(note=="" && host && grid.Count==6 && grid.BotCount>0) note=T("移除电脑可给朋友留位。","Remove an AI to make room for a friend.");
            ui.Text(note,x,py+715,18,Lime,false,0,.31f,w);
            float half=share?w*.42f:(w-44)*.54f;
            ReadyToLaunch=stable && host && ready && !MovingSeat;
            if(host && ready && !MovingSeat)
            {
                bool previous=ui.Interacting;
                ui.Interacting=previous && stable;
                Button(x,py+748,half,64,T("出发","START"),Mark.Race,Op.BeginRoom,true);
                ui.Interacting=previous;
            }
            else
            {
                string why=!host?T("等待房主","WAITING FOR HOST"):MovingSeat?T("请选择位置","CHOOSE SLOT"):
                    pair?T("请补齐队伍","PAIR UP FIRST"):T("等待船员","NEED A PILOT");
                ui.Rect(x,py+748,half,64,C(0x10293f),8);
                ui.Text(why,x+half*.5f,py+780,21,Soft,false,.5f,.65f,half-28);
            }
            if(share)
            {
                float mid=w*.30f;
                Button(x+half+21,py+748,mid,64,WatchLabel(streaming,true),Mark.Pin,Op.WatchOpen);
                Button(x+half+mid+42,py+748,w-half-mid-54,64,T("离开","LEAVE"),Mark.Back,Op.Leave);
            }
            else Button(x+half+25,py+748,w-half-38,64,T("离开房间","LEAVE"),Mark.Back,Op.Leave);
        }
    }
}
