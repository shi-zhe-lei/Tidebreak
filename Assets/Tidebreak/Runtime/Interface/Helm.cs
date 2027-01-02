using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    /// <summary>Collect pointer and control edges once. No game state depends on a specific input device.</summary>
    internal sealed class Helm
    {
        public Vector2 Point;
        public float Drag;
        public int GroupStep;
        public bool Info,Click,Touch,PadCursor,Held;
        public Controls Control;
        public bool Accept,Back,Left,Right,Up,Down,Tab,Pause,Jump,Camera,Auto,Sound,Stats,Expand,Replay,Ghost,Broadcast;

        // Alt/Option + Return belongs to the native full-screen shortcut, even on a confirmation screen.
        internal static bool ConfirmKey(bool enter,bool numpad,bool alt)=>(enter || numpad) && !alt;

        public void Read(float dt,bool racing)
        {
            var mouse=Mouse.current;
            var pad=Gamepad.current;
            var k=Keyboard.current;
            Drag=0;Click=Held=false;
            GroupStep=k!=null && k.leftBracketKey.wasPressedThisFrame || pad!=null && pad.leftShoulder.wasPressedThisFrame?-1:
                k!=null && k.rightBracketKey.wasPressedThisFrame || pad!=null && pad.buttonWest.wasPressedThisFrame?1:0;
            if(mouse!=null)
            {
                Click=mouse.leftButton.wasPressedThisFrame;
                Vector2 delta=mouse.delta.ReadValue();
                if(Click || delta.sqrMagnitude>2) { Touch=Regatta.Android;PadCursor=false; }
                if(!PadCursor) Point=mouse.position.ReadValue();
                Held=mouse.leftButton.isPressed;
                if(Held && !Click) Drag=delta.x*.32f;
            }
            if(Regatta.Android && pad==null) Touch=true;
            var screen=Touchscreen.current;
            if(racing && screen!=null && screen.wasUpdatedThisFrame &&
                screen.primaryTouch.phase.ReadValue()==UnityEngine.InputSystem.TouchPhase.Ended) Touch=true;
            if(screen!=null && (screen.primaryTouch.press.isPressed || Regatta.Android && screen.primaryTouch.press.wasPressedThisFrame))
            {
                Touch=true; PadCursor=false;
                Point=screen.primaryTouch.position.ReadValue();
                Click=screen.primaryTouch.press.wasPressedThisFrame;
                Held=screen.primaryTouch.press.isPressed;
                Drag=Click?0:screen.primaryTouch.delta.ReadValue().x*.3f;
            }
            if(!racing && pad!=null)
            {
                var axis=pad.leftStick.ReadValue();
                if(axis.sqrMagnitude>.01f && !PadCursor)
                {
                    Touch=false;PadCursor=true;Point=new Vector2(Screen.width*.5f,Screen.height*.5f);
                }
                if(PadCursor)
                {
                    Point+=axis*(Screen.height*dt*1.1f);
                    Point.x=Clamp(Point.x,0,Screen.width);Point.y=Clamp(Point.y,0,Screen.height);
                    Click|=pad.buttonSouth.wasPressedThisFrame;
                }
            }
            else PadCursor=false;
            bool a=k!=null && (k.aKey.isPressed || k.leftArrowKey.isPressed);
            bool d=k!=null && (k.dKey.isPressed || k.rightArrowKey.isPressed);
            float x=pad==null?0:pad.leftStick.ReadValue().x;
            if(pad!=null && pad.dpad.IsPressed()) x=pad.dpad.ReadValue().x;
            Jump=k!=null && k.spaceKey.wasPressedThisFrame || pad!=null && pad.buttonSouth.wasPressedThisFrame;
            Control=new Controls {
                Steer=a||d?(d?1:0)-(a?1:0):x,
                Throttle=k!=null && (k.wKey.isPressed || k.upArrowKey.isPressed) || pad!=null && pad.rightTrigger.isPressed,
                Brake=k!=null && (k.sKey.isPressed || k.downArrowKey.isPressed) || pad!=null && pad.leftTrigger.isPressed,
                Boost=k!=null && k.shiftKey.isPressed || pad!=null && (pad.buttonWest.isPressed || pad.rightShoulder.isPressed),
                Jump=Jump
            };
            Back=k!=null && k.escapeKey.wasPressedThisFrame || pad!=null && pad.buttonEast.wasPressedThisFrame;
            Accept=k!=null && ConfirmKey(k.enterKey.wasPressedThisFrame,k.numpadEnterKey.wasPressedThisFrame,k.altKey.isPressed) ||
                   pad!=null && !PadCursor && pad.buttonSouth.wasPressedThisFrame;
            Pause=Back || pad!=null && pad.startButton.wasPressedThisFrame;
            Left=k!=null && k.leftArrowKey.wasPressedThisFrame || pad!=null && pad.dpad.left.wasPressedThisFrame;
            Right=k!=null && k.rightArrowKey.wasPressedThisFrame || pad!=null && pad.dpad.right.wasPressedThisFrame;
            Up=k!=null && k.upArrowKey.wasPressedThisFrame || pad!=null && pad.dpad.up.wasPressedThisFrame;
            Down=k!=null && k.downArrowKey.wasPressedThisFrame || pad!=null && pad.dpad.down.wasPressedThisFrame;
            Tab=k!=null && k.tabKey.wasPressedThisFrame || pad!=null && pad.rightShoulder.wasPressedThisFrame;
            Info=k!=null && k.iKey.wasPressedThisFrame || pad!=null && pad.buttonNorth.wasPressedThisFrame;
            Camera=k!=null && k.cKey.wasPressedThisFrame || pad!=null && pad.buttonNorth.wasPressedThisFrame;
            Auto=k!=null && k.pKey.wasPressedThisFrame || pad!=null && pad.leftShoulder.wasPressedThisFrame;
            Ghost=k!=null && k.gKey.wasPressedThisFrame && !k.ctrlKey.isPressed && !k.leftMetaKey.isPressed;
            Broadcast=k!=null && k.f8Key.wasPressedThisFrame;
            Stats=k!=null && k.f3Key.wasPressedThisFrame;
            Replay=k!=null && k.rKey.wasPressedThisFrame || pad!=null && pad.buttonWest.wasPressedThisFrame;
            Sound=k!=null && k.vKey.wasPressedThisFrame && !k.ctrlKey.isPressed && !k.leftMetaKey.isPressed;
            Expand=k!=null && k.f11Key.wasPressedThisFrame;
        }
    }

    internal sealed partial class Deck
    {
        public void CursorMark()
        {
            var u=ui.Pointer;
            ui.Dot(u.x,u.y,12,Ink);ui.Dot(u.x,u.y,8,Lime);
        }

        internal readonly TouchDrive Drive=new();

        /// <summary>Read once before simulation. Drawing later uses the same snapshot and the pilot's actual boost.</summary>
        public void ReadTouch(ref Controls input)=>Drive.Read(Touchscreen.current,W,H,ui.Scale,ref input,origin:ui.Origin);

        void LeverLabel(float x,float y,int gear,float size,Color32 ink,bool empty)
        {
            if(gear>0) marks.Draw(Mark.Bolt,x,y-13,26,ink);
            else if(gear==0)
            {
                for(int row=0;row<2;row++)
                {
                    float a=y-24+row*9;
                    ui.Line(P(x-12,a+8),P(x,a),4,ink);
                    ui.Line(P(x,a),P(x+12,a+8),4,ink);
                }
            }
            else
            {
                ui.Rect(x-14,y-20,28,5,ink);
                ui.Rect(x-14,y-11,28,5,ink);
            }
            string label=gear>0?(empty?T("蓄能","LOW"):T("冲刺","BOOST")):
                         gear==0?T("前进","GAS"):T("减速","BRAKE");
            ui.Text(label,x,y+14,21,ink,false,.5f,.55f,size);
        }

        /// <summary>One continuous rail, with a knob that follows the finger and settles into three detents.</summary>
        internal void Pedal(Vector2 position,float r,float travel,float energy,bool boosting)
        {
            float x=position.x,y=position.y,top=y-travel,bottom=y+travel;
            int gear=Drive.Brake?-1:Drive.Requested?1:0;
            bool empty=!boosting && energy<=4;
            float knobY=y-travel*Lerp(Drive.Lift,gear,.62f);
            float grip=r-13;
            var accent=gear<0?C(0xff9965):gear>0 && boosting?Lime:Sky;
            var outline=Drive.Held?accent:A(Ice,202);
            var baseInk=A(Ink,211);
            ui.Arc(x,top,r,r,180,360,baseInk);
            ui.Rect(x-r,top,r*2,travel*2,baseInk);
            ui.Arc(x,bottom,r,r,0,180,baseInk);
            ui.Arc(x,top,r,2,180,360,outline);
            ui.Arc(x,bottom,r,2,0,180,outline);
            for(int side=-1;side<=1;side+=2)
            {
                ui.Rect(x+side*(r-1)-1,top,2,travel*2,outline);
                float guide=x+side*(r-7);
                ui.Rect(guide-1,top,2,travel*2,A(Ice,61));
                ui.Rect(guide-1,Min(y,knobY),2,Abs(y-knobY),accent);
                for(int k=-1;k<=1;k++) ui.Dot(guide,y+travel*k,2.2f,A(Ice,166),10);
                ui.Dot(guide,knobY,3.5f,accent,12);
            }
            for(int stop=-1;stop<=1;stop++)
            {
                if(stop==gear) continue;
                float row=y-stop*travel;
                var tint=stop<0?C(0xffb388):stop>0 && !empty?Lime:Ice;
                float space=Abs(row-knobY)-grip;
                LeverLabel(x,row,stop,grip*1.52f,A(tint,RoundToInt(236*InverseLerp(9,30,space))),empty);
            }
            var fill=Drive.Held?accent:C(0x14486a);
            ui.Dot(x,knobY,grip,fill,48);
            ui.Arc(x,knobY,grip,2,0,360,accent,48);
            LeverLabel(x,knobY,gear,grip*1.53f,Drive.Held?Ink:Milk,empty);
        }

        // This indicator mirrors the drag. It is not a separate button or a required touch target.
        void SteeringGuide()
        {
            float x=Tall?153:185,y=H-98;
            float dx=Drive.Steer*84;
            var ink=Drive.Jumping?Lime:Drive.Turning?Sky:Milk;
            ui.Shade(x,y,Tall?150:181,95,A(Ink,194));
            ui.Rect(x-91,y-1,182,2,A(Ice,156));
            ui.Rect(x+Min(0,dx),y-2,Abs(dx),4,Sky);
            for(int k=-1;k<=1;k+=2)
                ui.Chevron(x+110*k,y,25,k,Drive.Steer*k>.05f?Sky:Milk,4);
            ui.Dot(x+dx,y,14,Ink);
            ui.Dot(x+dx,y,9,ink);
            ui.Line(P(x-10,y-23),P(x,y-32),4,ink);
            ui.Line(P(x,y-32),P(x+10,y-23),4,ink);
            if(!options.Hint) return;
            ui.Text(T("上划跳跃","SWIPE UP TO JUMP"),x,y-51,21,ink,false,.5f,.65f,247);
            ui.Text(T("左右拖动转向","DRAG TO STEER"),x,y+34,21,Milk,false,.5f,.82f,247);
        }

        public void TouchPad(float energy,bool boosting)
        {
            var layout=new TouchLayout(W,H);
            if(Drive.Pause) Choose(Op.Pause);
            SteeringGuide();
            Pedal(layout.Pedal,layout.PedalRadius,layout.Travel,energy,boosting);
        }
    }
}
