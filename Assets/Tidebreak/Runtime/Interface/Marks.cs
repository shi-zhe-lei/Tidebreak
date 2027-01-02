using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal enum Mark { Cup, Horn, Mute, Settings, Race, Book, Crew, Wing, Arrows, Back, Pause, Resume, Help, Expand, Sound, Bolt, Replay, Pin, Stop, Next, Home, Close, Medal }

    internal sealed class Marks
    {
        readonly Canvas2D ui;
        public Marks(Canvas2D canvas) {ui=canvas;}

        /// <summary>Three interleaved fins form the sail-and-wake emblem at any DPI.</summary>
        public void Flagship(float x,float y,float s,Color32 tint)
        {
            Vector2 V(float a,float b)=>P(x+a*s,y+b*s);
            ui.Tri(V(0,.79f),V(.79f,0),V(.53f,.78f),tint);
            ui.Quad(V(.63f,.79f),V(.85f,.11f),V(1.14f,.67f),V(.86f,.79f),tint);
            ui.Quad(V(.12f,.87f),V(.87f,.87f),V(1.31f,.68f),V(1.04f,1),tint);
        }

        /// <summary>Twin bows and a horizontal orbit distinguish a change of viewpoint from taking a photo.</summary>
        internal void ChangeView(Vector2 centre,float radius,bool pressed)
        {
            float s=radius/17;
            Vector2 V(float x,float y)=>centre+P(x*s,y*s);
            var hull=pressed?Ink:Milk;
            var orbit=pressed?Ink:Sky;
            // The canopy and sponsons share a hard chine. Leave a gap either side of the keel.
            ui.Quad(V(-4,-4),V(-2,-9),V(2,-9),V(4,-4),hull);
            ui.Quad(V(-2.4f,-4.6f),V(-1.1f,-7.4f),V(1.1f,-7.4f),V(2.4f,-4.6f),pressed?Lime:Ink);
            ui.Tri(V(-4.6f,-4.2f),V(4.6f,-4.2f),V(0,3),hull);
            ui.Quad(V(-9,-5.5f),V(-5.7f,-4),V(-3,1),V(-6.4f,1),hull);
            ui.Quad(V(9,-5.5f),V(5.7f,-4),V(3,1),V(6.4f,1),hull);

            const int steps=16;
            Vector2 outer=default,inner=default;
            for(int i=0;i<=steps;i++)
            {
                float angle=Lerp(208,23,i/(float)steps)*Deg2Rad;
                float dx=Cos(angle),dy=Sin(angle);
                var a=V(12*dx,2.5f+6.3f*dy);
                var b=V(9.6f*dx,2.5f+3.9f*dy);
                if(i>0) ui.Quad(outer,a,b,inner,orbit);
                outer=a;inner=b;
            }
            ui.Tri(V(6.2f,3.9f),V(11.8f,-1.6f),V(13,6),orbit);
        }

        public void Draw(Mark icon,float x,float y,float size,Color32 tint)
        {
            float s=size/24f;
            Vector2 V(float a,float b)=>P(x+a*s,y+b*s);
            void Stroke(float a,float b,float c,float d,float w=2.2f)=>ui.Line(V(a,b),V(c,d),w*s,tint);
            void Ring(float a,float b,float r,float w=2)=>ui.Arc(x+a*s,y+b*s,r*s,w*s,0,360,tint);
            void Dot(float a,float b,float r)=>ui.Dot(x+a*s,y+b*s,r*s,tint);
            switch(icon)
            {
                case Mark.Settings:
                    Ring(0,0,8.2f,3.4f);Ring(0,0,3,1.78f);
                    for(int i=0;i<8;i++)
                    {
                        float a=i*PI*.25f;
                        Stroke(Cos(a)*7,Sin(a)*7,Cos(a)*10.47f,Sin(a)*10.47f,3.67f);
                    }
                    break;
                case Mark.Horn:case Mark.Mute:case Mark.Sound:
                    ui.Rect(x-10*s,y-3*s,5*s,6*s,tint);
                    ui.Quad(V(-6,-3),V(-.6f,-8),V(-.6f,8),V(-6,3),tint);
                    if(icon==Mark.Mute)
                    {
                        Stroke(3,-3.4f,10,3.4f);Stroke(3,3.4f,10,-3.4f);
                    }
                    else
                    {
                        ui.Arc(x-s,y,6.6f*s,2*s,-57,57,tint,10);
                        ui.Arc(x-s,y,11.2f*s,2*s,-53,53,tint,12);
                    }
                    break;
                case Mark.Race:
                    Stroke(-7,-9.3f,-10,10); Stroke(-7,-8.4f,10,-8.4f,1);
                    for(int j=0;j<3;j++) for(int i=0;i<5;i++)
                        if((i+j)%2==0) ui.Rect(x+(-7+3.42f*i-.59f*j)*s,y+(-8.6f+3.79f*j)*s,3.55f*s,3.86f*s,tint,.61f*s);
                    break;
                case Mark.Book:
                    for(int i=-1;i<=1;i+=2)
                    {
                        Stroke(0,-5,i*4,-7);Stroke(i*4,-7,10*i,-7);
                        Stroke(i*10,-8,i*10,7.5f);
                        Stroke(i*10,6.65f,i*4,6.65f);Stroke(i*4,6.65f,0,8.6f);
                    }
                    Stroke(0,-5.7f,0,8.8f);break;
                case Mark.Crew:
                    Ring(-3,-4,4); Ring(6,-3.47f,3.05f);
                    ui.Arc(x-3*s,y+9*s,7.43f*s,2.17f*s,183,357,tint,15);
                    ui.Arc(x+5.8f*s,y+7.5f*s,6*s,2*s,260,358,tint,10);
                    break;
                case Mark.Wing:
                    ui.Tri(V(0,-11),V(2.8f,5),V(-2.8f,5),tint);
                    for(int i=-1;i<=1;i+=2)
                        ui.Quad(V(2.72f*i,-5),V(i*11,4.1f),V(i*9,8),V(5*i,6.4f),tint);
                    Stroke(-2,8,2,8);break;
                case Mark.Cup:case Mark.Medal:
                    ui.Quad(V(-7,-9),V(7,-9),V(4,2),V(-4,2),tint);
                    Dot(0,.82f,4.5f);
                    Ring(-6,-3.3f,4.53f);Ring(6,-3.3f,4.53f);
                    Stroke(0,1,0,9,3);Stroke(-5,9,5,9,3);break;
                case Mark.Pause:
                    Stroke(-4,-8,-4,8,4.51f);Stroke(4,-8,4,8,4.51f);break;
                case Mark.Next:case Mark.Resume:
                    ui.Tri(V(-5,-8),V(8,0),V(-5,8),tint);break;
                case Mark.Back:
                    Stroke(-8,0,10,0);Stroke(-9.16f,.68f,-1,-7.5f);Stroke(-9.16f,-.68f,-1,7.5f);break;
                case Mark.Expand:
                    for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2)
                    { Stroke(9*i,9*j,9*i,3*j); Stroke(10*i,8.27f*j,3*i,8.27f*j); }
                    break;
                case Mark.Help:
                    Ring(0,0,10.6f,1.98f); ui.Arc(x,y-2.7f*s,3.67f*s,2.13f*s,180,420,tint,17);
                    Stroke(1.6f,-.45f,0,1.15f);Stroke(0,.5f,0,3);Dot(0,5.63f,1.26f);break;
                case Mark.Bolt:
                    ui.Quad(V(.24f,-11),V(7,-11),V(-1,1.7f),V(-8,1.7f),tint);
                    ui.Quad(V(-1,-2),V(8,-2),V(-4,11.5f),V(-2,1),tint);break;
                case Mark.Arrows:
                    ui.Chevron(x-4*s,y,14*s,1,tint,3*s);ui.Chevron(x+4*s,y,14*s,1,tint,3*s);break;
                case Mark.Close:Stroke(-6,-6,6,6,2.6f);Stroke(6,-6,-6,6,2.6f);break;
                case Mark.Replay:
                    ui.Arc(x,y,9*s,2.45f*s,-147,141,tint);
                    ui.Tri(V(-10,-10),V(-10,-2.2f),V(-2.4f,-4),tint);break;
                case Mark.Home:
                    Stroke(-10,0,0,-9);Stroke(0,-9,10,0);
                    ui.Rect(x-6.7f*s,y-1.8f*s,13.4f*s,10.1f*s,tint);break;
                case Mark.Stop:ui.Rect(x-7*s,y-7*s,14*s,14*s,tint);break;
                case Mark.Pin:Ring(0,-3,7);Dot(0,-3,2.4f);ui.Tri(V(-5,1),V(0,10),V(5,1),tint);break;
            }
        }
    }
}
