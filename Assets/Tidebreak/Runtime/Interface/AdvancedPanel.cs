using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        string EffectLabel(Effect e)=>e switch
        {
            Effect.Light=>T("立体光照","BOUNCE LIGHT"),
            Effect.Shadows=>T("实时阴影","REALTIME SHADOWS"),
            Effect.Bloom=>T(Preferences.Web?"高光增强":"泛光",Preferences.Web?"HIGHLIGHTS":"BLOOM"),
            Effect.Antialias=>T("抗锯齿","ANTI-ALIASING"),
            Effect.Waves=>T("波纹与焦散","RIPPLES & CAUSTICS"),
            Effect.Transparency=>T("浅水通透","WATER CLARITY"),
            Effect.Foam=>T("浪花","SEA FOAM"),
            Effect.Reflection=>T("海面倒影","REFLECTIONS"),
            Effect.Hull=>T("艇体细节","HULL DETAIL"),
            Effect.Finish=>T("精细材质","FINE MATERIALS"),
            Effect.Sky=>T("高空云层","HIGH CLOUDS"),
            Effect.Weather=>T("赛道天气","WEATHER"),
            Effect.Adaptive=>T("动态分辨率","DYNAMIC RESOLUTION"),
            _=>T("恢复预设","USE PRESET")
        };

        // Each row owns the whole hit area, including its status indicator.
        string GraphicsPanel()
        {
            float w=(panelW-98)*.5f;
            ui.Text(Preset(options.Quality),px+panelW-103,py+103,24,Sky,false,1,1,panelW*.31f);
            for(int i=0;i<=(int)Effect.Count;i++)
            {
                var effect=(Effect)i;
                bool reset=effect==Effect.Count,selected=Row==i;
                bool on=!reset && options.Enabled(effect);
                float x=px+43+(i%2)*(w+12),y=py+256+(i/2)*51;
                bool hot=ui.Hot(x,y-24,w,48);
                ui.Rect(x,y-23,w,46,hot?Over:selected?C(0x17425c):C(0x0d2842));
                if(selected) ui.Rect(x,y-18,4,36,Lime);
                if(!reset && options.Pinned(effect)) ui.Dot(x+14,y,3.2f,Lime,10);
                ui.Text(EffectLabel(effect),x+24,y,21,reset?Sky:Milk,false,0,.44f,w-110);
                if(reset) ui.Chevron(x+w-35,y,19,1,Sky,3);
                else
                {
                    float u=x+w-40;
                    var track=on?Sky:C(0x49617a);
                    ui.Rect(u-13,y-10,26,20,track);
                    ui.Arc(u-13,y,10,10,90,270,track);
                    ui.Arc(u+13,y,10,10,-90,90,track);
                    ui.Dot(u+(on?13:-13),y,7,on?Ink:Milk,24);
                }
                if(ui.Click(x,y-24,w,48)) { Row=i;Choose(Op.Tune,i+1); }
            }
            var focus=(Effect)Row;
            if(focus==Effect.Adaptive) return T("持续掉帧时降低渲染分辨率，稳定后逐步恢复。",
                "Lowers render resolution under load and gradually restores it.");
            if(focus==Effect.Count) return T("清除单项选择，全部跟随当前画质。","Clear individual choices and follow the current quality preset.");
            return T("黄点表示单独设置，切换画质时保留。","Yellow dots mark choices kept when you change presets.");
        }
    }
}
