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
        public bool Click,Touch,PadCursor,Held;
        public Controls Control;
        public bool Accept,Back,Left,Right,Up,Down,Tab,Pause,Jump,Camera,Auto,Sound,Stats,Expand,Replay,Ghost;

        // Alt/Option + Return belongs to the native full-screen shortcut, even on a confirmation screen.
        internal static bool ConfirmKey(bool enter,bool numpad,bool alt)=>(enter || numpad) && !alt;

        public void Read(float dt,bool racing)
        {
            var mouse=Mouse.current;
            var pad=Gamepad.current;
            var k=Keyboard.current;
            Drag=0;Click=Held=false;
            if(mouse!=null)
            {
                Click=mouse.leftButton.wasPressedThisFrame;
                Vector2 delta=mouse.delta.ReadValue();
                if(Click || delta.sqrMagnitude>2) Touch=PadCursor=false;
                if(!PadCursor) Point=mouse.position.ReadValue();
                Held=mouse.leftButton.isPressed;
                if(Held && !Click) Drag=delta.x*.32f;
            }
            var screen=Touchscreen.current;
            if(screen!=null && screen.primaryTouch.press.isPressed)
            {
                Touch=true; PadCursor=false;
                Point=screen.primaryTouch.position.ReadValue();
                Click=screen.primaryTouch.press.wasPressedThisFrame;
                Held=true;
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
            Camera=k!=null && k.cKey.wasPressedThisFrame || pad!=null && pad.buttonNorth.wasPressedThisFrame;
            Auto=k!=null && k.pKey.wasPressedThisFrame || pad!=null && pad.leftShoulder.wasPressedThisFrame;
            Ghost=k!=null && k.gKey.wasPressedThisFrame && !k.ctrlKey.isPressed && !k.leftMetaKey.isPressed;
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

        /// <summary>Independent left and right thumbs, with one jump edge per contact.</summary>
        public void TouchPad(ref Controls c,bool draw)
        {
            var screen=Touchscreen.current;
            if(screen==null) return;
            bool Active(float x,float y,float r,string label,bool edge=false)
            {
                bool down=false,press=false;
                foreach(var t in screen.touches)
                {
                    if(!t.press.isPressed) continue;
                    var point=t.position.ReadValue()/ui.Scale;
                    point.y=H-point.y;
                    if((point-P(x,y)).sqrMagnitude>r*r*1.54f) continue;
                    down=true;press|=t.press.wasPressedThisFrame;
                }
                if(!draw) return edge?press:down;
                ui.Dot(x,y,r,down?Lime:A(Ink,181),40);
                ui.Arc(x,y,r,2,0,360,down?Ink:A(Ice,171),40);
                if(label=="<" || label==">") ui.Chevron(x,y,32,label==">"?1:-1,down?Ink:Milk,5);
                else ui.Text(label,x,y,22,down?Ink:Milk,false,.5f,.44f,r*1.6f);
                return edge?press:down;
            }
            float radius=Min(61,W/13.6f),tall=Tall?141:0,baseY=H-89;
            bool l=Active(39+radius,baseY,radius,"<"),r=Active(57+radius*3,baseY,radius,">");
            if(l||r) c.Steer=(r?1:0)-(l?1:0);
            float right=W-39-radius,step=radius*2+16;
            c.Throttle|=Active(right,baseY,radius,T("加速","GAS"));
            c.Boost|=Active(right-step,baseY,radius,T("冲刺","BOOST"));
            c.Jump|=Active(right-step*(Tall?0:2),baseY-tall,radius,T("跳跃","JUMP"),true);
            c.Brake|=Active(Tall?39+radius:57+radius*3+step,baseY-tall,radius,T("制动","BRAKE"));
        }
    }
}
