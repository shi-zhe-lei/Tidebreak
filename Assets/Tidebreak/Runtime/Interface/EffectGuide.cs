using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        internal bool Reading {get;private set;}
        int wrappedRow=-1,wrappedLevel=-1;
        float wrappedWidth,wrappedSize;
        bool wrappedLanguage,wrappedTemporal;
        string[] change,choice;

        internal void OpenGuide(int id)
        {
            if(!Preferences.Selectable((Effect)id,Preferences.Android)) return;
            for(int g=0;g<Categories.Length;g++)
            {
                if(System.Array.IndexOf(Categories[g],(Effect)id)<0) continue;
                Group=g;Row=id;Reading=true;
                return;
            }
        }

        internal void CloseGuide()=>Reading=false;

        /// <summary>Follow the order on the panel, skipping reset and wrapping at the ends.</summary>
        internal void BrowseGuide(int step)
        {
            int i=System.Array.IndexOf(Categories[Group],(Effect)Row)+step;
            if(i<0)
            {
                Group=(Group+Categories.Length-1)%Categories.Length;
                i=Categories[Group].Length-1;
            }
            if(i>=Categories[Group].Length) { Group=(Group+1)%Categories.Length;i=0; }
            Row=(int)Categories[Group][i];
        }

        // Wrap on word boundaries for Latin text and keep punctuation with its preceding CJK glyph.
        string[] Lines(string value,float width,float size=21)
        {
            var rows=new System.Collections.Generic.List<string>();
            while(value.Length>0)
            {
                int n=value.Length;
                while(n>1 && ui.Measure(value.Substring(0,n),size)>width) n--;
                if(n<value.Length)
                {
                    if(En)
                    {
                        int i=value.LastIndexOf(' ',n);
                        if(i>0) n=i;
                    }
                    else if("，。）；、".Contains(value[n])) n++;
                }
                rows.Add(value.Substring(0,n).Trim());
                value=value.Substring(n).TrimStart();
            }
            return rows.ToArray();
        }

        /// <summary>Relative cost of the selected feature, not a prediction for a particular device.</summary>
        internal static int Cost(Effect e,int level)=>e switch
        {
            Effect.Target or Effect.Weather or Effect.Cadence or Effect.Scale or Effect.Upscale or Effect.Adaptive or
                Effect.Antialias or Effect.ShadowCache=>0,
            Effect.Occlusion or Effect.SSR or Effect.Indirect or Effect.Probe or Effect.Reflection or
                Effect.Clouds or Effect.Beams or Effect.Shadows or Effect.Depth=>level>=2?3:2,
            Effect.Hull or Effect.Finish or Effect.Refraction or Effect.Bloom or Effect.Motion or
                Effect.Contact or Effect.OceanFFT or Effect.WaterInteraction or Effect.Soft or Effect.Cascades or
                Effect.Range or Effect.Rain or Effect.GpuSpray or Effect.Heat or Effect.FrameGeneration or
                Effect.MirrorShadows or Effect.FarShadows=>2,
            _=>1
        };

        string Status(Effect e)
        {
            if(EffectNote(e) is string message) return message;
#if !UNITY_ANDROID || UNITY_EDITOR
            if(e==Effect.FrameGeneration)
                return T("F3 可查看基础帧率和提交帧率，实际显示受屏幕刷新率限制。",
                    "F3 shows base and submitted FPS. Screen refresh limits visible frames.");
#endif
            if(e==Effect.Antialias || e==Effect.Upscale)
                return T("当前画面处理    ","IN USE    ")+(oceanView?.Mode??DetailValue(e));
            if(e==Effect.Scale && oceanView!=null)
                return T("当前场景比例    ","CURRENT SCALE    ")+RoundToInt(oceanView.RenderScale*100)+"%";
            if(e==Effect.Target) return T("当前目标    ","CURRENT GOAL    ")+options.BudgetGoal()+" FPS";
            if(e==Effect.Weather) return T("只改变画面，不会影响操控或比赛成绩。","Weather changes the view. Handling and race times stay the same.");
            return options.Pinned(e)?T("已单独设置。更换画质时保留。","Your choice stays when you change the preset."):
                T("目前跟随画质预设。可以用上方箭头单独修改。","Follows your preset. Use the arrows above to set it separately.");
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        internal void CopyMetal() {}
#else
        int copiedFeature;
        float copiedUntil;

        internal void CopyMetal()
        {
            if(!Reading) return;
            int feature=GraphicsSupport.SelectedMetal(options,(Effect)Row);
            string report=MetalBridge.Report(feature,options);
            if(report==null) return;
            GUIUtility.systemCopyBuffer=report;
            copiedFeature=feature;
            copiedUntil=Time.unscaledTime+2;
        }

#endif
        void WrapGuide(Effect e,float w,float size)
        {
            bool temporal=!Preferences.Android && e==Effect.Scale && GraphicsSupport.Upscale(options)==7;
            if(wrappedRow!=Row || wrappedLevel!=options.Level(e) || wrappedWidth!=w || wrappedSize!=size || wrappedLanguage!=En || wrappedTemporal!=temporal)
            {
                wrappedSize=size;wrappedTemporal=temporal;
                wrappedRow=Row;wrappedLevel=options.Level(e);wrappedLanguage=En;wrappedWidth=w;
                change=Lines(Explain(e,false),w,size);
                choice=Lines(Explain(e,true),w,size);
            }
        }

        string lastNote;
        float lastNoteWidth;
        bool noteLanguage;
        string[] noteLines;

        // Wrap short hints instead of squeezing a long sentence onto a phone-width line.
        void TouchNote(string text,Rect box)
        {
            if(text!=lastNote || lastNoteWidth!=box.width || noteLanguage!=En)
            {
                lastNote=text;lastNoteWidth=box.width;noteLanguage=En;
                noteLines=Lines(text,box.width-10,24);
            }
            float step=Min(29,box.height/Max(1,noteLines.Length));
            for(int i=0;i<noteLines.Length;i++)
                ui.Text(noteLines[i],box.x+3,box.center.y+(i-(noteLines.Length-1)*.5f)*step,
                    Min(24,step-1),Ice,false,0,0,box.width-6);
        }

        void TouchGuide(Effect e)
        {
            float h=Min(H-24,1_186);
            Modal(T("效果说明","EFFECT GUIDE")+"    /    "+(En?EnGroup[Group]:ZhGroup[Group]),EffectLabel(e),1_126,h);
            float x=px+25,w=panelW-50,tap=Max(80,ui.TapSize);
            TouchSelector(new Rect(x,py+164,w,tap),Row,T("当前设置","SETTING"),DetailValue(e),true,false,Preferences.MaxLevel(e)==1);

            bool stacked=w<860;
            float backY=py+h-tap-17,browseY=stacked?backY-tap-9:backY;
            float navWidth=stacked?w:w*.61f,half=(navWidth-9)*.5f;
            for(int i=0;i<2;i++)
            {
                float u=x+i*(half+9);
                bool hot=ui.ExactHot(u,browseY,half,tap);
                ui.Chevron(u+(i==0?28:half-28),browseY+tap*.5f,24,i*2-1,hot?Lime:Sky,3);
                ui.Text(i==0?T("上一项","PREVIOUS"):T("下一项","NEXT"),u+half*.5f,browseY+tap*.5f,
                    27,hot?Milk:Ice,En,.5f,.6f,half-84);
                if(ui.ExactClick(u,browseY,half,tap)) Choose(Op.Browse,2*i-1);
            }
            float backX=stacked?x:x+navWidth+9;
            float backWidth=x+w-backX-16;
            var backInk=ui.Hot(backX,backY,backWidth,tap)?Milk:Lime;
            string back=T("返回高级设置","BACK TO ADVANCED");
            float textWidth=Min(backWidth-64,ui.Measure(back,28,En,.7f));
            float backCentre=backX+backWidth*.5f;
            marks.Draw(Mark.Back,backCentre-textWidth*.5f-23,backY+tap*.5f,30,backInk);
            ui.Text(back,backCentre+18,backY+tap*.5f,28,backInk,En,.5f,.7f,textWidth);
            if(ui.Click(backX,backY,backWidth,tap)) Choose(Op.Back);

            float costY=browseY-143;
            int cost=Cost(e,options.Level(e));
            string load=cost switch {1=>T("小","LOW"),2=>T("中","MEDIUM"),3=>T("大","HIGH"),_=>T("随模式变化","VARIES")};
            ui.Rect(x,costY,w,1,A(Ice,44));
            ui.Rect(x,browseY-3,w,1,A(Ice,44));
            ui.Text(T("性能开销    ","COST    ")+load,x+2,costY+33,25,cost==3?Lime:Ice,false,0,.6f,w*.67f);
            ui.Text(T("参考值","ESTIMATE"),x+w-2,costY+33,22,Soft,false,1,1,w*.29f);
            TouchNote(Status(e),new Rect(x,costY+57,w,73));

            float top=py+tap+181;
            float slot=(costY-top)*.5f;
            WrapGuide(e,w-10,28);
            void Section(string title,string[] lines,float y)
            {
                ui.Text(title,x+2,y+18,23,Sky,false,0,1.1f);
                float step=Min(37,(slot-47)/Max(1,lines.Length));
                for(int i=0;i<lines.Length;i++)
                    ui.Text(lines[i],x+2,y+40+step*(i+.5f),Min(28,step-2),Milk,false,0,0,w-4);
            }
            Section(T("画面变化","WHAT CHANGES"),change,top);
            Section(T("怎么选","WHEN TO USE IT"),choice,top+slot);
        }

        void Guide()
        {
            var e=(Effect)Row;
            if(ui.TouchUI && !Preferences.Mac) { TouchGuide(e);return; }
            Modal(T("效果说明","EFFECT GUIDE")+"    /    "+(En?EnGroup[Group]:ZhGroup[Group]),EffectLabel(e),826,734);
            float x=px+45,w=panelW-90;
            WrapGuide(e,w-7,21);
            int cost=Cost(e,options.Level(e));
            string load=cost switch {1=>T("小","LOW"),2=>T("中","MEDIUM"),3=>T("大","HIGH"),_=>T("随模式变化","VARIES")};
            ui.Rect(x,py+167,w,65,C(0x103652),5);
            ui.Text(T("当前设置","SETTING"),x+21,py+199,21,Ice,false,0,.5f,w*.24f);
#if UNITY_ANDROID && !UNITY_EDITOR
            string selection=DetailValue(e);
#else
            string selection=e==Effect.Upscale?options.Level(e) switch
            {
                6=>T("MetalFX 空间超分","MetalFX Spatial"),
                7=>T("MetalFX 时域超分","MetalFX Temporal"),
                _=>DetailValue(e)
            }:DetailValue(e);
#endif
            ui.Text(selection,x+w*.74f,py+199,25,Lime,false,.5f,.4f,w*.30f);
            for(int side=-1;side<=1;side+=2)
            {
                float u=x+w*.74f+w*.20f*side;
                ui.Chevron(u,py+199,18,side,ui.Hot(u-34,py+168,68,62)?Lime:Milk,3);
                if(ui.Click(u-34,py+168,68,62)) Choose(Op.Tune,side*(Row+1));
            }
            void Section(string title,string[] lines,float y)
            {
                ui.Text(title,x,py+y,19,Sky,false,0,1.1f);
                for(int i=0;i<lines.Length;i++)
                    ui.Text(lines[i],x,py+y+36+29*i,21,Milk,false,0,0,w);
            }
            Section(T("画面变化","WHAT CHANGES"),change,267);
            Section(T("怎么选","WHEN TO USE IT"),choice,397);
            ui.Rect(x,py+510,w,1,A(Ice,68));
            ui.Text(T("性能开销    ","COST    ")+load,x,py+538,19,cost==3?Lime:Ice,false,0,.6f,w*.59f);
#if !UNITY_ANDROID || UNITY_EDITOR
            int feature=GraphicsSupport.SelectedMetal(options,e);
            if(feature!=0 && MetalBridge.Faulted(feature))
            {
                bool copied=feature==copiedFeature && Time.unscaledTime<copiedUntil;
                float width=Min(206,w*.39f),u=x+w-width;
                bool hot=ui.Hot(u,py+517,width,42);
                ui.Rect(u,py+517,width,42,hot?Lime:C(0x174568),4);
                ui.Text(copied?T("已复制","COPIED"):T("复制诊断信息","COPY DIAGNOSTICS"),
                    u+width*.5f,py+538,18,hot?Ink:Milk,false,.5f,.4f,width-12);
                if(ui.Click(u,py+517,width,42)) Choose(Op.CopyMetal);
            }
            else
#endif
                ui.Text(T("参考值","ESTIMATE"),x+w,py+538,17,Soft,false,1,1);
            ui.Text(Status(e),x,py+577,20,Sky,false,0,0,w);
            float gap=13,half=(w-gap)/2;
            for(int i=0;i<2;i++)
            {
                float u=x+i*(half+gap);
                bool hot=ui.Hot(u,py+607,half,47);
                ui.Rect(u,py+607,half,47,hot?Over:C(0x143551),5);
                ui.Chevron(u+(i==0?24:half-24),py+630,13,2*i-1,Ice);
                ui.Text(i==0?T("上一项","PREVIOUS"):T("下一项","NEXT"),u+half*.5f,py+630,20,Milk,false,.5f,.5f);
                if(ui.Click(u,py+607,half,47)) Choose(Op.Browse,2*i-1);
            }
            Button(x,py+668,w-10,48,T("返回高级设置","BACK TO ADVANCED"),Mark.Back,Op.Back,true);
        }
    }
}
