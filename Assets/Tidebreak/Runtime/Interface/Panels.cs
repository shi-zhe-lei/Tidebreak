using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        float panelW,px,py;

        void Modal(string tag,string title,float w=824,float h=644,float reserve=0)
        {
            panelW=Min(W-Pad*1.48f,w);px=M-panelW/2;py=(H-h)*.5f;
            if(ui.TouchUI) { TouchDialog(h,tag,title,reserve);return; }
            ui.Backdrop(C(0x010b1e,150),C(0x010b1e,150));
            ui.Rect(px,py,panelW,h,C(0x07192f,242));
            ui.Rect(px,py,panelW,3,C(0x5debe5,97));
            ui.Rect(px,py,93,4,Lime);
            ui.Text(tag,px+44,py+44,19,Lime,false,0,3,panelW-165-reserve);
            ui.Text(title,px+41,py+101,En?58:44,Milk,En,0,1.5f,panelW-165-reserve,.09f);
            IconButton(px+panelW-53,py+57,Mark.Close,Op.Back,48);
            ui.Rect(px+44,py+150,panelW-88,1.42f,A(Soft,74));
        }

        public void Paused(bool connected,RegattaRun game=null,bool share=false,bool streaming=false)
        {
            bool ghost=!connected && game!=null && GhostRecords.Allowed(game.Race.Mode);
            if(ui.TouchUI) { TouchPause(connected,game,ghost,share,streaming);return; }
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
            Modal("TIDEBREAK",T("退出游戏？","QUIT RACING?"),620,ui.TouchUI?326:296);
            Button(px+44,py+183,(panelW-120)*.48f,ui.TouchUI?TouchRow:64,T("取消","BACK"),Mark.Back,Op.Back);
            Button(M+7,py+183,(panelW-120)*.5f,ui.TouchUI?TouchRow:64,T("退出","QUIT"),Mark.Stop,Op.Quit,true);
        }

        public void Manual(bool touch=false)
        {
            Modal("PILOT NOTES",T("驾驶指南","HOW TO RACE"),ui.TouchUI?1_058:862,ui.TouchUI?805:744);
            string[] keys={"A   D","W   S","SHIFT","SPACE","P","G","C   /   F3","ESC   /   V"};
            string[] text=En?new[]{"Steer left or right. Follow the buoys.","Accelerate or brake. Release to cruise.","Spend charge for speed. Blue gates refill it.",
                "Jump red barriers or catch a gold gate.","Pilot assist. These runs cannot set records.","Toggle the ghost in solo races.","Change view or toggle performance data.","Pause or toggle sound."}:
                new[]{"左右操舵，跟随浮标入弯。","加速或制动。松手后自动巡航。","按住消耗能量加速，穿蓝门补能。","跳过红色拦杆，或跃入金色光门。","自动领航。使用后本场不计个人纪录。","在单人比赛中切换幽灵艇。","切换视角或显示性能数据。","暂停或切换声音。"};
            if(touch || ui.TouchUI)
            {
                keys[0]=T("左右拖动","DRAG");
                keys[1]=T("滑杆中段","CENTRE");
                keys[2]=T("上下推拉","SLIDER");
                keys[3]=T("上划","SWIPE UP");
                if(android || ui.TouchUI)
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
            if(ui.TouchUI)
            {
                keys[^2]=T("相机按钮","CAMERA");
                text[^2]=T("点右上角相机切换驾驶视角。","Tap the top-right camera to change view.");
                keys[^1]=T("暂停按钮","PAUSE");
                text[0]=T("左右拖动转向，拖得越远转得越快。","Drag sideways to steer. Drag farther for tighter turns.");
                text[2]=T("上推冲刺，下拉减速。","Slide up to boost or down to brake.");
                text[4]=T("穿过蓝门补能。","Cross a blue gate to recharge.");
                text[^1]=T("单人暂停，联机比赛继续。","Solo pauses. LAN races stay live.");
            }
            bool buttons=(touch || ui.TouchUI) && !options.ClassicDrive;
            if(buttons && options.AutoGas)
            {
                keys[0]=T("横拖","DRAG");
                keys[1]=T("自动给油","AUTO GAS");
                keys[2]=T("刹车","BRAKE");
                keys[3]=T("跳跃","JUMP");
                keys[4]=T("冲刺","BOOST");
                text[0]=T("按住左侧横拖转向，松手回正。","Drag on the left to steer. Lift to centre.");
                text[1]=T("起步后自动加速，无需按住油门。","The boat accelerates on its own.");
                text[2]=T("按住刹车减速，松开继续加速。","Hold to slow down. Release to accelerate.");
                text[3]=T("点右侧上箭头，或从闪电滑上去。","Tap the up arrow or slide up from the bolt.");
                text[4]=T("按住闪电冲刺，穿过蓝门补能。","Hold the bolt to boost. Blue gates recharge it.");
            }
            else if(buttons)
            {
                keys[0]=T("方向键","ARROWS");
                keys[1]=T("油门","GAS");
                keys[2]=T("制动","BRAKE");
                keys[3]=T("跳跃","JUMP");
                keys[4]=T("冲刺","BOOST");
                text[0]=T("按住左下箭头转向，横滑换向。","Hold a left-side arrow. Slide across to change direction.");
                text[1]=T("按住右下油门前进，松手巡航。","Hold gas to accelerate. Lift to cruise.");
                text[2]=T("按住制动减速，也可从油门滑过去。","Press brake or slide onto it from gas.");
                text[3]=T("点跳跃，或从方向键向上划。","Tap jump or swipe up from a steering arrow.");
                text[4]=T("按住闪电冲刺，穿过蓝门补能。","Hold the bolt to boost. Blue gates recharge it.");
            }
            for(int i=0;i<keys.Length;i++)
            {
                float y=py+188+i*51;
                if(ui.TouchUI) y=py+190+i*51;
                if(ui.TouchUI) ui.Fade(px+45,y+24,panelW-89,1.6f,A(Ice,41),A(Ice,5));
                else ui.Rect(px+45,y-21,147,42,C(0x163553),7);
                ui.Text(keys[i],px+121,y,ui.TouchUI?24:20,ui.TouchUI?Sky:Milk,false,.5f,1,134);
                ui.Text(text[i],px+224,y,ui.TouchUI?26:En?23:22,Ice,false,0,.4f,panelW-266);
            }
            ui.Text(buttons && options.AutoGas?T("轻拖微调，拖远转急弯。满舵后往回拖就能回舵。","Drag a little to adjust or farther to turn. Drag back to unwind."):
                buttons?T("按住油门滑到跳跃，腾空时仍能加速。","Slide from gas to jump to stay on the throttle in the air."):
                touch || ui.TouchUI?T("一指控制滑杆，另一指可以同时转向和跳跃。","Use one thumb for speed and the other to steer and jump."):
                    T("入门技巧  ·  跟在前艇尾流里也能充能。","TIP   /   Slipstream behind another boat to recharge."),
                px+47,py+(ui.TouchUI?648:611),ui.TouchUI?23:20,Lime,false,0,.5f,panelW-86);
            Button(px+44,py+(ui.TouchUI?685:650),panelW-99,ui.TouchUI?TouchRow:60,T("知道了","GOT IT"),Mark.Next,Op.Back,true);
        }

        string Toggle(bool on)=>on?T("开启","ON"):T("关闭","OFF");
        public string Preset(int n)=>n switch {0=>T("流畅","LOW"),1=>T("均衡","MEDIUM"),2=>T("高","HIGH"),3=>T("极致","ULTRA"),_=>T("电影","CINEMA")};

        void ToggleRow(int row,string label,string value,bool enabled=true)
        {
            if(ui.TouchUI)
            {
                bool binary=Tab==0 && !android && (row is 2 or 3 or 5) || Tab==1 && row==0 || Tab==2 && (row is 2 or 3 or 6 or 7);
                TouchSelector(touchOptions.RowBox(row),row,label,value,enabled,false,binary);
                return;
            }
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
            ui.Text(T("Gary_6Stones   ·   个人开发者","Gary_6Stones   ·   Solo developer"),x+102,py+347,19,Ice,false,0,1.1f,w*.64f-105);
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

        // The current row anchors pagination. A rotation or a return from Help keeps that row visible.
        internal struct OptionsLayout
        {
            internal Rect Body,Done,Reset,Footer,Note;
            internal int Page,Pages,PerPage,Columns;
            float tabX,tabY,tabWidth,tabHeight,groupTop,rowHeight,tap;
            int groupColumns;
            bool rail;
            internal bool SideTabs=>rail;
            const float Gap=7;

            internal void Arrange(Rect panel,float size,bool tablet,int count,int index,bool graphics,bool display)
            {
                tap=size;
                rail=panel.width>=1_120;
                float edge=rail?28:22;
                float left=panel.x+edge,top=panel.y+160,bottom=panel.yMax-16;
                float width=panel.width-2*edge;
                Reset=new Rect(panel.xMax-125-Min(210,width*.31f),panel.y+21,Min(210,width*.31f),Max(84,tap));
                tabX=left;tabY=top;
                tabWidth=rail?Clamp(width*.18f,177,240):(width-4*Gap)/5;
                tabHeight=rail?Min(122,(bottom-top-5*Gap)/6):tap;
                Footer=new Rect(left,bottom-tap,width,tap);
                if(rail)
                {
                    Done=new Rect(left,bottom-tabHeight,tabWidth,tabHeight);
                    left+=tabWidth+16;
                    width-=tabWidth+16;
                }
                else
                {
                    top+=tap+Gap;
                    bottom=Footer.y-Gap;
                    Done=Footer;
                }
                groupTop=top;
                groupColumns=width>=8*(Max(92,tap)+Gap)?8:4;
                if(graphics) top+=(8/groupColumns)*(tap+Gap);
                Body=new Rect(left,top,width,bottom-top);
                Note=new Rect(left,bottom-64,width,64);
                Columns=count>4 && width>=(tablet?766:846)?2:1;
                float available=Body.height-Note.height-(display?126:0);
                int slots=Max(1,FloorToInt((available+Gap)/(tap+Gap)));
                int rows=Max(1,(count+Columns-1)/Columns);
                Pages=(rows+slots-1)/slots;
                int shown=(rows+Pages-1)/Pages;
                PerPage=shown*Columns;
                Page=Clamp(index/PerPage,0,Pages-1);
                rowHeight=Min(count<=3?185:tablet?143:161,(available+Gap)/shown-Gap);
                if(Pages>1)
                {
                    Done.x=Footer.center.x+15;
                    Done.width=Footer.width*.5f-15;
                }
            }

            internal Rect TabBox(int index)=>new Rect(tabX+(rail?0:index*(tabWidth+Gap)),
                tabY+(rail?index*(tabHeight+Gap):0),tabWidth,tabHeight);
            internal Rect GroupBox(int index)
            {
                float dx=(Body.width+Gap)/groupColumns;
                return new Rect(Body.x+index%groupColumns*dx,groupTop+index/groupColumns*(tap+Gap),dx-Gap,tap);
            }
            internal Rect PageBox(int side)=>new Rect(Footer.x+(side==0?0:Footer.width*.5f-15-tap),Footer.y,tap,tap);
            internal Rect RowBox(int index)
            {
                int slot=index-Page*PerPage;
                if(slot<0 || slot>=PerPage) return default;
                float dx=(Body.width+Gap)/Columns;
                return new Rect(Body.x+slot%Columns*dx,Body.y+slot/Columns*(rowHeight+Gap),dx-Gap,rowHeight);
            }
        }

        internal OptionsLayout touchOptions;

        string TabLabel(int i)=>i switch
        {
            0=>T("画面","DISPLAY"),1=>T("声音","SOUND"),2=>T("驾驶","PILOT"),
            3=>T("高级","ADVANCED"),_=>T("关于","ABOUT")
        };

        void TouchTab(Rect box,string label,bool active,Op command,int value,bool group=false)
        {
            bool hot=ui.ExactHot(box.x,box.y,box.width,box.height);
            var accent=group?Sky:Lime;
            var ink=active?accent:hot?Milk:group?A(Ice,205):Ice;
            if(!group && touchOptions.SideTabs)
            {
                if(active) ui.Rect(box.x+6,box.center.y-16,5,32,Lime,3);
                ui.Text(label,box.x+26,box.center.y,active?33:30,ink,En,0,.85f,box.width-39);
                if(value<4) ui.Rect(box.x+26,box.yMax+3,box.width-54,1,A(Ice,30));
            }
            else
            {
                float size=group?25:29;
                float length=ui.Text(label,box.center.x,box.center.y-3,size,ink,En,.5f,.6f,box.width-14);
                if(active)
                {
                    float width=Min(box.width-12,length+14);
                    ui.Rect(box.center.x-width*.5f,box.center.y+20,width,group?2.5f:3.5f,accent,2);
                }
            }
            if(ui.ExactClick(box.x,box.y,box.width,box.height)) Choose(command,value);
        }

        void OpenTouchSettings()
        {
            float height=Min(H-24,1_320);
            Modal("SYSTEM",T("设置","SETTINGS"),1_480,height);
            bool advanced=Tab==3,display=Tab==0 && android;
            int count=Tab==0?(android?3:Horizon.HdrActive?8:6):Tab==1?3:Tab==2?9:advanced?Categories[Group].Length:0;
            int index=advanced?System.Array.IndexOf(Categories[Group],(Effect)Row):Row;
            touchOptions.Arrange(new Rect(px,py,panelW,height),ui.TapSize,ui.Tablet,count,index,advanced,display);
            if(touchOptions.SideTabs)
                ui.Rect(touchOptions.Body.x-9,py+177,1,height-212,A(Ice,36));
            for(int i=0;i<5;i++) TouchTab(touchOptions.TabBox(i),TabLabel(i),i==Tab,i==4?Op.About:Op.Display,i);
        }

        // Large left/right halves adjust a value. A graphics label and its info symbol share one target.
        void TouchSelector(Rect box,int row,string label,string value,bool enabled,bool info,bool binary)
        {
            if(box.width<=0) return;
            bool hot=enabled && ui.ExactHot(box.x,box.y,box.width,box.height);
            float w=box.width,x=box.x,y=box.center.y;
            float controls=Clamp(w*.48f,Max(196,2*ui.TapSize),436);
            float split=box.xMax-controls;
            float title=x+(info?57:22);
            bool selected=Row==row && enabled;
            var ink=enabled?selected || hot?Milk:Ice:A(Soft,145);
            if(Tab!=1 || row==0) ui.Rect(x+15,box.yMax,w-31,1,A(Ice,hot?73:36));
            if(info)
            {
                var infoInk=hot?Sky:A(Ice,176);
                ui.Arc(x+30,y,14,1.6f,0,360,infoInk,20);
                ui.Text("i",x+30,y,21,infoInk,false,.5f);
                if(options.Pinned((Effect)row)) ui.Dot(x+43,y-13,5,Lime,12);
            }
            float font=ui.Tablet?27:31;
            ui.Text(label,title,y,font,ink,En,0,.25f,split-title-12);
            float half=controls*.5f;
            bool state=enabled && binary && (value==Toggle(true) || value==Toggle(false));
            if(state)
            {
                bool on=value==Toggle(true);
                ToggleKnob(box.xMax-34,y,on);
                ui.Text(value,split+(controls-73)*.5f,y,font,on?Sky:Ice,false,.5f,.35f,controls-94);
            }
            else
            {
                if(enabled)
                {
                    var arrow=hot?Lime:selected?Sky:A(Sky,183);
                    if(!binary) ui.Chevron(split+25,y,21,-1,arrow,3);
                    ui.Chevron(box.xMax-25,y,21,1,arrow,3);
                }
                float centre=split+half-(binary?12:0);
                ui.Text(value,centre,y,font,enabled?hot?Lime:selected?Sky:Milk:ink,En,.5f,.35f,controls-(enabled?binary?67:88:28));
            }
            if(Tab==1 && row>0)
            {
                float amount=(row==1?options.Music:options.Fx)*.1f;
                float filled=(w-48)*amount;
                ui.Rect(x+24,box.yMax-18,w-48,3,A(Ice,53));
                ui.Rect(x+24,box.yMax-18,filled,3,Sky);
                ui.Dot(x+24+filled,box.yMax-16.5f,7,selected?Lime:Milk);
            }
            if(!enabled || !ui.ExactClick(x,box.y,w,box.height)) return;
            Row=row;
            if(info && ui.Pointer.x<split) Choose(Op.Guide,row);
            else Choose(Op.Tune,(row+1)*(!binary && ui.Pointer.x>=split && ui.Pointer.x<split+half?-1:1));
        }

        void ToggleKnob(float end,float y,bool on)
        {
            var track=on?Sky:C(0x345574);
            ui.Rect(end-30,y-15,30,30,track);
            ui.Arc(end-30,y,15,15,90,270,track,12);
            ui.Arc(end,y,15,15,-90,90,track,12);
            ui.Dot(on?end:end-30,y,11,on?Ink:Milk,20);
        }

        void TouchSettingsFooter(string note)
        {
            var sheet=touchOptions;
            if(!string.IsNullOrEmpty(note)) TouchNote(note,sheet.Note);
            if(sheet.Pages>1)
            {
                for(int i=0;i<2;i++)
                {
                    var box=sheet.PageBox(i);
                    bool hot=ui.ExactHot(box.x,box.y,box.width,box.height);
                    ui.Chevron(box.center.x,box.center.y,28,i*2-1,hot?Lime:Sky,3);
                    if(ui.ExactClick(box.x,box.y,box.width,box.height))
                    {
                        int index=(sheet.Page+sheet.Pages+i*2-1)%sheet.Pages*sheet.PerPage;
                        Row=Tab==3?(int)Categories[Group][index]:index;
                    }
                }
                var a=sheet.PageBox(0);var b=sheet.PageBox(1);
                ui.Text((sheet.Page+1)+" / "+sheet.Pages,(a.xMax+b.x)*.5f,a.center.y,25,Milk,false,.5f,1,b.x-a.xMax-8);
            }
            var done=sheet.Done;
            var tint=ui.ExactHot(done.x,done.y,done.width,done.height)?Milk:Lime;
            float middle=sheet.SideTabs?done.x+75:done.center.x;
            ui.Text(T("完成","DONE"),middle-17,done.center.y,31,tint,En,.5f,1.2f,done.width-73);
            marks.Draw(Mark.Arrows,middle+50,done.center.y,29,tint);
            if(ui.ExactClick(done.x,done.y,done.width,done.height)) Choose(Op.Back);
        }

        void TouchAbout()
        {
            var box=touchOptions.Body;
            float x=box.x,w=box.width,y=box.y+Max(0,(box.height-575)*.3f),right=box.xMax;
            string platform=Application.platform switch {
                RuntimePlatform.WebGLPlayer=>"WEB",RuntimePlatform.OSXPlayer=>"macOS",RuntimePlatform.WindowsPlayer=>"Windows",
                RuntimePlatform.LinuxPlayer=>"Linux",RuntimePlatform.Android=>"Android",_=>"Unity Editor"
            };
            ui.Rect(x,y+148,w,1,A(Ice,42));
            marks.Flagship(x+21,y+42,59,Lime);
            ui.Text(T("破潮   /   TIDEBREAK","TIDEBREAK"),x+104,y+52,En?46:35,Milk,true,0,1,w*.64f-111);
            ui.Text(T("Gary_6Stones   ·   个人开发者","Gary_6Stones   ·   Solo developer"),x+104,y+103,24,Ice,false,0,.9f,w*.64f-111);
            ui.Text("v"+Net.Wire.Release,right-21,y+52,42,Lime,true,1,.7f,w*.32f);
            ui.Text(platform,right-21,y+103,24,Ice,false,1,.9f,w*.32f);
            ui.Text(T("联机版本核验","VERSION CHECK"),x,y+200,29,Milk,false,0,.55f,w*.6f);
            ui.Text(T("协议 ","PROTOCOL ")+Net.Wire.Version,right,y+200,24,Sky,false,1,.95f,w*.34f);
            ui.Text(android?T("参赛和观战时，各端游戏版本号须完全一致。","Racing and spectating require identical game versions."):
                T("参赛、观战和手机配对时，请使用相同版本。","Use the same version to race, watch or pair a phone."),
                x,y+257,26,Ice,false,0,.25f,w);
            ui.Rect(x,y+307,w,1,A(Ice,68));
            ui.Text(T("版本不同？","VERSIONS DIFFER?"),x,y+355,26,Sky,false,0,.25f,w);
            ui.Text(Preferences.Web?T("关闭旧标签页，重新打开对方分享的网址。","Close the old tab and open the new link."):
                T("请更新到同一版后再加入。","Update both devices to the same version before joining."),
                x,y+402,26,Milk,false,0,.25f,w);
        }

        public void Settings(Mode mode=Mode.Sprint)
        {
            if(Tab==3 && Reading) { Guide();return; }
            if(ui.TouchUI) OpenTouchSettings();
            else
            {
                Modal("SYSTEM",T("设置","SETTINGS"),826,734);
                float w=(panelW-120)/5;
                for(int i=0;i<5;i++)
                {
                    float x=px+43+i*(w+8);
                    string label=TabLabel(i);
                    bool active=i==Tab;
                    ui.Rect(x,py+169,w,49,active?Lime:ui.Hot(x,py+169,w,49)?Over:C(0x193954),6);
                    ui.Text(label,x+w*.5f+3,py+193,21,active?Ink:Milk,false,.5f,1.5f,w-12);
                    if(ui.Click(x,py+169,w,49)) Choose(i==4?Op.About:Op.Display,i);
                }
            }
            string line="";
            if(Tab==0 && android)
            {
                ToggleRow(0,T("画质预设","QUALITY"),Preset(options.Quality));
                string rate=options.Refresh==0?T("跟随屏幕","DISPLAY"):
                    (options.Automatic?T("自动 ","AUTO "):"")+options.FrameCap+" FPS";
                ToggleRow(1,T("帧率上限","FRAME LIMIT"),rate,options.Refresh>30);
                ToggleRow(2,T("性能面板","TELEMETRY"),options.Stats==0?Toggle(false):options.Stats==1?T("精简","COMPACT"):T("详细","DETAILED"));
                float x=ui.TouchUI?touchOptions.Body.x:px+44;
                float span=ui.TouchUI?touchOptions.Body.width:panelW-88;
                float top=ui.TouchUI?touchOptions.Note.y-118:py+435;
                if(!ui.TouchUI)
                {
                    ui.Fade(x,top,span,120,C(0x16415d),C(0x09243c));
                    ui.Rect(x,top,4,120,Sky);
                }
                ui.Text("Android   /   "+SystemInfo.graphicsDeviceType,x+21,top+31,ui.TouchUI?24:20,Sky,false,0,.55f,span-42);
                string hz=options.Refresh>0?"   /   "+options.Refresh+" Hz":"";
                ui.Text(Screen.width+" × "+Screen.height+hz,x+21,top+(ui.TouchUI?79:82),34,Milk,true,0,.8f,span-42);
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
                ToggleRow(4,ui.TouchUI?T("性能面板","TELEMETRY"):T("性能面板  /  F3","TELEMETRY  /  F3"),options.Stats==0?Toggle(false):options.Stats==1?T("精简","COMPACT"):T("详细","DETAILED"));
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
            else if(Tab==4 && ui.TouchUI) TouchAbout();
            else if(Tab==4) AboutPanel();
            else if(Tab==3) line=GraphicsPanel();
            else if(Tab==1)
            {
                ToggleRow(0,T("声音","SOUND"),Toggle(!options.Muted));
                ToggleRow(1,T("音乐音量","MUSIC"),options.Music*10+" %");
                ToggleRow(2,T("音效音量","EFFECTS"),options.Fx*10+" %");
                line=android || ui.TouchUI?T("主菜单右上角可切换声音。","Toggle sound at the top right of the main menu."):T("按 V 随时切换声音。","Press V to toggle sound.");
            }
            else
            {
                ToggleRow(0,T("语言","LANGUAGE"),En?"English":"中文");
                ToggleRow(1,android || ui.TouchUI?T("驾驶视角","CAMERA"):T("驾驶视角  /  C","CAMERA  /  C"),options.View switch {0=>T("追尾","CHASE"),1=>T("艇首","BOW"),2=>T("远景","WIDE"),_=>T("座舱","COCKPIT")});
                ToggleRow(2,T("减少镜头晃动","REDUCED MOTION"),Toggle(options.LessMotion));
                ToggleRow(3,T("入门提示","PILOT TIPS"),Toggle(options.Hint));
                ToggleRow(4,T("电脑对手","RIVAL SKILL"),Skill());
                ToggleRow(5,T("方位提示","BEARINGS"),options.Bearings switch
                {
                    BearingMode.All=>T("全部","ALL"), BearingMode.Off=>Toggle(false), _=>T("智能","SMART")
                });
                ToggleRow(6,T("海域特色","COURSE EVENTS"),Toggle(!options.ChallengesOff));
                bool canGhost=GhostRecords.Allowed(mode);
                ToggleRow(7,android || ui.TouchUI?T("幽灵艇","GHOST"):T("幽灵艇  /  G","GHOST  /  G"),canGhost?Toggle(options.ShowGhost(mode)):T("仅单人","SOLO ONLY"),canGhost);
                if(ui.TouchUI) ToggleRow(8,T("触控布局","TOUCH LAYOUT"),options.AutoGas?T("自动给油","AUTO GAS"):
                    options.ClassicDrive?T("经典滑杆","SLIDER"):T("手动按键","BUTTONS"));
                line=Row==8 && ui.TouchUI?(options.AutoGas?
                    T("左手横拖转向，右手刹车、冲刺或跳跃。松开刹车自动给油。","Drag left or right to steer. Release the brake for automatic throttle."):
                    options.ClassicDrive?
                    T("拖动画面转向，上划跳跃。右侧滑杆控制艇速。","Drag to steer and swipe up to jump. The slider controls speed."):
                    T("左手按箭头，右手按油门，可滑向冲刺、跳跃或制动。","Steer on the left. Slide from gas to boost, jump or brake.")):
                    Row==7?(!canGhost?T("剧情与联机不显示幽灵艇。","Ghosts are unavailable in story and LAN races."):
                    mode==Mode.TimeTrial?T("计时挑战单独保存影像。首次使用示范艇。","Time trials use separate ghosts. A demo leads the first run."):
                    T("单场与杯赛共用影像。没有个人影像时，跟随示范艇。","Quick races and cups share a ghost. A demo leads until you save a run.")):
                    Row==6?T("顺路收集海域印记，不影响成绩。联机由房主建房时决定。",
                    "Optional stamps do not affect results. The host sets the room rule at creation."):
                    Row==5?T("箭头指向艇的方位，距离为直线距离。智能模式合并同向提示。",
                    "Arrows show bearing and direct distance. Smart groups nearby directions."):
                    options.Class==Race.Master?T("大师会走内线、精准过门。下一场生效。","Master cuts inside and aims for the gate centre. Applies next race."):
                    T("对手难度从下一场单人比赛生效。","Rival skill takes effect in the next solo race.");
            }
            if(ui.TouchUI) { TouchSettingsFooter(line);return; }
            ui.Text(line,px+50,py+616,19,Soft,false,0,.2f,panelW-100);
            Button(px+43,py+648,panelW-100,56,T("完成","DONE"),Mark.Next,Op.Back,true);
        }

        string Skill()=>SkillName(options.Class);
        string SkillName(int level)=>level switch {
            0=>T("新秀","ROOKIE"), 2=>T("高手","EXPERT"),
            Race.Master=>T("大师","MASTER"), _=>T("标准","SPORT")
        };

        public void EventList()
        {
            Modal("RACE CONTROL",T("赛事选择","RACE TYPE"),ui.TouchUI?961:840,ui.TouchUI?844:748);
            for(int i=0;i<3;i++)
            {
                float x=px+44,y=py+177+i*107,w=panelW-94;
                bool selected=i==options.Event;
                if(ui.TouchUI)
                {
                    if(selected || ui.Hot(x,y,w,94)) ui.Fade(x,y,w,94,A(Sky,42),A(Sky,0));
                    if(selected) ui.Rect(x,y+10,5,74,Lime);
                    ui.Fade(x+14,y+97,w-17,2,A(Ice,66),A(Ice,9));
                    ui.Arc(x+w-31,y+47,17,2.6f,0,360,selected?Lime:A(Ice,133));
                    if(selected) ui.Dot(x+w-31,y+47,10,Lime);
                }
                else ui.Rect(x,y,w,94,selected?Lime:ui.Hot(x,y,w,94)?Over:C(0x14324d),8);
                var fg=selected?(ui.TouchUI?Lime:Ink):Milk;
                marks.Draw(i==0?Mark.Race:i==1?Mark.Cup:Mark.Replay,x+49,y+47,40,fg);
                string title=i==0?T("单场竞速","QUICK RACE"):i==1?T("三站杯赛","TOUR CUP"):T("计时挑战","TIME TRIAL");
                string desc=i==0?T("两圈决胜，和五艘艇同场争先。","Two laps with five rivals."):i==1?
                    CupName(options.Course)+T("，从当前海域出发，三站累计积分。","   /   Three races starting here."):
                    T("独自出发，刷新两圈最快时间。","Set your fastest two-lap time without rivals.");
                ui.Text(title,x+95,y+29,ui.TouchUI?29:En?30:24,fg,En,0,1.12f);
                ui.Text(desc,x+95,y+66,ui.TouchUI?24:20,selected && !ui.TouchUI?Ink:Ice,false,0,.4f,w-(ui.TouchUI?176:134));
                if(ui.Click(x,y,w,94)) Choose(Op.Pick,i);
            }
            if(options.Event!=2)
            {
                float y=py+(ui.TouchUI?548:536);
                ui.Text(T("电脑对手","RIVAL SKILL"),px+48,y,ui.TouchUI?26:21,Milk);
                float mid=px+panelW-(ui.TouchUI?219:168);
                ui.Text(Skill(),mid,y,ui.TouchUI?26:21,Lime,false,.5f);
                for(int k=-1;k<=1;k+=2)
                {
                    float x=mid+k*(ui.TouchUI?122:90);
                    if(ui.TouchUI) ui.Arc(x,y,TouchRow*.43f,2,0,360,A(Ice,90),32);
                    ui.Chevron(x,y,ui.TouchUI?26:18,k,Milk);
                    float size=ui.TouchUI?ui.TapSize:56,high=ui.TouchUI?ui.TapSize:50;
                    if(ui.Click(x-size*.5f,y-high*.5f,size,high)) Choose(Op.Difficulty,k);
                }
            }
            GhostSwitch(px+44,py+(ui.TouchUI?609:579),panelW-94,options.Event==2?Mode.TimeTrial:options.Event==1?Mode.Cup:Mode.Sprint);
            Button(px+43,py+(ui.TouchUI?718:654),panelW-100,ui.TouchUI?TouchRow:61,T("确认赛事","CONFIRM"),Mark.Next,Op.Back,true);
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
            if(ui.TouchUI) { TouchGarage();return; }
            ui.ScreenFade(0,0,W*.61f,H,C(0x03182e,231),C(0x03182e,0));
            ui.ScreenFade(0,H*.67f,W,H*.33f,C(0x03182e,0),C(0x03182e,226),true);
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
