using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Tidebreak
{
    public sealed partial class Regatta
    {
        LanNickname nickname;
        Keyboard nameKeyboard;
        bool previousIme;
        string composition="";
        int compositionFrame=-1;
        bool CanEditName=>LanMenu(LanRole.Choose) || LanMenu(LanRole.Host) || LanMenu(LanRole.Join);
        bool Composing=>composition.Length>0 || compositionFrame==Time.frameCount;
        bool Modifier=>nameKeyboard.ctrlKey.isPressed || nameKeyboard.leftMetaKey.isPressed || nameKeyboard.rightMetaKey.isPressed;

#if UNITY_WEBGL && !UNITY_EDITOR
        bool webField,previousCapture;
        [DllImport("__Internal")] static extern void TideNameOpen(string value,string hint);
        [DllImport("__Internal")] static extern void TideNameLayout(float left,float top,float width,float height);
        [DllImport("__Internal")] static extern string TideNameRead();
        [DllImport("__Internal")] static extern void TideNameClear();
        [DllImport("__Internal")] static extern void TideNameClose();
#endif

        void BeginName()
        {
            if(!CanEditName) return;
            UnbindKeyboard();
            nickname.Begin();
#if UNITY_WEBGL && !UNITY_EDITOR
            previousCapture=WebGLInput.captureAllKeyboardInput;
            WebGLInput.captureAllKeyboardInput=false;
            TideNameOpen(nickname.Value,deck.T("输入昵称","Enter a name"));
            webField=true;
#else
            if(Android && TouchScreenKeyboard.isSupported) OpenNameKeyboard();
            else BindNameKeyboard();
#endif
        }

        /// <summary>Do not let editing or Enter fall through into the address field or a room command.</summary>
        void NameAction(Op action)
        {
            switch(action)
            {
                case Op.Back: UnbindKeyboard();break;
                case Op.SaveName:
                    if(!Composing && deck.CheckNickname(nickname.Draft,out _)==NameIssue.None && nickname.Commit())
                        UnbindKeyboard();
                    break;
                case Op.TypeName:
                    if(Android && TouchScreenKeyboard.isSupported) OpenNameKeyboard();
                    else nickname.Move(nickname.Draft.Length);
                    break;
                case Op.ClearName:
                    nickname.Replace("");
#if UNITY_WEBGL && !UNITY_EDITOR
                    TideNameClear();
#endif
                    break;
            }
        }

        void OpenNameKeyboard()
        {
            if(inviteKeyboard!=null) return;
            inviteKeyboard=TouchScreenKeyboard.Open(nickname.Draft,TouchScreenKeyboardType.Default,
                false,false,false,false,deck.T("输入昵称","Enter a name"),64);
        }

        void NameComposition(IMECompositionString value)
        {
            composition=value.ToString();
            compositionFrame=Time.frameCount;
        }

        void NameCharacter(char ch)
        {
            if(!char.IsControl(ch) && !Modifier) nickname.Insert(ch.ToString());
        }

        void BindNameKeyboard()
        {
            if(nameKeyboard==Keyboard.current) return;
            ReleaseNameKeyboard();
            nameKeyboard=Keyboard.current;
            if(nameKeyboard==null) return;
            previousIme=nameKeyboard.imeSelected.isPressed;
            nameKeyboard.onTextInput+=NameCharacter;
            nameKeyboard.onIMECompositionChange+=NameComposition;
            nameKeyboard.SetIMEEnabled(true);
        }

        void ReleaseNameKeyboard()
        {
            if(nameKeyboard!=null)
            {
                nameKeyboard.onTextInput-=NameCharacter;
                nameKeyboard.onIMECompositionChange-=NameComposition;
                if(nameKeyboard.added) nameKeyboard.SetIMEEnabled(previousIme);
                nameKeyboard=null;
            }
            composition="";
            compositionFrame=-1;
        }

        void EndName()
        {
            ReleaseNameKeyboard();
            if(nickname?.Editing==true) nickname.Cancel();
#if UNITY_WEBGL && !UNITY_EDITOR
            if(!webField) return;
            TideNameClose();
            WebGLInput.captureAllKeyboardInput=previousCapture;
            webField=false;
#endif
        }

        /// <summary>Each platform owns just one input method. The game draws the same validation and actions.</summary>
        void ReadName()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string edit=TideNameRead();
            if(!string.IsNullOrEmpty(edit))
            {
                if(edit[0]=='C') {deck.Choose(Op.Back);return;}
                nickname.Replace(edit.Substring(1));
                if(edit[0]=='S') deck.Choose(Op.SaveName);
            }
#else
            if(inviteKeyboard!=null)
            {
                var status=inviteKeyboard.status;
                if(status==TouchScreenKeyboard.Status.Visible) return;
                if(status==TouchScreenKeyboard.Status.Done) nickname.Replace(inviteKeyboard.text);
                inviteKeyboard=null;
                return;
            }
            if(Android && TouchScreenKeyboard.isSupported) return;
            BindNameKeyboard();
            var k=nameKeyboard;
            if(k==null || Composing) return;
            if(Modifier && k.aKey.wasPressedThisFrame) nickname.SelectAll();
            else if(Modifier && k.vKey.wasPressedThisFrame) nickname.Insert(GUIUtility.systemCopyBuffer);
            else if(k.backspaceKey.wasPressedThisFrame) nickname.Erase(true);
            else if(k.deleteKey.wasPressedThisFrame) nickname.Erase(false);
            else if(k.homeKey.wasPressedThisFrame) nickname.Move(0);
            else if(k.endKey.wasPressedThisFrame) nickname.Move(nickname.Draft.Length);
            else if(k.leftArrowKey.wasPressedThisFrame) nickname.Move(nickname.Selected?0:nickname.Caret-1);
            else if(k.rightArrowKey.wasPressedThisFrame) nickname.Move(nickname.Caret+1);
#endif
        }

        void DrawName()
        {
            var field=deck.NicknamePanel(nickname,composition,Browser);
#if UNITY_WEBGL && !UNITY_EDITOR
            TideNameLayout(field.x,field.y,field.width,field.height);
#else
            nameKeyboard?.SetIMECursorPosition(new Vector2(field.x*Screen.width,field.yMax*Screen.height));
#endif
        }
    }
}
