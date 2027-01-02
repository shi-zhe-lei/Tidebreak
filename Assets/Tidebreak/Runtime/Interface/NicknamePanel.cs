using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        string lanNickname="";
        string DefaultPilot=>T("席位号","SEAT NUMBER");

        internal NameIssue CheckNickname(string draft,out string display)
        {
            var issue=LanNickname.Check(draft,out display);
            if(issue==NameIssue.None && !ui.CanDisplay(display)) return NameIssue.MissingGlyph;
            return issue;
        }

        /// <summary>Keep the name before all native room actions and next to a browser invitation.</summary>
        void LanSheet(string tag,string title,float width,float height,bool editable=true)
        {
            float span=Min(372,Min(W-Pad*1.48f,width)*.395f);
            Modal(tag,title,width,height,editable?span:0);
            if(!editable) return;
            bool touch=ui.TouchUI;
            float x=px+panelW-span-(touch?128:108),cy=py+(touch?77:79),h=touch?ui.TapSize:82;
            bool hot=ui.ExactHot(x,cy-h*.5f,span,h);
            var ink=hot?Lime:Sky;
            string caption=T("联机昵称  /  修改","LAN NAME  /  EDIT")+(touch?"":"   F2");
            ui.Text(caption,x+span-44,cy-18,touch?21:18,ink,En,1,.66f,span-51);
            ui.Text(string.IsNullOrEmpty(lanNickname)?DefaultPilot:lanNickname,x+span-44,cy+20,
                touch?29:24,Milk,false,1,.42f,span-51);
            float u=x+span-23;
            ui.Line(P(u-9,cy+8),P(u+8,cy-9),6,ink);
            ui.Line(P(u+10,cy-11),P(u+13,cy-14),6,ink);
            ui.Tri(P(u-14,cy+13),P(u-12,cy+6),P(u-7,cy+11),ink);
            if(ui.ExactClick(x,cy-h*.5f,span,h)) Choose(Op.EditName);
        }

        /// <summary>The system keyboard updates a draft. Saving, clearing and cancelling never enter a room.</summary>
        internal Rect NicknamePanel(LanNickname name,string composition,bool html)
        {
            bool touch=ui.TouchUI;
            Modal("LAN    /    PILOT",T("修改联机昵称","EDIT LAN NAME"),956,636);
            float x=px+43,w=panelW-86,b=touch?ui.TapSize:69,mid=py+253;
            var issue=CheckNickname(name.Draft,out string clean);
            bool valid=issue==NameIssue.None;
            var accent=valid?Sky:Ember;
            ui.Text(T("其他玩家和观众会看到这个昵称。","Other pilots and spectators will see this name."),
                x,py+181,touch?25:21,Ice,false,0,.35f,w);
            float field=w-108;
            ui.Fade(x,mid+49,field,3,accent,A(accent,64));
            if(!html)
            {
                string value=name.Draft.Insert(name.Caret,composition);
                bool blank=value.Length==0;
                float size=touch?40:36,fit=field-28;
                float full=Max(1,ui.Measure(value,size));
                float scale=Min(1,fit/full);
                float offset=ui.Measure(value.Substring(0,name.Caret+composition.Length),size)*scale;
                if(name.Selected) ui.Rect(x+7,mid-29,Min(fit,full)+10,58,A(Sky,58));
                ui.Text(blank?T("输入昵称","Enter a name"):value,x+12,mid,blank?26:size,blank?Soft:Milk,false,0,0,fit);
                if(!name.Selected && (options.LessMotion || Repeat(Time.unscaledTime,1)<.63f))
                    ui.Rect(x+10+offset,mid-22,3,44,Lime);
                if(ui.ExactClick(x,mid-49,field,98)) Choose(Op.TypeName);
            }
            ui.Text(name.Draft.Length+" / "+LanNickname.Limit,x+w,mid,26,accent,true,1,.55f,95);
            string hint=issue switch
            {
                NameIssue.Length=>T("昵称最多 16 个字符。","Use up to 16 characters."),
                NameIssue.Reserved=>T("P1–P6 和 AI1–AI6 是席位号，请换个名字。","P1–P6 and AI1–AI6 are reserved for seats."),
                NameIssue.MissingGlyph=>T("有字符无法显示，请换个字。","Some characters cannot be displayed. Please replace them."),
                NameIssue.Symbols=>T("至少一个汉字、字母或数字。可加空格及 _ - . ' ·","Use a letter or digit. Spaces and _ - . ' · are allowed."),
                _ when clean==""=>T("留空保存后使用","Save a blank name to use")+"  "+DefaultPilot,
                _=>T("联机显示","SHOWN AS")+"    "+clean
            };
            ui.Text(hint,x,py+343,touch?24:21,valid?Ice:Lime,false,0,.3f,w);
            float clear=Min(w*.42f,262);
            Button(x,py+382,clear,b,T("清空","CLEAR"),Mark.Replay,Op.ClearName);
            ui.Text(T("仅保存在本机","SAVED ON THIS DEVICE"),x+w,py+382+b*.5f,
                touch?22:19,Ice,En,1,.47f,w-clear-30);
            float back=(w-39)*.37f,saveX=x+back+25,start=py+507;
            Button(x,start,back,b,T("取消","CANCEL"),Mark.Back,Op.Back);
            if(valid) Button(saveX,start,w-back-39,b,T("保存","SAVE"),Mark.Next,Op.SaveName,true);
            else ui.Text(T("保存","SAVE"),saveX+(w-back-39)*.5f,start+b*.5f,29,Soft,En,.5f);
            return ui.ScreenRegion(x,mid-49,field,98);
        }
    }
}
