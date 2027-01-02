using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal enum Page { Home, Race, Pause, Finish, Setting, Manual, Event, Hangar, Story, Listening, Finale, Lan, Lobby, Exit, Replay, Atlas, Phone, Spectate }
    internal enum LanRole { Choose, Host, Join, Mobile, Watch }
    internal enum Op
    {
        None, Back, Home, Resume, Retry, Next, Start, PreviousCourse, NextCourse,
        Settings, About, Manual, Hangar, Event, Story, Local, Mute, Expand, Close, Quit,
        Quick, Cup, Trial, Difficulty, SkinPrev, SkinNext, Pick, PlayStory, Reply, LeaveBlank, ReplayStory,
        General, Audio, Display, Tune, HostDuel, HostRelay, Join, Copy, BeginRoom, Leave, LanPrev, LanNext,
        LanHost, LanJoin, RefreshRooms, RoomPage, PickRoom, Visibility,
        Pause, Camera, Assist, Confirm, Watch, Freeze, Seek, Cut, Atlas, SelectCourse, Inspect, Ghost,
        ToggleBot, MoveSeat, FillBots, ClearBots, BotSkill, EditCrews, Guide, Browse, CopyMetal, Mobile, ShareMobile,
        AllowMobile, DropMobile, PreviewMobile, MobileSlot, SaveMobile, LoadMobile,
        MobileQuality, MobileView, MobileMute, PhoneLink, PhonePair, PhoneEnd,
        Spectate, WatchOpen, WatchStart, WatchStop, WatchConnect, WatchView, WatchPilot, WatchLead, WatchCrew, EditInvite,
        EditName, TypeName, ClearName, SaveName
    }

    /// <summary>The deck draws from snapshots and posts one intent. Scene changes are owned by Regatta.</summary>
    internal sealed partial class Deck : IDisposable
    {
        readonly Canvas2D ui;
        Horizon oceanView;
        internal void Bind(Horizon ocean) { oceanView=ocean; ocean.Bind(ui); }
        readonly Preferences options;
        readonly bool android;
        readonly Marks marks;
        public Op Command {get;private set;}
        public int Value {get;private set;}
        public int Tab, Row, ChartFocus, Detail;
        internal int LanFocus;
        public float W=>ui.W;
        internal bool TouchSettings=>ui.TouchUI;
        public bool IsCompact=>W<1_490 || Tall;
        public float H=>ui.H;
        float M=>ui.Mid;
        float Pad=>ui.Pad;
        bool En=>options.Language==1;
        bool Tall=>ui.Tall;
        internal string T(string zh,string en)=>En?en:zh;
        static string Index(int v)=>v.ToString("00");
        static readonly Color32 Panel=C(0x071d32,225),Over=C(0x174568,246);

        public Deck(Transform owner,Preferences settings) : this(new Canvas2D(owner),settings) {}
        internal Deck(Canvas2D canvas,Preferences settings,bool? android=null)
        {
            ui=canvas; marks=new Marks(ui); options=settings; this.android=android??Regatta.Android;
        }
        public void Begin(Vector2 pointer,bool primary,bool touch=false)
        {
            ui.SetTouchLayout(touch,touch && TouchMetrics.Tablet);
            ui.Begin(Screen.width,Screen.height,pointer,primary,TouchMetrics.SafeArea);
            Command=Op.None; Value=0; panelW=0;
        }
        public void End()=>ui.End();
        public void Dispose()=>ui.Dispose();
        public void Choose(Op command,int value=0)
        {
            if(Command!=Op.None) return;
            Command=command; Value=value;
        }

        void IconButton(float x,float y,Mark icon,Op op,float size=52)
        {
            float r=size*.5f;
            bool hot=ui.Hot(x-r,y-r,size,size);
            ui.Dot(x,y,r,hot?Lime:C(0x041e37,159),36);
            ui.Arc(x,y,r,1,0,360,C(0xe4ffff,76),36);
            marks.Draw(icon,x,y,size*.53f,hot?Ink:Milk);
            if(ui.Click(x-r,y-r,size,size)) Choose(op);
        }

        void Button(float x,float y,float w,float h,string label,Mark symbol,Op op,bool primary=false,int value=0)
        {
            bool hot=ui.Hot(x,y,w,h);
            if(ui.TouchUI)
            {
                TouchAction(x,y,w,h,label,symbol,primary,hot);
                if(ui.Click(x,y,w,h)) Choose(op,value);
                return;
            }
            float rise=hot?2:0, slope=h*.182f;
            Color32 bg=primary?(hot?Milk:Lime):(hot?Over:Panel),fg=primary?Ink:Milk;
            ui.Rect(x,y+4,w,h,C(0x031126,57),slope);
            ui.Rect(x,y-rise,w,h,bg,slope);
            if(!primary) ui.Rect(x+slope,y-rise,w,1.5f,hot?Lime:C(0xffffff,64));
            float icon=Min(h*.46f,38);
            if(primary)
            {
                marks.Draw(symbol,x+slope*.5f+42,y+h*.5f-rise,icon,fg);
                ui.Text(label,x+82,y+h*.49f-rise,En?38:30,fg,En,0,En?.6f:3,w-159,.05f);
                marks.Draw(Mark.Arrows,x+w-31,y+h*.5f-rise,32,fg);
            }
            else
            {
                float size=En?26:22;
                float width=Min(ui.Measure(label,size,En,1),w-icon-48);
                float start=x+(w+slope-icon-width-13)*.5f;
                marks.Draw(symbol,start+icon*.5f,y+h*.5f-rise,icon,fg);
                ui.Text(label,start+icon+13,y+h*.5f-rise,size,fg,En,0,1,width);
            }
            if(ui.Click(x,y,w,h)) Choose(op,value);
        }

        void LabelButton(float x,float y,string label,Mark symbol,Op op,float width)
        {
            bool hot=ui.Hot(x-14,y-25,width,50);
            var tint=hot?Lime:Milk;
            marks.Draw(symbol,x+10,y,26,tint);
            ui.Text(label,x+36,y,En?23:20,tint,En,0,.85f,width-50);
            if(ui.Click(x-14,y-25,width,50)) Choose(op);
        }

        void Emblem(float x,float y)
        {
            marks.Flagship(x,y-19,37,Lime);
            ui.Text("破潮",x+61,y-1,34,Milk,false,0,3,0,.18f);
            ui.Rect(x+153,y-12,1.4f,24,C(0xedffff,117));
            ui.Text("HYDRO RACING",x+173,y,20,Milk,true,0,2.55f);
        }

        /// <summary>Paint the wordmark in two lines, with the race stripe cut to match the type's rake.</summary>
        void Title(float x,float y,float width)
        {
            float size=width/ui.Measure("BREAK",200,true,-5)*200;
            float kerning=-size*.025f;
            float titleWidth=ui.Measure("TIDE",size,true,kerning);
            float line=size*.748f;
            void Word(string s,float u,float v)
            {
                ui.Text(s,u+1,v+6,size,C(0x001539,103),true,0,kerning,0,.085f);
                ui.Text(s,u,v,size,Milk,true,0,kerning,0,.085f);
            }
            Word("TIDE",x+line*.229f,y);
            Word("BREAK",x,y+line);
            float a=x+line*.229f+titleWidth+size*.025f;
            float end=x+width+line*.165f;
            float unit=(end-a)/3;
            for(int i=0;i<3;i++) ui.Rect(a+unit*i,y-line*.438f,unit*.77f,line*.877f,Lime,line*.204f);
        }

        public void Home(Course track,float time,string best,PhonePeer phone=null)
        {
            if(ui.TouchUI) { TouchHome(track,best,phone);return; }
            ui.ScreenFade(0,0,W*.65f,H,C(0x001733,209),C(0x001733,0));
            ui.ScreenFade(0,0,W,H*.24f,C(0x03152f,54),C(0x03152f,0),true);
            ui.ScreenFade(0,H*.63f,W,H*.37f,C(0x01172a,0),C(0x01172a,190),true);
            if(!Tall) Emblem(Pad,62);
            else marks.Flagship(Pad,39,42,Lime);
            float topY=62;
            int icons=android?3:Application.platform==RuntimePlatform.WebGLPlayer?4:5;
            for(int i=0;i<icons;i++)
            {
                int j=icons-1-i;
                var icon=j switch {0=>options.Muted?Mark.Mute:Mark.Horn,1=>Mark.Help,2=>Mark.Settings,3=>Mark.Expand,_=>Mark.Close};
                var action=j switch {0=>Op.Mute,1=>Op.Manual,2=>Op.Settings,3=>Op.Expand,_=>Op.Close};
                IconButton(W-Pad-24-65*i,topY,icon,action);
            }
            float width=Tall?Min(430,W*.59f):Min(W*.319f,512);
            float x=Pad, y=Tall?H*.19f:H*.267f;
            Title(x-6,y,width);
            float cta=Tall ? H-(phone!=null?475:406) : H*.602f;
            float block=Tall ? W-2*Pad : Min(458,W*.315f);
            Button(x,cta,block,76,T("开始竞速","START RACE"),Mark.Race,Op.Start,true);
            float half=(block-15)*.5f;
            Button(x,cta+91,half,61,T("故事航线","STORY"),Mark.Book,Op.Story);
            Button(x+half+15,cta+91,half,61,T("局域网","LAN PLAY"),Mark.Crew,Op.Local);
            if(phone!=null)
            {
                float h=Tall?40:54;
                bool linked=phone.Linked;
                string title=phone.Sharing?T("电脑预览中","PC PREVIEW LIVE"):linked?T("已连接电脑","PC CONNECTED"):T("连接电脑","CONNECT TO PC");
                Button(x,cta+164,block,h,title,Mark.Pin,Op.PhoneLink);
            }
            string mode=options.Event switch {1=>CupName(options.Course),2=>T("计时挑战","TIME TRIAL"),_=>T("单场竞速","QUICK RACE")};
            float navY=Tall ? H-202 : H-73;
            LabelButton(x+4,navY,mode,Mark.Cup,Op.Event,En?188:162);
            ui.Rect(x+(En?183:154),navY-10,1.45f,20,C(0xedffff,133));
            LabelButton(x+(En?216:184),navY,T("机库","HANGAR"),Mark.Wing,Op.Hangar,152);
            // Use the footer on landscape and the spare end of the navigation row in portrait.
            float badgeX=Tall?W-Pad-111:x,badgeY=Tall?navY:H-26;
            bool info=ui.Hot(badgeX-5,badgeY-21,121,42);
            ui.Rect(badgeX,badgeY-14,108,28,C(0x03182d,info?220:125),3);
            ui.Rect(badgeX,badgeY-9,2,18,info?Lime:Sky);
            ui.Text("v"+Net.Wire.Release,badgeX+55,badgeY,18,info?Lime:Ice,false,.5f,1.3f,92);
            if(ui.Click(badgeX-5,badgeY-21,121,42)) Choose(Op.About);
            float right=W-Pad, cy=Tall?H-84:H-85;
            float baseX=Tall?Pad:Max(W-Pad-437,W*.55f);
            if(Tall) ui.Rect(Pad,H-161,W-Pad*2,1,C(0xf5ffff,109));
            float size=Tall?111:105;
            float card=right-baseX-116;
            bool over=ui.Hot(baseX-8,cy-57,card+8,114);
            if(over) ui.Rect(baseX-8,cy-57,card+8,114,A(Over,170),6);
            if(ui.Click(baseX-8,cy-57,card+8,114)) Choose(Op.Atlas);
            RouteMap(track,null,baseX+size*.5f,cy,size,over?Lime:Milk);
            string total=Index(track.Id+1)+" / "+Index(CourseSpec.Count);
            ui.Text(total+"     "+T("赛道一览","COURSES"),baseX+size+24,cy-30,17,Lime,false,0,1.1f,card-size-25);
            ui.Text(T(track.Spec.Chinese,track.Spec.English.ToUpperInvariant()),baseX+size+23,cy+2,En?36:30,Milk,En,0,1.38f,right-baseX-size-150,.036f);
            string lap=$"{track.Length*.001f:F2} KM";
            string sub=string.IsNullOrEmpty(best)?lap+"   /   "+T("2 圈","2 LAPS"):lap+"   /   "+best;
            ui.Text(sub,baseX+size+25,cy+37,17,Ice,false,0,1.28f,card-size-25);
            for(int i=0;i<2;i++)
            {
                float u=right-82+i*58;
                bool hot=ui.Hot(u-27,cy-31,54,62);
                ui.Dot(u,cy,24,hot?Lime:C(0x061932,147),32);
                ui.Arc(u,cy,24,1.27f,0,360,hot?Lime:A(Milk,144),36);
                ui.Chevron(u,cy,16,i==0?-1:1,hot?Ink:Milk,3);
                if(ui.Click(u-27,cy-31,54,62)) Choose(i==0?Op.PreviousCourse:Op.NextCourse);
            }
        }

        /// <summary>Normalize the measured trajectory, preserving aspect and the exact player position.</summary>
        void RouteMap(Course track,Race race,float x,float y,float size,Color32 color)
        {
            var min=track.Path[0]; var max=min;
            for(int i=0;i<track.Length;i+=23)
            {
                min=Vector3.Min(min,track.Path[i]);max=Vector3.Max(max,track.Path[i]);
            }
            float k=size/Max(max.x-min.x,max.z-min.z);
            var center=(min+max)*.5f;
            Vector2 Pos(Vector3 v)=>P(x+(v.x-center.x)*k,y-(v.z-center.z)*k);
            int samples=Max(race==null?70:105,track.Length/72);
            var start=Pos(track.Path[0]);
            void Trace(float width,Color32 ink)
            {
                var prev=start;
                for(int i=1;i<=samples;i++)
                {
                    var p=Pos(track.Path[i*track.Length/samples%track.Length]);
                    var over=(p-prev).normalized*.6f;
                    ui.Line(prev-over,p+over,width,ink);
                    prev=p;
                }
            }
            // The raised mobile route often crosses white sky or fog.
            if(race!=null && ui.TouchUI) Trace(7.5f,A(Ink,183));
            Trace(race==null?3.7f:4.4f,color);
            if(race==null)
            {
                ui.Dot(start.x,start.y,7,Ink);ui.Dot(start.x,start.y,4.6f,Lime);
                return;
            }
            foreach(var pilot in race.Pilots)
            {
                if(pilot==race.Me) continue;
                var pos=Pos(track.Frame(pilot.S).Pos);
                ui.Dot(pos.x,pos.y,5.5f,Ink);ui.Dot(pos.x,pos.y,4,race.IsAlly(pilot.Id)?Sky:Milk);
            }
            var current=track.Frame(race.Me.S);
            var here=Pos(current.Pos);
            var arrow=P(current.Forward.x,-current.Forward.z);
            var side=P(arrow.y,-arrow.x);
            ui.Dot(here.x,here.y,11,Ink);
            ui.Tri(here+arrow*10,here-arrow*6+side*6.5f,here-arrow*6-side*6.5f,Lime);
        }
    }
}
