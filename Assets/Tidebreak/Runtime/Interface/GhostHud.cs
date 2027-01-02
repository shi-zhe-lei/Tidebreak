using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        // Echo the translucent hull with a pair of separated wake lines.
        static void GhostIcon(Canvas2D ui,float x,float y,Color32 c)
        {
            ui.Tri(P(x-7,y-8),P(x+12,y),P(x-7,y+8),c);
            ui.Tri(P(x-8,y-6),P(x-1,y),P(x-8,y+6),Ink);
            ui.Line(P(x-13,y-3),P(x-8,y-3),1.8f,A(c,170));
            ui.Line(P(x-15,y+3),P(x-8,y+3),1.8f,A(c,170));
        }

        void GhostSwitch(float x,float y,float w,Mode mode,RegattaRun game=null)
        {
            bool enabled=options.ShowGhost(mode);
            float height=ui.TouchUI?(ui.Tablet?70:84):56,centre=y+height*.5f;
            bool hot=ui.Hot(x,y,w,height);
            bool stacked=ui.TouchUI && w<575 && enabled && game?.Ghost!=null;
            var ink=enabled?Sky:Ice;
            if(ui.TouchUI)
            {
                if(hot) ui.Fade(x,y,w,height,A(Sky,38),A(Sky,0));
                ui.Fade(x+5,y+height-2,w-10,Max(1/ui.Scale,1.8f),A(Ice,69),A(Ice,8));
            }
            else ui.Rect(x,y,w,height,hot?Over:C(0x11314a),6);
            GhostIcon(ui,x+31,centre,ink);
            ui.Text(ui.TouchUI || android?T("幽灵艇","GHOST"):T("幽灵艇  /  G","GHOST  /  G"),
                x+56,centre-(stacked?14:0),ui.TouchUI?25:21,Milk,false,0,.65f,135);
            if(enabled && game?.Ghost!=null)
            {
                string whose=game.DemoGhost?T("示范","DEMO"):T("个人","YOURS");
                ui.Text(whose+"  "+Timecode(game.Ghost.Finish),x+(stacked?56:209),centre+(stacked?15:0),
                    ui.TouchUI?21:18,Ice,false,0,.4f,w-(stacked?222:373));
            }
            else if(w>520)
            {
                string tip=mode==Mode.TimeTrial?T("计时影像独立保存","Separate trial ghost"):
                    T("单场与杯赛共用影像","Shared by quick races and cups");
                ui.Text(tip,x+211,centre,ui.TouchUI?21:18,Ice,false,0,.35f,w-372);
            }
            if(ui.TouchUI)
            {
                ui.Text(Toggle(enabled),x+w-102,centre,24,enabled?Sky:Ice,false,1);
                ToggleKnob(x+w-34,centre,enabled);
            }
            else
            {
                ui.Text(Toggle(enabled),x+w-87,centre,20,ink,false,1);
                ui.Rect(x+w-69,centre-11,48,22,enabled?Sky:C(0x405c73),3);
                ui.Rect(x+w-(enabled?41:64),centre-8,16,16,enabled?Ink:Milk,2);
            }
            if(ui.Click(x,y,w,height)) Choose(Op.Ghost);
        }

        // Positive means the player arrived later at this distance. During a stop the gap grows in real race time.
        internal static float GhostDelta(Replay tape,float distance,float elapsed)=>elapsed-tape.TimeAt(distance);

        internal static string GhostGap(bool en,float delta)
        {
            int hundredths=RoundToInt(Abs(delta)*100);
            if(hundredths==0) return en?"EVEN":"持平";
            string label=delta<0?(en?"AHEAD ":"领先 "):(en?"BEHIND ":"落后 ");
            return label+(hundredths/100)+"."+(hundredths%100).ToString("00")+(en?" S":" 秒");
        }

        /// <summary>Measure time at equal course distance, even when the two boats are on different laps.</summary>
        internal void GhostHud(RegattaRun game,CourseRail rail,float edge)
        {
            var race=game.Race;
            if(!GhostRecords.Allowed(race.Mode) || race.Finished || race.Me.Finish>0) return;
            float x=Tall?M:edge+281;
            if(!options.ShowGhost(race.Mode) || game.Ghost==null)
            {
                if(game.GhostNotice>0)
                    ui.Text(T("幽灵艇关闭","GHOST OFF"),x,Tall?125:91,18,Ice,false,.5f,.7f,140);
                return;
            }
            float delta=GhostDelta(game.Ghost,race.Me.S,race.Time);
            string key=game.DemoGhost?T("示范艇","DEMO"):T("个人影像","MY GHOST");
            bool ready=game.Countdown>0;
            string time=ready?Timecode(game.Ghost.Finish):GhostGap(En,delta);
            var ink=ready?Milk:delta<-.005f?Lime:delta>.005f?C(0xffbe7f):Milk;
            if(Tall)
            {
                GhostIcon(ui,x-49,110,Sky);
                ui.Text(key,x+11,110,16,Sky,false,.5f,.55f,78);
                ui.Text(time,x,136,18,ink,false,.5f,.44f,141);
            }
            else
            {
                GhostIcon(ui,x-102,91,Sky);
                ui.Text(key,x-80,91,17,Sky,false,0,.48f,93);
                ui.Text(time,x+124,91,18,ink,false,1,.38f,109);
            }
            if(ready) return;
            bool moving=Flotilla.TryGhostPose(race,game.Countdown,game.Ghost,game.Lead,out var pose);
            float metres=moving?pose.x:race.Total;
            float y=rail.At(metres,race.Total),gx=rail.X+11;
            // Point from outside the rail so coincident markers remain readable.
            ui.Tri(P(gx-2,y),P(gx+16,y-10),P(gx+16,y+10),A(Ink,214));
            ui.Tri(P(gx,y),P(gx+14,y-8),P(gx+14,y+8),Sky);
        }

        void GhostResult(RegattaRun game,float x,float y,float w)
        {
            if(!options.ShowGhost(game.Race.Mode) || game.Ghost==null) return;
            float delta=game.Race.Me.Finish-game.Ghost.Finish;
            string name=game.DemoGhost?T("示范艇","DEMO"):T("个人影像","MY GHOST");
            string comparison=name+"  "+Timecode(game.Ghost.Finish)+"     /     "+GhostGap(En,delta);
            GhostIcon(ui,x+15,y,Sky);
            ui.Text(comparison,x+38,y,17,Sky,false,0,.4f,w*.65f);
            if(game.UpdatedGhost)
                ui.Text(T("已更新幽灵艇","GHOST SAVED"),x+w,y,17,Lime,false,1,.6f,w*.24f);
        }
    }
}
