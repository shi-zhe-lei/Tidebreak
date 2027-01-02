using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        /// <summary>The ring stays fixed on contact. Its centre and arrow respond without moving the hit area.</summary>
        void TurnKey(Vector2 p,float r,int side)
        {
            float x=p.x,y=p.y;
            bool down=Drive.Steer*side>.01f;
            var ink=down?Ink:Milk;
            float bearing=side>0?0:180;
            ui.Dot(x,y,r,A(Ink,145),48);
            ui.Dot(x,y,r-5,down?A(Sky,248):A(Ink,58),48);
            ui.Arc(x,y,r,2,0,360,A(Ice,141),48);
            ui.Arc(x,y,r,down?7:4,bearing-61,bearing+61,down?Milk:Sky,22);
            // Two interlocking cut chevrons. The solid one always points to the outer edge.
            Vector2 At(float u,float v)=>P(x+r*u*side,y+r*v);
            void Arrow(float shift,Color32 color)
            {
                ui.Quad(At(shift-.14f,-.4f),At(shift+.09f,-.4f),At(shift+.42f,0),At(shift+.16f,0),color);
                ui.Quad(At(shift+.16f,0),At(shift+.42f,0),At(shift+.09f,.4f),At(shift-.14f,.4f),color);
            }
            Arrow(-.37f,down?A(Ink,146):A(Sky,163));
            Arrow(0,ink);
        }

        /// <summary>The boost arc mirrors the race battery, even when the player's thumb obscures the speed gauge.</summary>
        void ThrustKey(Vector2 p,float r,DriveKey key,bool down,float energy=0,bool boosting=false)
        {
            bool boost=key==DriveKey.Boost,gas=key==DriveKey.Gas,brake=key==DriveKey.Brake;
            bool empty=boost && !boosting && energy<=4;
            var accent=gas?Sky:brake?C(0xff916b):boost?(empty?Ice:Lime):Milk;
            float x=p.x,y=p.y;
            ui.Dot(x,y,r,A(Ink,gas?188:164),48);
            ui.Arc(x,y,r,2,0,360,A(accent,gas?236:165),48);
            if(down)
            {
                ui.Dot(x,y,r-6,accent,48);
                ui.Arc(x,y,r,4,0,360,Milk,48);
            }
            else if(gas) ui.Arc(x,y,r-3,8,0,360,A(Sky,52),44);
            if(boost)
            {
                ui.Arc(x,y,r,6,-90,-90+360*Clamp01(energy*.01f),Lime,48);
                if(boosting) ui.Arc(x,y,r-9,3,0,360,Ink,44);
            }
            var ink=down?Ink:accent;
            bool captions=options.Hint && !Tall;
            float cy=y-(captions?r*.18f:0);
            float s=r*(captions?.76f:.93f);
            Vector2 At(float u,float v)=>P(x+u*s,cy+v*s);
            if(boost) marks.Draw(Mark.Bolt,x,cy,s*1.03f,ink);
            else if(brake)
            {
                for(int i=0;i<2;i++) ui.Rect(x-.48f*s,cy+s*(-.27f+i*.35f),s*.9f,s*.19f,ink,s*.047f);
            }
            else if(gas)
            {
                for(int i=0;i<2;i++)
                {
                    float t=i*.36f-.45f;
                    ui.Quad(At(-.48f,t+.28f),At(0,t),At(0,t+.22f),At(-.48f,t+.5f),ink);
                    ui.Quad(At(0,t),At(.48f,t+.28f),At(.48f,t+.5f),At(0,t+.22f),ink);
                }
            }
            else
            {
                ui.Tri(At(-.43f,-.03f),At(0,-.49f),At(.43f,-.03f),ink);
                ui.Rect(x-.117f*s,cy-.055f*s,.234f*s,.36f*s,ink);
                ui.Rect(x-.45f*s,cy+.39f*s,.9f*s,.087f*s,down?Ink:Sky);
            }
            if(!captions) return;
            string label=gas?T("油门","GAS"):brake?T("刹车","BRAKE"):
                boost?(empty?T("蓄能","LOW"):T("冲刺","BOOST")):T("跳跃","JUMP");
            ui.Text(label,x,y+r*.44f,Min(27,r*.36f),down?Ink:Milk,false,.5f,.9f,r*1.39f);
        }

        /// <summary>Show the helm's actual deflection. Only the guide is constrained to the inset screen.</summary>
        void DragGuide(TouchLayout pad)
        {
            bool active=Drive.Turning;
            var centre=active?Drive.SteeringOrigin:pad.Wheel;
            float span=pad.SteerRange,r=Tall?31:span*.47f;
            float margin=span+r+7;
            float x=Clamp(centre.x,margin,W*.5f),y=Clamp(centre.y,r+12,H-r-12);
            // A high drag keeps its original input anchor. Shift only the drawn guide.
            if(active && ui.TouchUI && !Tall)
            {
                var chart=MapBounds(new RaceMap(pad.Edge,H,true));
                if(x-margin<chart.xMax) y=Max(y,chart.yMax+r+12);
            }
            float value=active?Drive.Steer:0, knob=x+span*value;
            ui.Line(P(x-span,y),P(x+span,y),r*1.45f,A(Ink,129));
            for(int side=-1;side<=1;side+=2)
            {
                float tip=x+span*side;
                var color=value*side>.05f?Sky:A(Ice,201);
                ui.Arc(tip,y,r*.725f,r*.725f,side==1?-90:90,side==1?90:270,A(Ink,129),18);
                for(int i=1;i<5;i++) ui.Dot(x+span*side*i*.165f,y,r*.052f,A(Ice,142),8);
                float tail=tip-side*r*.11f,nose=tip+side*r*.19f;
                ui.Line(P(tail,y-r*.34f),P(nose,y+2),r*.13f,color);
                ui.Line(P(nose,y-2),P(tail,y+r*.34f),r*.13f,color);
            }
            if(Abs(value)>.01f) ui.Line(P(x,y),P(knob,y),5,Sky);
            ui.Dot(knob,y,r,A(Ink,231),36);
            ui.Arc(knob,y,r,active?4:2,0,360,active?Sky:Milk,36);
            ui.Dot(knob,y,r*.84f,active?Sky:A(Sky,57),32);
            for(int i=-1;i<=1;i++)
            {
                float half=(i==0?.37f:.26f)*r;
                ui.Rect(knob+r*(i*.21f-.042f),y-half,r*.084f,2*half,active?Ink:Milk);
            }
            if(options.Hint && !Tall && !active)
                ui.Text(T("横拖转向","DRAG TO STEER"),x,y-r-24,23,Milk,false,.5f,1,span*2.4f);
        }

        void RaceKeys(TouchLayout pad,float energy,bool boosting)
        {
            if(pad.AutoGas) DragGuide(pad);
            else
            {
                TurnKey(pad.Left,pad.ArrowRadius,-1);
                TurnKey(pad.Right,pad.ArrowRadius,1);
                ThrustKey(pad.Gas,pad.GasRadius,DriveKey.Gas,Drive.Gas && !Drive.Requested);
            }
            ThrustKey(pad.Brake,pad.ActionRadius,DriveKey.Brake,Drive.Brake);
            ThrustKey(pad.Jump,pad.ActionRadius,DriveKey.Jump,Drive.Jumping);
            ThrustKey(pad.Boost,pad.BoostRadius,DriveKey.Boost,Drive.Requested,energy,boosting);
        }
    }
}
