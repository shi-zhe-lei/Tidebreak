using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        float panelW,px,py;

        void Modal(string tag,string title,float w=824,float h=644)
        {
            panelW=Min(W-Pad*1.48f,w);px=M-panelW/2;py=(H-h)*.5f;
            ui.Rect(0,0,W,H,C(0x010b1e,150));
            ui.Rect(px,py,panelW,h,C(0x07192f,242));
            ui.Rect(px,py,panelW,3,C(0x5debe5,97));
            ui.Rect(px,py,93,4,Lime);
            ui.Text(tag,px+44,py+44,19,Lime,false,0,3);
            ui.Text(title,px+41,py+101,En?58:44,Milk,En,0,1.5f,panelW-165,.09f);
            IconButton(px+panelW-53,py+57,Mark.Close,Op.Back,48);
            ui.Rect(px+44,py+150,panelW-88,1.42f,A(Soft,74));
        }

        public void Paused(bool connected,RegattaRun game=null,bool share=false,bool streaming=false)
        {
            bool ghost=!connected && game!=null && GhostRecords.Allowed(game.Race.Mode);
            Modal("PIT  /  07",connected?T("比赛继续中","RACE IS LIVE"):T("已暂停","PAUSED"),580,(connected?452:ghost?610:530)+(share?78:0));
            float x=px+45,w=panelW-104;
            Button(x,py+179,w,66,T("继续驾驶","RESUME"),Mark.Resume,Op.Resume,true);
            if(!connected) Button(x,py+262,w,62,T("重新开始","RESTART"),Mark.Replay,Op.Retry);
            Button(x,py+(connected?261:340),w,62,T("设置","SETTINGS"),Mark.Settings,Op.Settings);
            if(ghost) GhostSwitch(x,py+416,w,game.Race.Mode,game);
            float last=py+(connected?339:ghost?494:418);
            if(share) Button(x,last,w,62,WatchLabel(streaming),Mark.Pin,Op.WatchOpen);
            Button(x,last+(share?78:0),w,62,connected?T("离开房间","LEAVE ROOM"):T("返回主菜单","MAIN MENU"),Mark.Home,connected?Op.Leave:Op.Home);
        }

        public void ExitPrompt()
        {
            Modal("TIDEBREAK",T("退出游戏？","QUIT RACING?"),620,296);
            Button(px+44,py+183,(panelW-120)*.48f,64,T("取消","BACK"),Mark.Back,Op.Back);
            Button(M+7,py+183,(panelW-120)*.5f,64,T("退出","QUIT"),Mark.Stop,Op.Quit,true);
        }

        public void Manual(bool touch=false)
        {
            Modal("PILOT NOTES",T("驾驶指南","HOW TO RACE"),862,744);
            string[] keys={"A   D","W   S","SHIFT","SPACE","P","G","C   /   F3","ESC   /   V"};
            string[] text=En?new[]{"Steer left or right. Follow the buoys.","Accelerate or brake. Release to cruise.","Spend charge for speed. Blue gates refill it.",
                "Jump red barriers or catch a gold gate.","Pilot assist. These runs cannot set records.","Toggle the ghost in solo races.","Change view or toggle performance data.","Pause or toggle sound."}:
                new[]{"左右操舵，跟随浮标入弯。","加速或制动。松手后自动巡航。","按住消耗能量加速，穿蓝门补能。","跳过红色拦杆，或跃入金色光门。","自动领航。使用后本场不计个人纪录。","在单人比赛中切换幽灵艇。","切换视角或显示性能数据。","暂停或切换声音。"};
            if(touch)
            {
                keys[0]=T("左右拖动","DRAG");
                keys[1]=T("滑杆中段","CENTRE");
                keys[2]=T("上下推拉","SLIDER");
                keys[3]=T("上划","SWIPE UP");
                if(android)
                {
                    keys[4]=T("蓝门","BLUE GATES");
                    text[4]=T("穿过蓝门补充能量，再上推滑杆冲刺。","Pass blue gates to refill energy, then push up to boost.");
                    keys[5]=T("暂停菜单","PAUSE");
                    keys[6]=T("设置","SETTINGS");
                    text[6]=T("在驾驶里切换视角，在画面里查看性能。","Change the camera under Pilot or show telemetry under Display.");
                    keys[7]=T("右上角","TOP RIGHT");
                    text[7]=T("暂停单人比赛，联机时比赛继续。","Pause a solo race. LAN races continue while the menu is open.");
                }
                text[0]=T("拖动画面转向，幅度越大转向越快。","Drag sideways to steer. Drag farther to turn harder.");
                text[1]=T("按住前进，松手恢复巡航。","Hold the centre to drive. Release to cruise.");
                text[2]=T("上推冲刺，下拉减速，也可直接按两端。","Slide up to boost or down to brake. Or hold either end.");
                text[3]=T("上划画面跳跃，转弯时也可以跳。","Swipe up on the course to jump while steering.");
            }
            for(int i=0;i<keys.Length;i++)
            {
                float y=py+188+i*51;
                ui.Rect(px+45,y-21,147,42,C(0x163553),7);
                ui.Text(keys[i],px+121,y,20,Milk,false,.5f,1.65f);
                ui.Text(text[i],px+224,y,En?23:22,Ice,false,0,.4f,panelW-266);
            }
            ui.Text(touch?T("一指控制滑杆，另一指可以同时转向和跳跃。","Use one thumb for speed and the other to steer and jump."):
                    T("入门技巧  ·  跟在前艇尾流里也能充能。","TIP   /   Slipstream behind another boat to recharge."),
                px+47,py+611,20,Lime,false,0,.5f,panelW-86);
            Button(px+44,py+650,panelW-99,60,T("知道了","GOT IT"),Mark.Next,Op.Back,true);
        }

        string Toggle(bool on)=>on?T("开启","ON"):T("关闭","OFF");
        public string Preset(int n)=>n switch {0=>T("流畅","LOW"),1=>T("均衡","MEDIUM"),2=>T("高","HIGH"),3=>T("极致","ULTRA"),_=>T("电影","CINEMA")};

        void ToggleRow(int row,string label,string value,bool enabled=true)
        {
            bool expanded=Tab==2 || Tab==0 && !android && Horizon.HdrActive;
            float x=px+40,y=py+(expanded?246+row*46:261+row*60),w=panelW-80;
            float half=expanded?22:28;
            bool selected=Row==row && enabled;
            var color=enabled?Milk:A(Soft,138);
            if(enabled && ui.Hot(x,y-half,w,half*2)) ui.Rect(x,y-half+1,w,half*2-2,Over);
            else if(selected) ui.Rect(x,y-half+1,w,half*2-2,C(0x102d48));
            if(selected) ui.Rect(x,y-15,4,30,Lime);
            ui.Text(label,x+20,y,23,color,false,0,.56f,w*.48f);
            float p=x+w-Max(136,w*.215f);
            ui.Text(value,p,y,23,selected?Lime:color,false,.5f,.44f,w*.305f);
            if(!enabled) return;
            for(int side=-1;side<=1;side+=2)
            {
                float u=p+side*Max(108,w*.172f);
                bool hot=ui.Hot(u-25,y-24,50,48);
                ui.Chevron(u,y,17,side,hot?Lime:Ice,3.1f);
            }
            if(ui.Click(x,y-half,w,half*2))
            {
                Row=row;
                int sign=ui.Pointer.x>p-Max(108,w*.172f)-32 && ui.Pointer.x<p-43 ? -1:1;
                Choose(Op.Tune,sign*(row+1));
            }
        }

        /// <summary>Use the same release as the network handshake, with guidance specific to this device.</summary>
        void AboutPanel()
        {
            float x=px+44,w=panelW-88,right=x+w;
            bool browser=Application.platform==RuntimePlatform.WebGLPlayer;
            string platform=browser?T("浏览器","WEB"):Application.platform switch {
                RuntimePlatform.OSXPlayer=>"macOS",RuntimePlatform.WindowsPlayer=>"Windows",
                RuntimePlatform.LinuxPlayer=>"Linux",RuntimePlatform.Android=>"Android",_=>"Unity Editor"
            };
            ui.Fade(x,py+249,w,143,C(0x16415d),C(0x09243c));
            ui.Rect(x,py+249,4,143,Sky);
            marks.Flagship(x+23,py+288,57,Lime);
            ui.Text(T("破潮   /   TIDEBREAK","TIDEBREAK"),x+102,py+302,En?41:32,Milk,true,0,1.3f,w*.64f-105);
            ui.Text("Tideline Team",x+102,py+347,19,Ice,false,0,1.1f,w*.64f-105);
            ui.Text("v"+Net.Wire.Release,right-21,py+302,39,Lime,true,1,.7f,w*.32f);
            ui.Text(platform,right-21,py+347,20,Ice,false,1,.9f,w*.32f);
            ui.Text(T("联机版本核验","VERSION CHECK"),x,py+441,23,Milk,false,0,.55f,w*.6f);
            ui.Text(T("协议 ","PROTOCOL ")+Net.Wire.Version,right,py+441,18,Sky,false,1,.95f,w*.34f);
            ui.Text(android?T("参赛和观战时，各端游戏版本号须完全一致。","Racing and spectating require identical game versions."):
                T("参赛、观战和手机配对时，各端游戏版本号须完全一致。",
                "Racing, spectating and phone pairing require identical game versions."),
                x,py+486,20,Ice,false,0,.25f,w);
            ui.Rect(x,py+523,w,1,A(Ice,68));
            ui.Text(android?T("版本不同？请更新到同一版后再加入。","Update both devices to the same version before joining."):
                browser?T("版本不同？关闭旧标签页，重新打开对方分享的网址。",
                "If versions differ, close the old tab and open the new link."):
                T("版本不同？电脑请更新到同一版，手机请重新扫码。",
                "Use the same desktop release. On a phone, scan the code again."),
                x,py+561,20,Ice,false,0,.25f,w);
        }

        public void Settings(Mode mode=Mode.Sprint)
        {
            if(Tab==3 && Reading) { Guide();return; }
            Modal("SYSTEM",T("设置","SETTINGS"),826,734);
            float w=(panelW-120)/5;
            for(int i=0;i<5;i++)
            {
                float x=px+43+i*(w+8);
                string label=i==0?T("画面","DISPLAY"):i==1?T("声音","SOUND"):i==2?T("驾驶","PILOT"):i==3?T("高级","ADVANCED"):T("关于","ABOUT");
                bool active=i==Tab;
                ui.Rect(x,py+169,w,49,active?Lime:ui.Hot(x,py+169,w,49)?Over:C(0x193954),6);
                ui.Text(label,x+w*.5f+3,py+193,21,active?Ink:Milk,false,.5f,1.5f,w-12);
                if(ui.Click(x,py+169,w,49)) Choose(i==4?Op.About:Op.Display,i);
            }
            string line="";
            if(Tab==0 && android)
            {
                ToggleRow(0,T("画质预设","QUALITY"),Preset(options.Quality));
                string rate=options.Refresh==0?T("跟随屏幕","DISPLAY"):
                    (options.Automatic?T("自动 ","AUTO "):"")+options.FrameCap+" FPS";
                ToggleRow(1,T("帧率上限","FRAME LIMIT"),rate,options.Refresh>30);
                ToggleRow(2,T("性能面板","TELEMETRY"),options.Stats==0?Toggle(false):options.Stats==1?T("精简","COMPACT"):T("详细","DETAILED"));
                float x=px+44,span=panelW-88;
                ui.Fade(x,py+435,span,120,C(0x16415d),C(0x09243c));
                ui.Rect(x,py+435,4,120,Sky);
                ui.Text("Android   /   "+SystemInfo.graphicsDeviceType,x+21,py+466,20,Sky,false,0,.55f,span-42);
                string hz=options.Refresh>0?"   /   "+options.Refresh+" Hz":"";
                ui.Text(Screen.width+" × "+Screen.height+hz,x+21,py+517,34,Milk,true,0,.8f,span-42);
                line=T("帧率上限跟随屏幕刷新率，也可手动降低。","The automatic limit follows the display. Select a lower limit to save power.");
            }
            else if(Tab==0)
            {
                bool browser=Application.platform==RuntimePlatform.WebGLPlayer;
                ToggleRow(0,T("画质预设","QUALITY"),Preset(options.Quality));
                string rate=browser?T("跟随浏览器","BROWSER"):options.Refresh==0?T("跟随屏幕","DISPLAY"):
                    (options.Automatic?T("自动 ","AUTO "):"")+options.FrameCap+" FPS";
                ToggleRow(1,T("帧率上限","FRAME LIMIT"),rate,!browser&&!options.VSync&&options.Refresh>30);
                ToggleRow(2,T("垂直同步","V-SYNC"),browser?T("浏览器管理","BROWSER"):Toggle(options.VSync),!browser);
                bool available=Horizon.HdrAvailable||Horizon.HdrActive;
                string valueHdr=available?Toggle(Horizon.HdrActive):T("当前不可用","UNAVAILABLE");
                line=browser?T("网页版跟随浏览器刷新率，使用 SDR 输出。","The browser controls refresh and uses SDR output."):
                    T("开启 HDR 需要兼容的屏幕，并在系统中启用 HDR。","HDR requires a compatible display with system HDR enabled.");
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                var system=WindowsDisplay.Current;
                if(!available)
                {
                    if(system.Output==WindowsDisplay.Mode.Hdr)
                    {
                        valueHdr=T("游戏为 SDR","GAME IN SDR");
                        line=T("系统 HDR 已开启。双显卡电脑可尝试用高性能显卡启动。","System HDR is on. On dual-GPU PCs, try the high-performance GPU.");
                    }
                    else if(system.Output==WindowsDisplay.Mode.Off) valueHdr=T("系统已关闭","OFF IN OS");
                    else if(system.Output==WindowsDisplay.Mode.Limited) valueHdr=T("系统限制","OS LIMITED");
                    else if(system.Output==WindowsDisplay.Mode.Unsupported) valueHdr=T("屏幕不支持","NO HDR");
                }
#endif
                ToggleRow(3,T("HDR 输出","HDR OUTPUT"),valueHdr,available);
                ToggleRow(4,T("性能面板  /  F3","TELEMETRY  /  F3"),options.Stats==0?Toggle(false):options.Stats==1?T("精简","COMPACT"):T("详细","DETAILED"));
                ToggleRow(5,T("全屏","FULLSCREEN"),Toggle(Screen.fullScreen));
                if(available) line=T("HDR 以实际输出状态为准。","HDR reflects the actual display mode.");
                if(Horizon.HdrActive)
                {
                    var curve=Horizon.DisplayCurve(options);
                    string Nits(int setting,float effective)=>(setting==0?T("自动 ","AUTO "):"")+effective.ToString("F0");
                    ToggleRow(6,T("峰值亮度  /  尼特","PEAK  /  NITS"),Nits(options.Peak,curve.x));
                    ToggleRow(7,T("纸白亮度  /  尼特","PAPER WHITE  /  NITS"),Nits(options.White,curve.y));
                    line=T("峰值控制高光，纸白控制界面亮度。可随时恢复自动。","Peak controls highlights. Paper white adjusts UI brightness.");
                }
                else if(Row>5) Row=3;
            }
            else if(Tab==4) AboutPanel();
            else if(Tab==3) line=GraphicsPanel();
            else if(Tab==1)
            {
                ToggleRow(0,T("声音","SOUND"),Toggle(!options.Muted));
                ToggleRow(1,T("音乐音量","MUSIC"),options.Music*10+" %");
                ToggleRow(2,T("音效音量","EFFECTS"),options.Fx*10+" %");
                line=android?T("主菜单右上角可切换声音。","Toggle sound at the top right of the main menu."):T("按 V 随时切换声音。","Press V to toggle sound.");
            }
            else
            {
                ToggleRow(0,T("语言","LANGUAGE"),En?"English":"中文");
                ToggleRow(1,android?T("驾驶视角","CAMERA"):T("驾驶视角  /  C","CAMERA  /  C"),options.View switch {0=>T("追尾","CHASE"),1=>T("艇首","BOW"),2=>T("远景","WIDE"),_=>T("座舱","COCKPIT")});
                ToggleRow(2,T("减少镜头晃动","REDUCED MOTION"),Toggle(options.LessMotion));
                ToggleRow(3,T("入门提示","PILOT TIPS"),Toggle(options.Hint));
                ToggleRow(4,T("电脑对手","RIVAL SKILL"),Skill());
                ToggleRow(5,T("方位提示","BEARINGS"),options.Bearings switch
                {
                    BearingMode.All=>T("全部","ALL"), BearingMode.Off=>Toggle(false), _=>T("智能","SMART")
                });
                ToggleRow(6,T("海域特色","COURSE EVENTS"),Toggle(!options.ChallengesOff));
                bool canGhost=GhostRecords.Allowed(mode);
                ToggleRow(7,android?T("幽灵艇","GHOST"):T("幽灵艇  /  G","GHOST  /  G"),canGhost?Toggle(options.ShowGhost(mode)):T("仅单人","SOLO ONLY"),canGhost);
                line=Row==7?(!canGhost?T("剧情与联机不显示幽灵艇。","Ghosts are unavailable in story and LAN races."):
                    mode==Mode.TimeTrial?T("计时挑战单独保存影像。首次使用示范艇。","Time trials use separate ghosts. A demo leads the first run."):
                    T("单场与杯赛共用影像。没有个人影像时，跟随示范艇。","Quick races and cups share a ghost. A demo leads until you save a run.")):
                    Row==6?T("顺路收集海域印记，不影响成绩。联机由房主建房时决定。",
                    "Optional stamps do not affect results. The host sets the room rule at creation."):
                    Row==5?T("箭头指向艇的方位，距离为直线距离。智能模式合并同向提示。",
                    "Arrows show bearing and direct distance. Smart groups nearby directions."):
                    T("对手难度从下一场单人比赛生效。","Rival skill takes effect in the next solo race.");
            }
            ui.Text(line,px+50,py+616,19,Soft,false,0,.2f,panelW-100);
            Button(px+43,py+648,panelW-100,56,T("完成","DONE"),Mark.Next,Op.Back,true);
        }

        string Skill()=>options.Class switch {0=>T("新秀","ROOKIE"),1=>T("标准","SPORT"),_=>T("高手","EXPERT")};

        public void EventList()
        {
            Modal("RACE CONTROL",T("赛事选择","RACE TYPE"),840,748);
            for(int i=0;i<3;i++)
            {
                float x=px+44,y=py+177+i*107,w=panelW-94;
                bool selected=i==options.Event;
                ui.Rect(x,y,w,94,selected?Lime:ui.Hot(x,y,w,94)?Over:C(0x14324d),8);
                var fg=selected?Ink:Milk;
                marks.Draw(i==0?Mark.Race:i==1?Mark.Cup:Mark.Replay,x+49,y+47,40,fg);
                string title=i==0?T("单场竞速","QUICK RACE"):i==1?T("三站杯赛","TOUR CUP"):T("计时挑战","TIME TRIAL");
                string desc=i==0?T("两圈决胜，和五艘艇同场争先。","Two laps with five rivals."):i==1?
                    CupName(options.Course)+T("，从当前海域出发，三站累计积分。","   /   Three races starting here."):
                    T("独自出发，刷新两圈最快时间。","Set your fastest two-lap time without rivals.");
                ui.Text(title,x+95,y+29,En?30:24,fg,En,0,1.12f);
                ui.Text(desc,x+95,y+66,20,selected?Ink:Ice,false,0,.4f,w-134);
                if(ui.Click(x,y,w,94)) Choose(Op.Pick,i);
            }
            if(options.Event!=2)
            {
                float y=py+536;
                ui.Text(T("电脑对手","RIVAL SKILL"),px+48,y,21,Milk);
                ui.Text(Skill(),px+panelW-168,y,21,Lime,false,.5f);
                for(int k=-1;k<=1;k+=2)
                {
                    float x=px+panelW-168+k*90;
                    ui.Chevron(x,y,18,k,Milk);
                    if(ui.Click(x-28,y-25,56,50)) Choose(Op.Difficulty,k);
                }
            }
            GhostSwitch(px+44,py+579,panelW-94,options.Event==2?Mode.TimeTrial:options.Event==1?Mode.Cup:Mode.Sprint);
            Button(px+43,py+654,panelW-100,61,T("确认赛事","CONFIRM"),Mark.Next,Op.Back,true);
        }

        internal void PhotoStatus(HangarPhoto photo)
        {
            string text=photo.Running?T("静帧渲染  ","TRACING  ")+RoundToInt(100*photo.Progress)+"%    F9  "+T("取消","CANCEL"):
                photo.Status=="Saved"?T("已存至 Hangar  /  F9 再拍","SAVED IN HANGAR  /  F9 AGAIN"):
                photo.Status=="Photo failed"?T("保存失败  /  F9 重试","SAVE FAILED  /  F9 RETRY"):
                T("F9  /  拍摄静帧","F9  /  TRACE PHOTO");
            float w=Min(W*.57f,ui.Measure(text,18)+36);
            ui.Rect(Pad,H-347,w,42,Panel,5);
            ui.Text(text,Pad+17,H-326,18,photo.Running?Lime:Ice,false,0,0,w-29);
        }

        public void Garage()
        {
            ui.Fade(0,0,W*.61f,H,C(0x03182e,231),C(0x03182e,0));
            ui.Fade(0,H*.67f,W,H*.33f,C(0x03182e,0),C(0x03182e,226),true);
            IconButton(W-Pad-25,63,Mark.Close,Op.Back);
            float x=Pad;
            var l=Livery.All[options.Skin];
            ui.Text(T("机库    /    涂装","HANGAR    /    LIVERY"),x,86,24,Lime,false,0,2);
            ui.Text(Index(l.Number),x-6,234,230,Milk,true,0,-7,hullDigits:true);
            ui.Text(T(l.Chinese,l.English),x,383,58,Milk,En,0,2,440,.1f);
            if(!En) ui.Text(l.English,x+2,441,23,Ice,true,0,3);
            float y=H-202;
            float tabWidth=Tall?Min(144,(W-2*Pad-32)/4):96;
            for(int i=0;i<4;i++)
            {
                float u=x+i*(tabWidth+8);
                bool active=Detail==i;
                string name=i switch {1=>T("座舱","CANOPY"),2=>T("翼面","WINGS"),3=>T("推进器","JETS"),_=>T("全艇","HULL")};
                ui.Rect(u,y-79,tabWidth,47,active?Lime:ui.Hot(u,y-79,tabWidth,47)?Over:Panel,6);
                ui.Text(name,u+tabWidth*.5f+3,y-56,En?22:19,active?Ink:Milk,En,.5f,1,tabWidth-14);
                if(ui.Click(u,y-79,tabWidth+5,47)) Choose(Op.Inspect,i);
            }
            for(int i=0;i<6;i++)
            {
                float u=x+i*70;
                if(i==options.Skin) ui.Rect(u-6,y-6,66,59,Milk,12);
                ui.Rect(u,y,54,47,C(Livery.All[i].Body),10);
                ui.Rect(u+24,y,12,47,C(Livery.All[i].Trim),10);
                if(ui.Click(u-3,y-9,66,65)) Choose(Op.Pick,i);
            }
            Button(x,H-112,395,68,T("使用涂装","EQUIP"),Mark.Wing,Op.Back,true);
            if(!Tall && Detail!=0) ui.Rect(W-Pad-524,H-99,535,48,C(0x03182e,192),8);
            if(!Tall) ui.Text(android?T("拖动旋转    /    点击切换视角    /    所有涂装性能相同","DRAG TO ROTATE    /    TAP FOR DETAILS    /    EQUAL PERFORMANCE"):
                T("拖动旋转    /    ↑ ↓ 切换视角    /    所有涂装性能相同","DRAG TO ROTATE    /    UP + DOWN FOR DETAILS    /    EQUAL PERFORMANCE"),W-Pad,H-76,19,Soft,false,1,.8f,W-Pad*2-451);
        }
    }
}
