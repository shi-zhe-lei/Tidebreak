using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        internal static Color32 VenueInk(int id)=>id switch
        {
            1=>C(0xffac53),2=>C(0x72fff0),3=>C(0xffe45b),4=>C(0x84ffb8),_=>C(0xff8be5)
        };

        static string TitleFor(int id,bool en)=>id switch
        {
            1=>en?"SUN RUN":"追日",2=>en?"STILL ICE":"冰镜",3=>en?"PILOT LIGHTS":"引航",
            4=>en?"RAINBOW":"飞虹",5=>en?"LIGHT CHAIN":"连灯",_=>""
        };

        string VenueName(int id)=>TitleFor(id,En);

        static string DirectionFor(int id,int side,bool en)=>id switch
        {
            1=>en?"Boost for 24 m":"累计冲刺 24 米",
            2=>en?"Glide steadily for 36 m":"平稳滑行 36 米",
            3=>side>0?(en?"Pass on the right":"靠右穿过黄灯"):(en?"Pass on the left":"靠左穿过黄灯"),
            4=>en?"Jump through the rainbow":"借跳台穿过彩虹",
            _=>en?"Link two light pads":"连过两块灯垫"
        };

        // Silhouettes mirror the five shore signals. Colour is never the only way to identify a site.
        static void Emblem(Canvas2D ui,int id,float x,float y,float scale)
        {
            var c=VenueInk(id);
            Vector2 V(float a,float b)=>P(x+a*scale,y+b*scale);
            void Line(float a,float b,float d,float e)=>ui.Line(V(a,b),V(d,e),2.2f*scale,c);
            switch(id)
            {
                case 1:
                    ui.Arc(x,y,8*scale,3*scale,180,360,c,14);
                    for(int i=0;i<5;i++)
                    {
                        float a=PI*i*.25f;
                        Line(Cos(a)*10,-Sin(a)*10,Cos(a)*14,-Sin(a)*14);
                    }
                    Line(-9,4,9,4);Line(-5,9,5,9);
                    break;
                case 2:
                    Line(0,-13,10,0);Line(10,0,0,13);Line(0,13,-10,0);Line(-10,0,0,-13);
                    Line(0,-9,0,9);Line(-7,0,7,0);
                    break;
                case 3:
                    Line(-8,-12,-8,13);ui.Tri(V(-6,-12),V(12,-6),V(-6,1),c);
                    Line(-4,7,9,7);Line(0,12,6,12);
                    break;
                case 4:
                    ui.Arc(x,y+6*scale,14*scale,3*scale,180,360,C(0xff9482));
                    ui.Arc(x,y+6*scale,9*scale,3*scale,180,360,C(0xffe45b));
                    ui.Arc(x,y+6*scale,4*scale,3*scale,180,360,c);
                    break;
                case 5:
                    Line(-10,6,0,-7);Line(0,-7,10,6);
                    for(int i=-1;i<=1;i++) ui.Dot(x+i*10*scale,y+(i==0?-7:6)*scale,4*scale,c,4);
                    break;
            }
        }

        void VenueBadge(int id,float x,float y,float w)
        {
            var c=VenueInk(id);
            ui.Rect(x,y,w,35,C(0x05172e,228));
            Emblem(ui,id,x+17,y+17,.73f);
            ui.Text(VenueName(id),x+33,y+17,17,c,En,0,.55f,w-80);
            ui.Text(options.BestStamps[id]+"/"+CourseChallenge.Total,x+w-8,y+17,17,Milk,true,1,.4f,34);
        }

        /// <summary>The centre gap between the touch clusters, below bearings but above the pilot tips.</summary>
        internal static Rect VenueBounds(float width,float height,bool touch,bool mobile=false)
        {
            bool tall=height>width;
            float w=tall?Min(366,width-320):touch?Min(380,width-900):392;
            float y=height-(tall?248:touch?(mobile?153:105):148);
            return new Rect((width-w)*.5f,y-26,w,52);
        }

        /// <summary>Render the same instrument for a live zone and an isolated editor layout check.</summary>
        internal static void VenueStrip(Canvas2D ui,Rect box,bool en,int id,int side,int ahead,float fill,int count,bool complete)
        {
            float x=box.x,y=box.center.y,w=box.width;
            var accent=VenueInk(id);
            ui.Rect(x,y-26,w-7,52,C(0x02152a,221),7);
            ui.Rect(x,y-26,4,52,accent,7);
            Emblem(ui,id,x+29,y,1.05f);
            ui.Text(TitleFor(id,en),x+55,y-11,ui.TouchUI?17:15,accent,en,0,1.4f,w-155);
            string line=complete?(en?"STAMP  +1":"印记  +1"):DirectionFor(id,side,en);
            ui.Text(line,x+55,y+9,ui.TouchUI?22:20,Milk,false,0,.57f,w-150);
            float right=x+w-22;
            if(ahead>0)
                ui.Text(ahead+" M",right,y,22,Ice,true,1,.6f,72);
            else
            {
                ui.Text(count+" / "+CourseChallenge.Total,right,y,22,complete?accent:Ice,true,1,.6f,72);
                ui.Rect(x+51,y+24,w-74,3,A(accent,57));
                if(fill>0) ui.Rect(x+51,y+24,(w-74)*Clamp01(fill),3,accent);
            }
        }

        void VenuePrompt(RegattaRun game,bool touch)
        {
            var race=game.Race;
            if(!race.Challenges || options.ChallengesOff || game.Countdown>0 || race.Finished || race.Time<.74f) return;
            var p=race.Me;
            if(p.Finish>0) return;
            var course=race.Track;
            int id=course.Id,lap=p.Lap-1;
            float s=p.S-lap*course.Length;
            bool won=game.StampNotice>0;
            int side=0,ahead=0;
            if(!won)
            {
                var zones=course.Challenges;
                int i=0;
                while(i<zones.Length && s>zones[i].End) i++;
                if(i==zones.Length || s<zones[i].Start-140 || (p.Stamps&(1<<(lap*CourseChallenge.PerLap+i)))!=0) return;
                side=zones[i].Side;
                ahead=Max(0,CeilToInt(zones[i].Start-s));
            }
            VenueStrip(ui,VenueBounds(W,H,touch,ui.TouchUI),En,id,side,ahead,won?1:p.ChallengeFill,CourseChallenge.Count(p.Stamps),won);
        }

        // The gap between the two groups of four represents the start of the second lap.
        void VenueResult(RegattaRun game,float x,float y,float w)
        {
            int id=game.Race.Track.Id,bits=game.Race.Me.Stamps;
            var c=VenueInk(id);
            ui.Rect(x,y-19,w,38,A(c,22));
            Emblem(ui,id,x+23,y,.89f);
            ui.Text(VenueName(id),x+48,y,19,c,En,0,.9f,w*.24f);
            for(int i=0;i<CourseChallenge.Total;i++)
            {
                bool earned=(bits&(1<<i))!=0;
                float dx=(i-3.5f)*19+(i<4?-5:5);
                ui.Dot(x+w*.46f+dx,y,7,earned?c:A(Ice,74),4);
            }
            string word=game.NewStampBest?T("印记新高","STAMP BEST"):T("印记","STAMPS");
            ui.Text(word+"   "+CourseChallenge.Count(bits)+" / "+CourseChallenge.Total,x+w-17,y,19,
                game.NewStampBest?Lime:Milk,false,1,.6f,w*.32f);
        }
    }
}
