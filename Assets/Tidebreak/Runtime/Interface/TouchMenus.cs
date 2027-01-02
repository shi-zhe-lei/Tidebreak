using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        float TouchRow=>ui.Tablet?70:84;
        float TouchIcon=>ui.Tablet?64:82;

        // A single filled race action, with the cut of the logo carried through its trailing edge.
        void TouchAction(float x,float y,float w,float h,string label,Mark symbol,bool primary,bool hot)
        {
            float mid=y+h*.5f;
            if(primary)
            {
                float rake=Min(16,h*.2f),split=w>=320?28:0;
                bool big=symbol==Mark.Race && w>=360;
                Color32 face=hot?Milk:Lime;
                ui.Rect(x,y+6,w-split,h,C(0x021429,83),rake);
                ui.Rect(x,y,w-split,h,face,rake);
                if(split>0)
                {
                    ui.Rect(x+w-21,y,11,h,face,rake);
                    ui.Rect(x+w-4,y,5,h,A(face,185),rake);
                }
                float start=big?104:w<250?64:80;
                float end=w>=320?113:15;
                marks.Draw(symbol,x+(big?57:start*.56f),mid,Min(h*.57f,big?55:39),Ink);
                ui.Text(label,x+start,mid,big?(En?53:42):(En?39:32),Ink,En,0,En?.95f:3,w-start-end,.07f);
                if(split>0) marks.Draw(Mark.Arrows,x+w-65,mid,big?47:35,Ink);
                return;
            }

            // Secondary commands read as an icon and a verb. No independent tile behind each command.
            bool wide=w>=416;
            float icon=Min(42,h*.49f),size=Min(h*.45f,En?34:29);
            float fit=w-icon-(wide?106:38);
            var color=hot?Lime:Milk;
            float startX=wide?x+19:x+(w-icon-Min(fit,ui.Measure(label,size,En,.9f))-15)*.5f;
            if(hot) ui.Fade(x,y,w,h,A(Sky,39),A(Sky,0));
            marks.Draw(symbol,startX+icon*.5f,mid,icon,hot?Lime:Sky);
            ui.Text(label,startX+icon+15,mid,size,color,En,0,.9f,fit);
            if(wide) ui.Chevron(x+w-25,mid,21,1,A(Ice,164),3);
            ui.Fade(x+5,y+h-2,w-10,Max(1/ui.Scale,1.8f),A(Ice,69),A(Ice,16));
        }

        void HomeLink(float x,float y,float width,string name,Mark icon,Op op)
        {
            float row=TouchRow,mid=y+row*.5f;
            bool hot=ui.Hot(x,y,width,row);
            if(hot) ui.Fade(x,y,width,row,A(Sky,53),A(Sky,0));
            var ink=hot?Lime:Milk;
            float size=En?38:32;
            marks.Draw(icon,x+31,mid+2,41,A(Ink,183));
            marks.Draw(icon,x+31,mid,41,hot?Lime:Sky);
            ui.Text(name,x+70,mid+3,size,A(Ink,198),En,0,1.3f,width-76,.045f);
            ui.Text(name,x+70,mid,size,ink,En,0,1.3f,width-76,.045f);
            if(ui.Click(x,y,width,row)) Choose(op);
        }

        void TouchDialog(float height,string tag,string title,float reserve)
        {
            // A soft wash over the scenery, a single dark reading surface and an open title band.
            ui.Backdrop(C(0x001021,150),C(0x01172b,87));
            ui.Fade(px,py,panelW,height,C(0x061a30,252),C(0x05182a,248));
            ui.Fade(px,py,panelW,height*.44f,C(0x0d7186,79),C(0x0d7186,0),true);
            ui.Fade(px,py,panelW,2,A(Sky,152),A(Sky,13));
            float x=px+44;
            for(int i=0;i<3;i++) ui.Rect(x+i*11,py+35,6,17,A(Lime,255-53*i),5);
            ui.Text(tag,x+46,py+43,21,Sky,false,0,2.9f,panelW-224-reserve);
            ui.Text(title,x-4,py+99,En?59:45,Milk,En,0,1.5f,panelW-165-reserve,.095f);
            IconButton(px+panelW-63,py+68,Mark.Close,Op.Back,TouchIcon);
            ui.Fade(x,py+150,panelW-88,1.6f,A(Sky,120),A(Ice,41));
        }

        /// <summary>Keep the boat visible between two thumb zones, even on a 4:3 screen.</summary>
        void TouchHome(Course track,string best,PhonePeer phone)
        {
            ui.ScreenFade(0,0,W*(Tall?1:.57f),H,C(0x02162e,217),C(0x02162e,0));
            ui.ScreenFade(0,0,W,168,C(0x03152f,156),C(0x03152f,0),true);
            ui.ScreenFade(0,H*.54f,W,H*.46f,C(0x01172a,0),C(0x01172a,245),true);
            ui.ScreenFade(0,H-221,W,221,C(0x051b37,0),C(0x021429,123),true);
            float tap=ui.TapSize,step=tap+10,top=70;
            int count=android?3:Application.platform==RuntimePlatform.WebGLPlayer?4:5;
            float first=W-Pad-tap*.5f-step*(count-1);
            for(int j=0;j<count;j++)
            {
                var icon=j switch {0=>options.Muted?Mark.Mute:Mark.Horn,1=>Mark.Help,2=>Mark.Settings,3=>Mark.Expand,_=>Mark.Close};
                var action=j switch {0=>Op.Mute,1=>Op.Manual,2=>Op.Settings,3=>Op.Expand,_=>Op.Close};
                IconButton(first+step*j,top,icon,action,TouchIcon);
            }
            bool compact=first-Pad-(phone!=null?285:0)<505;
            if(compact) marks.Flagship(Pad,top-20,40,Lime);
            else Emblem(Pad,top);
            float badge=Pad+(compact?68:345);
            if(first-tap*.5f-badge>130)
            {
                bool info=ui.Hot(badge-6,top-tap*.5f,130,tap);
                ui.Rect(badge,top-12,2,24,A(Ice,149),4);
                ui.Text("v"+Net.Wire.Release,badge+61,top,22,info?Lime:Ice,false,.5f,1.3f,99);
                if(ui.Click(badge-6,top-tap*.5f,130,tap)) Choose(Op.About);
            }

            float block=Tall?W-2*Pad-16:Min(ui.Tablet?501:568,W*.416f);
            float row=TouchRow,lead=ui.Tablet?90:102,half=(block-30)*.5f;
            float cta=H-(Tall?201:47)-lead-2*(row+18);
            bool below=phone!=null && Tall;
            if(below) cta-=row+18;
            float titleWidth=Min(Min(block*.96f,482),(cta-152)*1.33f);
            Title(Pad-6,155+titleWidth*.18f+Max(0,cta-168-titleWidth*.71f)*.36f,titleWidth);
            Button(Pad,cta,block,lead,T("开始竞速","START RACE"),Mark.Race,Op.Start,true);
            float y=cta+lead+18;
            HomeLink(Pad,y,half,T("故事航线","STORY"),Mark.Book,Op.Story);
            HomeLink(Pad+half+30,y,half,T("局域网","LAN PLAY"),Mark.Crew,Op.Local);
            ui.Fade(Pad,y+row+8,block,Max(1/ui.Scale,1.8f),A(Ice,107),A(Ice,4));
            y+=row+18;
            string mode=options.Event switch {1=>CupName(options.Course),2=>T("计时挑战","TIME TRIAL"),_=>T("单场竞速","QUICK RACE")};
            HomeLink(Pad,y,half,mode,Mark.Cup,Op.Event);
            HomeLink(Pad+half+30,y,half,T("机库","HANGAR"),Mark.Wing,Op.Hangar);
            if(phone!=null)
            {
                string title=phone.Sharing?T("电脑预览中","PC PREVIEW LIVE"):phone.Linked?T("已连接电脑","PC CONNECTED"):T("连接电脑","CONNECT TO PC");
                Button(below?Pad:first-tap*.5f-304,below?y+row+18:top-row*.5f,below?block:266,row,title,Mark.Pin,Op.PhoneLink);
            }
            float end=W-Pad,card=Tall?Pad:Max(Pad+block+44,end-(ui.Tablet?541:625));
            TouchCourse(track,best,card,H-(Tall?98:111),end-card);
        }

        /// <summary>The chart and each course arrow have separate bounds, with no shared pixels.</summary>
        void TouchCourse(Course track,string best,float x,float y,float width)
        {
            float step=ui.TapSize+7,card=width-2*step,route=Min(91,card*.28f);
            bool hot=ui.ExactHot(x,y-65,card,130);
            if(hot) ui.Fade(x,y-65,card,130,A(Sky,51),A(Sky,0));
            if(ui.ExactClick(x,y-65,card,130)) Choose(Op.Atlas);
            RouteMap(track,null,x+route*.5f+16,y-4,route,hot?Lime:Milk);
            float tick=route/CourseSpec.Count;
            for(int k=0;k<CourseSpec.Count;k++) ui.Rect(x+16+k*tick,y+56,tick-3,5,k==track.Id?Lime:A(Ice,105),2);
            float u=x+route+37,fit=card-route-51;
            ui.Text(Index(track.Id+1)+" / "+Index(CourseSpec.Count)+"   "+T("赛道一览","COURSES"),u,y-45,23,Lime,false,0,.75f,fit);
            ui.Text(T(track.Spec.Chinese,track.Spec.English.ToUpperInvariant()),u,y-2,En?44:36,Milk,En,0,1,fit,.04f);
            string lap=$"{track.Length*.001f:F2} KM";
            ui.Text(lap+"  /  "+(string.IsNullOrEmpty(best)?T("2 圈","2 LAPS"):best),u,y+43,23,Ice,false,0,.5f,fit);
            for(int i=0;i<2;i++)
            {
                float left=x+card+step*i,cx=left+step*.5f;
                bool over=ui.ExactHot(left+2,y-60,step-4,120);
                if(over) ui.Dot(cx,y,TouchIcon*.48f,Lime,36);
                ui.Chevron(cx,y,33,i==0?-1:1,over?Ink:Milk,5);
                if(i==0) ui.Rect(left+step-2,y-21,2,42,A(Ice,105),7);
                if(ui.ExactClick(left+2,y-60,step-4,120)) Choose(i==0?Op.PreviousCourse:Op.NextCourse);
            }
        }

        void TouchPause(bool connected,RegattaRun game,bool ghost,bool share,bool streaming)
        {
            float row=TouchRow,step=row+17;
            int n=3+(connected?0:1)+(ghost?1:0)+(share?1:0);
            Modal("PIT  /  07",connected?T("比赛继续中","RACE IS LIVE"):T("已暂停","PAUSED"),680,210+n*step);
            float x=px+44,w=panelW-105,y=py+174;
            Button(x,y,w,row+12,T("继续驾驶","RESUME"),Mark.Resume,Op.Resume,true);
            y+=step+12;
            if(!connected) { Button(x,y,w,row,T("重新开始","RESTART"),Mark.Replay,Op.Retry);y+=step; }
            Button(x,y,w,row,T("设置","SETTINGS"),Mark.Settings,Op.Settings);y+=step;
            if(ghost) { GhostSwitch(x,y,w,game.Race.Mode,game);y+=step; }
            if(share) { Button(x,y,w,row,WatchLabel(streaming),Mark.Pin,Op.WatchOpen);y+=step; }
            Button(x,y,w,row,connected?T("离开房间","LEAVE ROOM"):T("返回主菜单","MAIN MENU"),Mark.Home,connected?Op.Leave:Op.Home);
        }

        // Larger targets below the preview leave the entire centre free for one-finger orbit.
        float ColourLine=>H-(Tall?TouchRow+66:42)-TouchRow;
        bool rotating;
        internal float HangarTurn(float delta,bool held)
        {
            if(!ui.TouchUI) return delta;
            if(ui.Pressed) rotating=ui.Pointer.y<ColourLine-TouchRow-25 &&
                (ui.Pointer.y>128 || ui.Pointer.x<W-Pad-110);
            return rotating && held?delta/ui.Scale*.65f:0;
        }

        void TouchGarage()
        {
            var l=Livery.All[options.Skin];
            ui.ScreenFade(0,0,W*.58f,H,C(0x03182e,212),C(0x03182e,0));
            ui.ScreenFade(0,ColourLine-296,W,H-ColourLine+296,C(0x03182e,0),C(0x03182e,249),true);
            IconButton(W-Pad-ui.TapSize*.5f,70,Mark.Close,Op.Back,TouchIcon);
            ui.Text(T("机库    /    涂装","HANGAR    /    LIVERY"),Pad,70,26,Lime,false,0,2);
            ui.Text(Index(l.Number),Pad-6,215,222,Milk,true,0,-7,hullDigits:true);
            ui.Text(T(l.Chinese,l.English),Pad,354,56,Milk,En,0,2,430,.1f);
            if(!En) ui.Text(l.English,Pad+2,406,24,Ice,true,0,3);
            float width=Min(W-2*Pad,ui.Tablet?562:676),step=width/6,row=TouchRow,y=ColourLine;
            float tabs=width/4;
            for(int i=0;i<4;i++)
            {
                float u=Pad+i*tabs,v=y-row-26;
                bool active=Detail==i;
                string name=i switch {1=>T("座舱","CANOPY"),2=>T("翼面","WINGS"),3=>T("推进器","JETS"),_=>T("全艇","HULL")};
                bool bright=active || ui.Hot(u,v,tabs-6,row);
                if(active) ui.Fade(u+4,v,tabs-19,row,A(Lime,0),A(Lime,43),true);
                ui.Rect(u+4,v+row-6,tabs-19,active?5:2,bright?Lime:A(Ice,91),2);
                ui.Text(name,u+tabs*.5f-4,v+row*.5f,En?34:29,bright?Lime:Milk,En,.5f,.7f,tabs-22);
                if(ui.Click(u,v,tabs-6,row)) Choose(Op.Inspect,i);
            }
            for(int i=0;i<6;i++)
            {
                float u=Pad+i*step+5,w=step-31;
                if(i==options.Skin) ui.Rect(u-6,y-6,w+12,row+12,Milk,14);
                ui.Rect(u,y,w,row,C(Livery.All[i].Body),14);
                ui.Rect(u+w*.43f,y,w*.23f,row,C(Livery.All[i].Trim),14);
                if(i==options.Skin)
                {
                    ui.Dot(u+w-1,y+15,13,Ink,24);
                    ui.Line(P(u+w-8,y+15),P(u+w-3,y+20),3,Lime);
                    ui.Line(P(u+w-3,y+20),P(u+w+6,y+10),3,Lime);
                }
                if(ui.Click(u-6,y-7,step-2,row+14)) Choose(Op.Pick,i);
            }
            float equip=Tall?W-2*Pad-16:Min(403,W-2*Pad-width-48);
            float x=Tall?Pad:W-Pad-equip-16;
            ui.Text(T("拖动旋转   /   所有涂装性能相同","DRAG TO ROTATE   /   EQUAL PERFORMANCE"),
                Tall?Pad:x,Tall?y-row-62:y-row*.5f-26,24,Milk,false,0,.5f,Tall?width:equip);
            Button(x,Tall?H-row-39:y-6,equip,row+6,T("使用涂装","EQUIP"),Mark.Wing,Op.Back,true);
        }
    }
}
