using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        public void Briefing(int chapter,RegattaRun completed=null)
        {
            bool arrival=completed!=null;
            bool en=En;
            string title=arrival?Story.Title(chapter,en):T("空白六秒","SIX SECONDS");
            bool restart=!arrival && (options.Chapter>0 || options.StoryDone);
            Modal(T("故事航线","STORY")+"    /    "+Index(chapter+1)+"   —   03",title,ui.TouchUI?979:836,ui.TouchUI?681:655,restart?183:0);
            var place=CourseSpec.List[chapter];
            string label=T(place.Chinese,place.English.ToUpperInvariant());
            marks.Draw(arrival?Mark.Sound:Mark.Pin,px+61,py+202,33,Lime);
            ui.Text(label+"    /    "+(arrival?Timecode(completed.Race.Me.Finish):Story.Title(chapter,en)),
                px+94,py+201,23,Lime,false,0,.83f,panelW-148);
            var copy=arrival?Story.Clue(chapter,completed.Story.Heard,en):Story.Intro(chapter,en);
            for(int i=0;i<copy.Length;i++)
                ui.Text(copy[i],px+48,py+278+i*54,En?28:26,Milk,false,0,.94f,panelW-96);
            if(arrival)
            {
                TapeLine(px+55,py+455,panelW-117,Repeat(Time.unscaledTime,6f)/6,chapter+2);
                if(chapter==2)
                {
                    float w=(panelW-124)*.5f;
                    Button(px+46,py+544,w,ui.TouchUI?TouchRow:65,T("留下节奏","TAP BACK"),Mark.Sound,Op.Reply,true);
                    Button(px+71+w,py+544,w,ui.TouchUI?TouchRow:65,T("保留空白","SILENCE"),Mark.Next,Op.LeaveBlank);
                }
                else Button(px+43,py+544,panelW-101,ui.TouchUI?TouchRow:65,T("下一站","NEXT STOP"),Mark.Next,Op.Next,true);
            }
            else
            {
                if(ui.TouchUI) ui.Fade(px+46,py+442,panelW-92,60,C(0x157591,92),C(0x157591,0));
                else ui.Rect(px+46,py+442,panelW-92,60,C(0x15344b));
                ui.Text(ui.TouchUI && options.AutoGas?T("见到黄帆，按住刹车听一听。","Hold the brake at the yellow sails to listen."):
                    T("见到黄帆，松开油门听一听。","When you see yellow sails, release the throttle."),
                    px+67,py+472,22,Ice,false,0,.37f,panelW-140);
                Button(px+43,py+544,panelW-101,ui.TouchUI?TouchRow:65,T("出发","SET OUT"),Mark.Wing,Op.PlayStory,true);
                if(restart && ui.TouchUI) StoryRestart();
                else if(restart)
                {
                    float x=px+panelW-176;
                    ui.Text(T("回到首章","RESTART"),x,py+97,17,Ice,false,.5f);
                    if(ui.Click(x-64,py+72,128,50)) Choose(Op.ReplayStory);
                }
            }
        }

        void StoryRestart()
        {
            float x=px+panelW-311;
            ui.Fade(x,py+30+TouchRow,181,2,A(Sky,164),A(Sky,0));
            marks.Draw(Mark.Replay,x+28,py+30+TouchRow*.5f,29,Milk);
            ui.Text(T("回到首章","RESTART"),x+56,py+30+TouchRow*.5f,25,Milk,false,0,.4f,116);
            if(ui.Click(x,py+30,181,TouchRow)) Choose(Op.ReplayStory);
        }

        void TapeLine(float x,float y,float width,float progress,int count)
        {
            for(int i=0;i<88;i++)
            {
                float t=i/87f;
                float wave=Sin(i*.32f)*.5f+Sin(i*1.4f)*.24f+.61f;
                float h=3+wave*38*Exp(-Pow(Sin(t*PI*count+.66f)*4,2));
                ui.Rect(x+width*t,y-h*.5f,3.74f,h,t<progress?Lime:Ice);
            }
        }

        public void Epilogue(Reply reply,string saved,bool playback,float clock)
        {
            bool live=reply!=null&&!reply.Complete;
            Modal("06.000 S    /    "+T("岛上电台","ISLAND RADIO"),live?T("轮到你了","YOUR TURN"):T("空白六秒","SIX SECONDS"),ui.TouchUI?947:836,ui.TouchUI?620:599,live?0:183);
            float elapsed=live?reply.Clock:playback?clock:6;
            float x=px+58,w=panelW-116;
            ui.Text(live && ui.TouchUI?T("点一下，敲响杯子。","Tap here to play the cup."):live?T("按空格，或点这里敲杯子。","Tap here or press Space to play the cup."):
                string.IsNullOrEmpty(saved)?T("你留了六秒，给下一位听众。","Six quiet seconds for the next listener."):
                T("你的节奏，留在了这台收音机里。","Your rhythm stayed on this radio."),M,py+216,27,Milk,false,.5f,.35f,w);
            ui.Rect(x,py+313,w,3,C(0x456076));
            for(int i=0;i<=60;i++) ui.Rect(x+i*w/60,py+307,i%10==0?2:1,i%10==0?18:11,Ice);
            void Beat(float t)
            {
                float u=x+w*t/Story.Duration;
                var color=t<=elapsed?Lime:A(Ice,167);
                ui.Rect(u-2.5f,py+276,5,73,color); ui.Dot(u,py+276,5,color);
            }
            if(live) foreach(float t in reply.Beats) Beat(t);
            else foreach(float t in Reply.Read(saved)) Beat(t);
            ui.Rect(x+w*elapsed/Story.Duration-2,py+259,4,106,Milk);
            if(live && ui.Click(x,py+171,w,213)) Choose(Op.Pick);
            ui.Text(live||playback?(6-elapsed).ToString("0.0")+" S":T("航程结束","END OF TRANSMISSION"),
                M,py+409,25,Ice,false,.5f,2);
            if(!live && ui.TouchUI) StoryRestart();
            else if(!live)
            {
                float xr=px+panelW-176;
                ui.Text(T("重走航线","RESTART"),xr,py+97,18,Ice,false,.5f);
                if(ui.Click(xr-69,py+72,138,50)) Choose(Op.ReplayStory);
            }
            if(live) Button(px+47,py+491,panelW-106,ui.TouchUI?TouchRow:64,T("轻敲","TAP"),Mark.Sound,Op.Pick,true);
            else
            {
                float half=(panelW-129)*.5f;
                Button(px+47,py+491,half,ui.TouchUI?TouchRow:64,T("返回码头","HOME"),Mark.Home,Op.Home,true);
                Button(px+69+half,py+491,half,ui.TouchUI?TouchRow:64,playback?T("播放中","PLAYING"):T("再听一次","LISTEN"),Mark.Replay,Op.Confirm);
            }
        }

        /// <summary>Rewind one moment from the results. The camera and timeline never issue gameplay inputs.</summary>
        public void ShowReplay(FinishReplay clip,Race race=null)
        {
            float margin=Min(Pad,61),bottom=H-(ui.TouchUI?82:64);
            float tap=ui.TapSize;
            ui.ScreenFade(0,0,W,185,C(0x02162d,222),C(0x02162d,0),true);
            ui.ScreenFade(0,H-204,W,204,C(0x02152a,0),C(0x02152a,231),true);
            ui.Rect(margin,41,92,33,Lime,7);
            ui.Text("REPLAY",margin+49,57,18,Ink,false,.5f,1.1f);
            ui.Text(T("最后六秒","FINAL SIX"),Tall?margin:margin+117,Tall?111:57,22,Milk,false,0,2);
            SpeedMeter(clip.Me);
            if(race!=null) DistanceMeter(new CourseRail(W,H-236),race,clip.Me);
            ui.Text(Timecode(clip.Time),Tall?W-margin:W-margin-(ui.TouchUI?tap+12:85),Tall?130:58,42,Milk,true,1,.7f,Tall?202:Min(232,M-margin-tap-156));
            IconButton(W-margin-(ui.TouchUI?tap*.5f:24),57,Mark.Close,Op.Back,ui.TouchUI?TouchIcon:52);
            string number="#"+Index(Livery.All[clip.Me.Skin].Number);
            if(race?.Network==true)
            {
                number=PilotLabel(race,clip.Me);
                if(race.Mode==Mode.Relay)
                    number=PairLabel(race,clip.Me.Id)+"   /   "+number+" + "+PilotLabel(race,clip.Boats[race.MateOf(clip.Me.Id)]);
            }
            ui.Text(number,margin,bottom-(ui.TouchUI?83:62),27,Milk,true,0,1.1f,W-2*margin-173);
            ui.Text((clip.Clock-FinishReplay.Duration).ToString("0.000")+" S",W-margin,bottom-(ui.TouchUI?83:59),23,Milk,false,1,1);
            IconButton(margin+(ui.TouchUI?tap*.5f:25),bottom,clip.Paused?Mark.Resume:Mark.Pause,Op.Freeze,ui.TouchUI?TouchIcon:54);
            float w=ui.TouchUI?(Tall?191:256):Tall?142:204;
            float high=ui.TouchUI?TouchRow:48;
            Button(W-margin-w-9,bottom-high*.5f,w,high,clip.Chase?T("追尾","CHASE"):T("电影","CINEMA"),Mark.Expand,Op.Cut);
            float start=margin+(ui.TouchUI?tap+30:88),width=W-margin-w-48-start,portion=clip.Clock/FinishReplay.Duration;
            ui.Rect(start,bottom-2,width,4,A(Ice,136));
            ui.Rect(start,bottom-3,width*portion,6,Lime);
            for(int i=0;i<=6;i++) ui.Rect(start+width*i/6-1,bottom-8,2,16,i<=clip.Clock?Lime:Ice);
            ui.Dot(start+width*portion,bottom,ui.TouchUI?14:8,Lime);
            float seek=ui.TouchUI?tap:50;
            if(ui.Click(start-12,bottom-seek*.5f,width+24,seek))
                Choose(Op.Seek,RoundToInt(Clamp01((ui.Pointer.x-start)/width)*6_000));
        }

        string Member(Race race,Pilot pilot)
        {
            string label=PilotLabel(race,pilot);
            return race.Network && pilot==race.Me?label+T(" (你)"," (YOU)"):label;
        }

        /// <summary>Order by the race rules, but colour and name teams by their original lobby positions.</summary>
        void TeamResults(Race race,float x,float w)
        {
            float heading=py+350,members=x+108,links=x+w*.62f,right=x+w-14;
            ui.Text(T("队伍","TEAM"),x+13,heading,17,Soft,false,0,.8f);
            ui.Text(T("成员","PILOTS"),members,heading,17,Soft,false,0,.8f);
            ui.Text(T("同步门","LINKS"),links,heading,17,Soft,false,.5f,.8f);
            ui.Text(T("双艇用时","TEAM TIME"),right,heading,17,Soft,false,1,.8f);
            for(int team=0;team<race.TeamCount;team++)
            {
                int place=race.TeamPlace(team),letter=race.Grid.Team(team*2);
                bool mine=race.TeamOf(race.LocalId)==team;
                float y=py+394+(place-1)*59;
                var accent=CrewInk(letter);
                var ink=mine?Lime:Milk;
                ui.Rect(x,y-24,w,48,mine?A(Lime,24):A(Ice,13));
                ui.Text("#"+place,x+13,y,26,ink,true);
                ui.Rect(x+53,y-16,33,32,accent,5);
                ui.Text(CrewLetter(letter),x+72,y,24,Ink,true,.5f);
                string a=Member(race,race.Pilots[team*2]),b=Member(race,race.Pilots[team*2+1]);
                float fit=links-members-64;
                if(ui.Measure(a+" + "+b,17)>fit)
                {
                    ui.Text(a,members,y-11,18,ink,false,0,.2f,fit);
                    ui.Text(b,members,y+11,18,ink,false,0,.2f,fit);
                }
                else ui.Text(a+" + "+b,members,y,21,ink,false,0,.37f,fit);
                int total=race.TeamLinks[team];
                ui.Text(total+" / "+race.LinkTarget,links,y,24,total>=race.LinkTarget?Sky:Soft,true,.5f,.38f,94);
                ui.Text(Timecode(race.TeamTime(team)),right,y,27,ink,true,1,.45f,right-links-60);
            }
            ui.Text(T("达标队先比双艇用时。未达标先比同步数，再比用时。",
                "Qualified teams rank by time. Others rank by links, then time."),
                x,py+558,19,Soft,false,0,.24f,w);
        }

        // All three host actions stay below the stamp strip, including on a 700-unit portrait canvas.
        void HostActions(float x,float w)
        {
            float y=py+642,span=w-54,width=span*.35f;
            if(ui.TouchUI)
            {
                if(Tall)
                {
                    Button(x,y,w-13,TouchRow,T("再来一场","REMATCH"),Mark.Replay,Op.Retry,true);
                    float part=(w-42)*.5f;
                    Button(x,y+TouchRow+18,part,TouchRow,T("调整阵容","EDIT CREWS"),Mark.Crew,Op.EditCrews);
                    Button(x+part+28,y+TouchRow+18,part,TouchRow,T("离开房间","LEAVE"),Mark.Home,Op.Leave);
                }
                else
                {
                    Button(x,y,width,TouchRow,T("再来一场","REMATCH"),Mark.Replay,Op.Retry,true);
                    Button(x+width+21,y,width,TouchRow,T("调整阵容","EDIT CREWS"),Mark.Crew,Op.EditCrews);
                    Button(x+width*2+42,y,span-width*2,TouchRow,T("离开房间","LEAVE"),Mark.Home,Op.Leave);
                }
                return;
            }
            bool hot=ui.Hot(x,y,width,65);
            ui.Rect(x,y,width,65,hot?Milk:Lime,12);
            marks.Draw(Mark.Replay,x+32,y+32,29,Ink);
            ui.Text(T("再来一场","REMATCH"),x+59,y+32,En?29:24,Ink,En,0,.7f,width-68);
            if(ui.Click(x,y,width,65)) Choose(Op.Retry);
            Button(x+width+21,y,width,65,T("调整阵容","EDIT CREWS"),Mark.Crew,Op.EditCrews);
            Button(x+width*2+42,y,span-width*2,65,T("离开房间","LEAVE"),Mark.Home,Op.Leave);
        }

        /// <summary>Keep the original single-pair target screen and use team standings only for multiple crews.</summary>
        public void Result(RegattaRun game,Tour cup,bool host,bool waitingForResults=false,bool roomClosed=false)
        {
            var race=game.Race;var p=race.Me;
            bool tour=race.Mode==Mode.Cup, last=tour && cup.Leg==2;
            bool team=race.Mode==Mode.Relay, trial=race.Mode==Mode.TimeTrial;
            bool crews=team && race.TeamCount>1;
            int mine=race.TeamOf(p.Id);
            bool linked=race.Links>=race.LinkTarget;
            bool gold=last?cup.Position==1:p.Place==1;
            string title=crews?(linked && race.TeamPlace(mine)==1?T("团队胜出","TEAM WIN"):T("团队完赛","TEAM FINISH")):
                team?(linked?T("同步成功","IN SYNC"):T("再试一次","TRY AGAIN")):
                trial?T("计时完成","TIME TRIAL"):last?T("杯赛结束","CUP COMPLETE"):gold?T("赢得比赛","VICTORY"):T("冲线","FINISH");
            Modal(T(race.Track.Spec.Chinese,race.Track.Spec.English.ToUpperInvariant())+
                (tour?"    /    "+(cup.Leg+1)+" — 3":race.Network?"    /    LAN":""),title,ui.TouchUI?1_088:933,
                ui.TouchUI?(Tall && race.Network && host?871:773):744,race.Recap?.Ready==true?231:0);
            float x=px+46,w=panelW-92;
            if(race.Recap?.Ready==true && ui.TouchUI)
                Button(px+panelW-360,py+31,210,TouchRow,T("回看六秒","REPLAY"),Mark.Resume,Op.Watch);
            else if(race.Recap?.Ready==true)
                Button(px+panelW-258,py+81,208,46,android?T("回看六秒","REPLAY"):T("回看六秒  R","REPLAY   R"),Mark.Resume,Op.Watch);
            GhostResult(game,x,py+170,w);
            string label=crews?"#"+race.TeamPlace(mine):team?race.Links+" / "+race.LinkTarget:trial?Timecode(p.Finish):
                "#"+(last?cup.Position:p.Place);
            ui.Text(label,x,py+222,trial?68:92,Lime,true,0,-1,w*.46f);
            ui.Text(crews?PairLabel(race,p.Id)+T("  /  队伍排名","  /  POSITION"):
                team?T("同步穿门","LINKED GATES"):trial?T("个人用时","TOTAL TIME"):
                last?T("杯赛总排名","CUP STANDING"):T("本场排名","POSITION"),x+3,py+292,ui.TouchUI?25:20,Soft,false,0,1.09f);
            string stats=trial?Mathf.RoundToInt(p.Top*3.6f)+" KM/H":Timecode(crews?race.TeamTime(mine):p.Finish);
            ui.Text(stats,px+panelW-46,py+222,65,Milk,true,1,.38f,w*.47f);
            string tag=crews?T("双艇用时","TEAM TIME"):game.Auto||race.Assisted||(tour&&cup.Exhibited)?T("领航体验","ASSISTED"):game.Record?
                T("个人新纪录","NEW PERSONAL BEST"):trial?T("最高速度","PEAK SPEED"):T("用时","TIME");
            ui.Text(tag,px+panelW-47,py+292,ui.TouchUI?25:20,game.Record?Lime:Ice,false,1,1);
            ui.Rect(x,py+327,w,1,A(Ice,100));
            if(crews) TeamResults(race,x,w);
            else if(tour || race.Network)
            {
                int count=race.Pilots.Length;
                for(int i=0;i<count;i++)
                {
                    var boat=tour?race.Pilots[cup.Order[i]]:race.Order[i];
                    float sy=py+359+i*40;
                    var ink=boat==p?Lime:Ice;
                    if(boat==p) ui.Rect(x,sy-18,w,36,A(Lime,22));
                    ui.Text("#"+(i+1),x+16,sy,22,ink,true);
                    ui.Text(Member(race,boat),x+78,sy,21,ink,false,0,.2f,w*.55f-92);
                    ui.Text(tour?"P"+boat.Place:boat.Gates+" "+T("门","GATES"),x+w*.55f,sy,20,ink);
                    ui.Text(tour?cup.Scores[boat.Id]+" PTS":Timecode(boat.Finish),x+w-15,sy,22,ink,false,1);
                }
                if(team) ui.Text(T("两艇在四秒内穿过同一扇门，计一次同步。","Cross the same gate within four seconds of each other."),
                    x,py+498,21,Soft,false,0,.35f,w);
            }
            else
            {
                void Stat(int i,string key,string val)
                {
                    float a=x+(i%2)*w*.51f,b=py+379+i/2*77;
                    ui.Text(key,a,b,ui.TouchUI?24:19,Ice,false,0,.51f,ui.TouchUI?w*.178f:0);
                    ui.Text(val,a+w*.448f,b,ui.TouchUI?36:31,Milk,true,1,0,ui.TouchUI?w*.26f:0);
                }
                Stat(0,T("首圈","LAP 1"),Timecode(p.FirstLap));
                Stat(1,T("末圈","LAP 2"),Timecode(p.Finish-p.FirstLap));
                Stat(2,T("穿门","GATES"),p.Gates.ToString());
                Stat(3,T("最多连击","BEST CHAIN"),"× "+p.MaxChain);
                Stat(4,trial?T("越障","DODGES"):T("最高速度","PEAK SPEED"),trial?p.Dodges.ToString():RoundToInt(p.Top*3.6f)+" KM/H");
                Stat(5,T("得分","SCORE"),p.Score.ToString());
            }
            if(race.Challenges && !options.ChallengesOff) VenueResult(game,x,py+605,w);
            if(race.Network && host)
            {
                if(waitingForResults)
                    ui.Text(T("正在同步各艇成绩…","Sharing results with pilots..."),x+w*.5f,py+674,23,Ice,false,.5f,.5f,w);
                else HostActions(x,w);
                return;
            }
            bool toNext=tour&&!last;
            string again=toNext?T("下一站","NEXT RACE"):race.Network?T("等待房主","WAITING"):T("再来一场","RETRY");
            float half=(w-42)*.52f;
            if(roomClosed)
            {
                ui.Text(T("房主已关闭房间。","The host closed the room."),x+12,py+674,23,Ice,false,0,.35f,half-12);
                Button(x+half+25,py+642,w-half-37,ui.TouchUI?TouchRow:65,T("主菜单","HOME"),Mark.Home,Op.Home,true);
                return;
            }
            if(!race.Network) Button(x,py+642,half,ui.TouchUI?TouchRow:65,again,toNext?Mark.Next:Mark.Replay,toNext?Op.Next:Op.Retry,true);
            else ui.Text(again,x+17,py+677,23,Lime);
            Button(x+half+25,py+642,w-half-37,ui.TouchUI?TouchRow:65,race.Network?T("离开房间","LEAVE ROOM"):T("主菜单","HOME"),Mark.Home,race.Network?Op.Leave:Op.Home);
        }
    }
}
