using System.Globalization;
using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal enum BearingMode { Smart, All, Off }
    internal enum Border { Front, Rear, Left, Right }

    /// <summary>Directions use the hull as origin and the horizontal camera heading as north, even behind the eye.</summary>
    internal static class Bearing
    {
        internal static Vector2 Direction(Vector3 heading,Vector3 offset)
        {
            var axis=new Vector2(heading.z*offset.x-heading.x*offset.z,
                                 -heading.z*offset.z-heading.x*offset.x);
            if(axis.sqrMagnitude<.0001f) return offset.y<0?Vector2.up:Vector2.down;
            return axis.normalized;
        }

        internal static Border Edge(Vector2 axis,Border previous,bool tracked)
        {
            float diagonal=Abs(axis.x)-Abs(axis.y);
            // Change edges only after crossing the diagonal by a few degrees.
            if(tracked && Abs(diagonal)<.1f)
            {
                if(previous==(axis.y>0?Border.Rear:Border.Front) ||
                   previous==(axis.x<0?Border.Left:Border.Right)) return previous;
            }
            return diagonal>0?(axis.x<0?Border.Left:Border.Right):(axis.y>0?Border.Rear:Border.Front);
        }

        /// <summary>Separate the hull's projected size from the stricter safe area of its floating name tag.</summary>
        internal static bool InSight(Vector3 projection,float near,float far,float readableDepth,bool marked)
        {
            float inset=marked?.024f:.006f;
            return projection.z>near && projection.z<far && projection.z<readableDepth*(marked?.91f:1) &&
                   projection.x>=inset && projection.x<=1-inset && projection.y>=inset && projection.y<=1-inset;
        }

        internal static int Units(float metres)=>metres<9.95f?RoundToInt(metres*10):
            metres<999.5f?100+RoundToInt(metres):1_100+RoundToInt(metres/10);

        // Cache by displayed precision so that holding position doesn't format text on every rendered frame.
        internal static string Label(int units)
        {
            var culture=CultureInfo.InvariantCulture;
            if(units<100) return (units*.1f).ToString("0.0",culture)+" M";
            if(units<1_100) return (units-100).ToString(culture)+" M";
            return ((units-1_100)*.01f).ToString("0.00",culture)+" KM";
        }
    }

    /// <summary>One independent filter per rival. Sampling scenery is more expensive than projecting a centre.</summary>
    internal struct Contact
    {
        internal Vector2 Axis;
        internal Border Edge;
        internal float Distance,NextSample;
        internal bool Marked,Blocked;
        float since;
        bool hiding,known;
        int units;
        string label;

        internal string DistanceText()
        {
            int next=Bearing.Units(Distance);
            if(next!=units || label==null) { label=Bearing.Label(next);units=next; }
            return label;
        }

        internal void Observe(bool hidden,float time,Vector2 axis,float range)
        {
            if(!known || hidden!=hiding)
            {
                hiding=hidden;
                since=time;
            }
            // Ignore a single wave or post crossing the hull. A close blind-side pass gets an immediate warning.
            if(!known || hidden && range<15 || time-since>=(hidden?.09f:.05f)) Marked=hidden;
            Edge=Bearing.Edge(axis,Edge,known);
            Axis=axis;
            Distance=range;
            known=true;
        }
    }

    /// <summary>Four perimeter lanes. Six boats maximum, so all storage is reused between frames.</summary>
    internal sealed class BearingLayout
    {
        internal readonly Contact[] Boats=new Contact[6];
        internal readonly Vector2[] Positions=new Vector2[6];
        internal readonly int[] Extra=new int[6];
        readonly int[] leaders={-1,-1,-1,-1};
        readonly int[] order=new int[5];
        readonly Border[] edges=new Border[6];
        internal int Mask {get;private set;}
        internal float Width {get;private set;}
        internal const float Height=42;

        internal void Reset()
        {
            System.Array.Clear(Boats,0,Boats.Length);
            for(int i=0;i<4;i++) leaders[i]=-1;
            Mask=0;
        }

        // Keep the current contact when near-equal distances alternate by centimetres in a close pack.
        void Group(int mask)
        {
            Mask=0;
            for(int lane=0;lane<4;lane++)
            {
                int best=-1,count=0;
                float nearest=float.PositiveInfinity;
                for(int i=0;i<6;i++)
                {
                    if((mask&(1<<i))==0 || (int)Boats[i].Edge!=lane) continue;
                    count++;
                    float d=Boats[i].Distance;
                    if(i==leaders[lane]) d-=Min(2,d*.06f);
                    if(d<nearest) { nearest=d;best=i; }
                }
                leaders[lane]=best;
                if(best<0) continue;
                Mask|=1<<best;
                Extra[best]=count-1;
            }
        }

        /// <summary>Reserve the top strip between lap data and prompts, plus a bottom strip clear of touch controls.</summary>
        internal void Place(int mask,BearingMode mode,float w,float h,bool touch,bool stats,int ally=-1,float tap=0,bool buttons=false,float leftBottom=0)
        {
            bool tall=h>w;
            float margin=buttons && touch && !tall?(tap>80?398:341):300;
            Width=tall && mode==BearingMode.All?98:120;
            if(buttons && touch && !tall) Width=Min(Width,(w-2*margin-4*7)/5);
            System.Array.Clear(Extra,0,Extra.Length);
            Mask=mode==BearingMode.Off?0:mask;
            if(mode==BearingMode.Smart)
            {
                // Never fold a partner into an opponent's count or label an opponent as the partner.
                int partner=ally>=0?mask&(1<<ally):0;
                Group(mask&~partner);
                Mask|=partner;
            }
            if(Mask==0) return;
            float rear=touch?TouchLayout.RearY(h,tall,tap):h-33;
            float railBase=touch?TouchLayout.RailBottom(h,tall,tap):h-106;
            for(int i=0;i<6;i++) edges[i]=Boats[i].Edge;
            for(int lane=3;lane>=0;lane--)
            {
                var border=(Border)lane;
                bool side=lane>=2,left=border==Border.Left,front=border==Border.Front;
                float lo,hi,perpendicular,step;
                if(side)
                {
                    lo=left && stats?(tall?600:498):tall?264:232;
                    if(left && leftBottom>0)
                    {
                        lo=leftBottom+Height*.5f+8;
                        hi=rear-54;
                    }
                    else
                    {
                        float lower=left && touch?h-265:railBase;
                        hi=Min(rear-54,left && tall?h*.75f:lower-129);
                    }
                    perpendicular=left?Width/2+16:w-Width/2-CourseRail.Gutter;
                    step=Height+7;
                }
                else
                {
                    lo=(tall?(front?164:12):front?300:margin)+Width/2;
                    float rightInset=tall?(!front && !touch?CourseRail.Gutter:12):front?300:margin;
                    hi=w-rightInset-Width/2;
                    perpendicular=front?(tall?202:131):rear;
                    step=Width+7;
                }
                int count=0;
                for(int i=0;i<6;i++)
                {
                    if((Mask&(1<<i))==0 || edges[i]!=border) continue;
                    int k=count++;
                    while(k>0 && Along(order[k-1],side)>Along(i,side)) { order[k]=order[k-1]; k--; }
                    order[k]=i;
                }
                // A full telemetry panel and the touch pad can leave only one free slot on the left.
                // Prefer a partner on its own side, then the nearest rival. Overflow keeps its true arrow.
                while(count>0 && lo+(count-1)*step>hi)
                {
                    int k=0;
                    for(int j=1;j<count;j++)
                        if(order[k]==ally || order[j]!=ally && Boats[order[j]].Distance>Boats[order[k]].Distance) k=j;
                    int id=order[k];
                    edges[id]=Boats[id].Axis.y<0?Border.Front:Border.Rear;
                    count--;
                    for(int j=k;j<count;j++) order[j]=order[j+1];
                }
                float middle=side?h*.475f:w*.5f;
                float spread=side?h*.21f:w*.43f;
                // Move a tight group as one, preserving angular order and leaving a gap around each tag.
                for(int k=0;k<count;k++)
                {
                    int id=order[k];
                    float target=middle+spread*Along(id,side);
                    if(k+1<count && k==0)
                        target-=Max(0,step*(count-1)-spread*(Along(order[count-1],side)-Along(id,side)))*.5f;
                    float at=Clamp(target,lo,hi-step*(count-1-k));
                    Positions[id]=side?P(perpendicular,at):P(at,perpendicular);
                    lo=at+step;
                }
            }
        }

        float Along(int id,bool side)=>side?Boats[id].Axis.y:Boats[id].Axis.x;
    }

    internal sealed partial class Deck
    {
        readonly BearingLayout bearings=new();
        internal void ResetTraffic()
        {
            bearings.Reset();
            lastView=-1;
        }
        int lastView=-1;
        float lastClock;
        static readonly string[] Counts={"","+1","+2","+3","+4"};

        /// <summary>Track the smoothed render poses, never the ghost or a post-finish coasting animation.</summary>
        void Traffic(RegattaRun game,Flotilla world,bool touch,Rect reserved)
        {
            var race=game.Race;
            var me=race.Me;
            if(lastView!=options.View || lastClock>race.Time)
            {
                bearings.Reset();
                lastView=options.View;
            }
            lastClock=race.Time;
            if(me.Finish>0 || race.Pilots.Length<2) return;
            int ally=race.Mode==Mode.Relay?race.MateOf(me.Id):-1;
            var camera=world.RaceCamera;
            var heading=camera.transform.forward;
            var origin=world.Boat(me.Id);
            // A hull narrower than about ten logical pixels is lost in haze even inside the render range.
            float pixelHeight=Min(H,world.Ocean.RenderHeight*1.6f);
            float readable=2.27f*pixelHeight/(10*Tan(camera.fieldOfView*.5f*Deg2Rad));
            int mask=0;
            // Draw the partner last so a nearby rival's name cannot paint over the cyan tag.
            for(int index=0;index<race.Pilots.Length;index++)
            {
                var other=race.Pilots[(index+ally+1)%race.Pilots.Length];
                if(other==me || other.Finish>0) continue;
                int id=other.Id;
                ref Contact state=ref bearings.Boats[id];
                var hull=world.Boat(id);
                var centre=ui.SafeViewport(world.Project(hull+Vector3.up*.49f));
                var offset=hull-origin;
                bool inView=Bearing.InSight(centre,camera.nearClipPlane,world.Ocean.CullDepth,readable,state.Marked);
                if(inView && race.Time>=state.NextSample && options.Bearings!=BearingMode.Off)
                {
                    state.Blocked=world.HiddenByScenery(id);
                    state.NextSample=race.Time+.082f;
                }
                if(!inView || options.Bearings==BearingMode.Off) { state.Blocked=false; state.NextSample=0; }
                state.Observe(!inView || state.Blocked,race.Time,Bearing.Direction(heading,offset),offset.magnitude);
                if(state.Marked)
                {
                    mask|=1<<id;
                    continue;
                }
                if(!inView || state.Blocked || state.Distance>151) continue;
                var projected=ui.SafeViewport(world.Project(hull+Vector3.up*2.9f));
                if(projected.z<3 || projected.y<.29f || projected.y>.79f || projected.x<.07f || projected.x>.93f) continue;
                float sx=projected.x*W,sy=H*(1-projected.y)-12;
                if(sx>W-CourseRail.Gutter-82) continue;
                // Do not draw a projected boat label through the chart or the FPS panel.
                bool besideMap=reserved.width>0 && sy+5>=reserved.yMin && sy-34<=reserved.yMax;
                if(besideMap && sx<reserved.xMax+10) continue;
                bool friend=race.IsAlly(id);
                var accent=friend?Sky:Milk;
                ui.Tri(P(sx-6,sy-2),P(sx+6,sy-2),P(sx,sy+5),accent);
                if(friend || projected.z<64)
                {
                    float width=friend?104:79;
                    string label=PilotLabel(race,other,true);
                    if(friend) label=T("队友 ","ALLY ")+label;
                    if(race.Network) width=Clamp(ui.Measure(label,17,true,.8f)+10,width,Min(155,Min(sx,W-sx)*2-10));
                    if(besideMap) sx=Max(sx,reserved.xMax+width*.5f+8);
                    ui.Rect(sx-width*.5f-2,sy-34,width,25,C(0x04182e,194),4);
                    ui.Text(label,sx,sy-22,17,accent,true,.5f,1.35f,width-9);
                }
            }
            if(game.Countdown>0 || race.Time<.74f || options.Bearings==BearingMode.Off) return;
            bearings.Place(mask,options.Bearings,W,H,touch,options.Stats==2,ally,ui.TapSize,!options.ClassicDrive,reserved.yMax);
            for(int id=0;id<race.Pilots.Length;id++)
            {
                if((bearings.Mask&(1<<id))==0) continue;
                bool friend=race.IsAlly(id);
                string name=PilotLabel(race,race.Pilots[id],true);
                if(friend) name=T("队友 ","ALLY ")+name;
                BearingTag(ui,bearings.Positions[id],bearings.Width,ref bearings.Boats[id],name,friend,bearings.Extra[id]);
            }
        }

        /// <summary>A fixed-width instrument with a rotating needle. Text stays upright even during a barrel roll.</summary>
        internal static void BearingTag(Canvas2D ui,Vector2 centre,float width,ref Contact boat,string name,bool ally,int extra)
        {
            float x=centre.x-width*.5f,y=centre.y,h=BearingLayout.Height;
            var ink=C(0x02152c,224);
            var accent=ally?Sky:boat.Distance<15?C(0xff9757):Milk;
            ui.Rect(x,y-h*.5f+2,width-6,h,A(Ink,88),6);
            ui.Rect(x,y-h*.5f,width-6,h,ink,6);
            ui.Rect(x+6,y-h*.5f,width-6,1.4f,A(accent,142));
            var pivot=P(x+23,y);
            ui.Arc(pivot.x,y,15,1.5f,0,360,A(accent,89),28);
            var axis=boat.Axis;
            var wing=P(-axis.y,axis.x);
            ui.Tri(pivot+axis*12,pivot-axis*8+wing*8,pivot-axis*3,accent);
            ui.Tri(pivot+axis*12,pivot-axis*3,pivot-axis*8-wing*8,accent);
            float tx=x+44,fit=width-53;
            float tail=extra>0?20:0;
            ui.Text(name,tx,y-10,ally?14:15,ally?Sky:Ice,!ally,0,.85f,fit-tail);
            if(extra>0) ui.Text(Counts[extra],tx+fit,y-10,14,Lime,false,1,.1f,19);
            ui.Text(boat.DistanceText(),tx,y+8,23,accent,true,0,.55f,fit);
        }
    }
}
