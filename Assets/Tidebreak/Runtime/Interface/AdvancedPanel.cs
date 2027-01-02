using static Tidebreak.Canvas2D;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        internal static readonly Effect[][] Categories=GroupsFor(Preferences.Android);
        internal static Effect[][] GroupsFor(bool android)=>new[]{
            android?new[]{Effect.Antialias,Effect.Upscale,Effect.Scale,Effect.NativeHud,Effect.Adaptive,Effect.Target,Effect.Reflection,Effect.Cadence}:
                new[]{Effect.Antialias,Effect.Upscale,Effect.Scale,Effect.NativeHud,Effect.Adaptive,Effect.Target,Effect.Reflection,Effect.Cadence,Effect.FrameGeneration},
            new[]{Effect.Light,Effect.Shadows,Effect.Cascades,Effect.Range,Effect.Soft,Effect.Contact,Effect.FarShadows,Effect.ShadowCache,Effect.MirrorShadows,Effect.ShadowBlend},
            new[]{Effect.Waves,Effect.Caustics,Effect.Transparency,Effect.Refraction,Effect.Foam,Effect.ShoreFoam,Effect.OceanFFT,Effect.WaterInteraction},
            new[]{Effect.Wake,Effect.Mist,Effect.Droplets,Effect.SprayCurtain,Effect.GpuSpray,Effect.LensDrops,Effect.GlassDrops,Effect.Wet},
            new[]{Effect.Hull,Effect.Finish,Effect.Heat,Effect.Motion,Effect.Depth,Effect.Flare},
            new[]{Effect.Sky,Effect.Weather,Effect.Clouds,Effect.CloudShadow,Effect.Scattering,Effect.Beams,Effect.Fog,Effect.Rain,Effect.Lightning,Effect.Exposure},
            new[]{Effect.Bloom,Effect.Grade,Effect.Tone,Effect.Fringe,Effect.Grain,Effect.Vignette,Effect.Distort,Effect.Sharpen},
            new[]{Effect.Occlusion,Effect.Indirect,Effect.SSR,Effect.Probe}
        };
        internal int Group;
        static readonly string[] ZhGroup={"显示","光影","海面","尾流","艇身","大气","镜头","环境"};
        static readonly string[] EnGroup={"DISPLAY","LIGHT","OCEAN","SPRAY","CRAFT","SKY","LENS","SCENE"};
        string EffectLabel(Effect e)=>e switch
        {
            Effect.Antialias=>T("抗锯齿","ANTI-ALIAS"),
            Effect.Upscale=>T("超分辨率","UPSCALING"),
#if !UNITY_ANDROID || UNITY_EDITOR
            Effect.FrameGeneration=>T("插帧","FRAME GEN"),
            Effect.Scale when GraphicsSupport.Upscale(options)==7=>T("时域输出","MFX OUTPUT"),
#endif
            Effect.Scale=>T("渲染比例","RENDER SCALE"),
            Effect.NativeHud=>T("原生仪表","NATIVE HUD"),
            Effect.Adaptive=>T("动态分辨率","DYNAMIC SCALE"),
            Effect.Target=>T("动态目标","SCALE TARGET"),
            Effect.Reflection=>T("海面倒影","REFLECTIONS"),
            Effect.Cadence=>T("倒影间隔","MIRROR RATE"),
            Effect.Sky=>T("高空云层","HIGH CLOUDS"),
            Effect.Weather=>T("赛道天气","WEATHER"),
            Effect.Light=>T("立体光照","BOUNCE LIGHT"),
            Effect.Shadows=>T("阴影精度","SHADOW MAP"),
            Effect.Cascades=>T("阴影级联","CASCADES"),
            Effect.Range=>T("阴影距离","SHADOW RANGE"),
            Effect.Soft=>T("柔和阴影","PENUMBRA"),
            Effect.Contact=>T("接触阴影","CONTACT"),
            Effect.FarShadows=>T("远景阴影","FAR SHADOWS"),
            Effect.ShadowCache=>T("静态阴影缓存","SHADOW CACHE"),
            Effect.MirrorShadows=>T("倒影中的阴影","MIRROR SHADE"),
            Effect.ShadowBlend=>T("阴影平滑过渡","BLEND SHADOWS"),
            Effect.Occlusion=>T("环境遮蔽","OCCLUSION"),
            Effect.Indirect=>T("屏幕间接光","SCREEN GI"),
            Effect.SSR=>T("屏幕反射","SCREEN RAYS"),
            Effect.Probe=>T("环境探针","PROBES"),
            Effect.Waves=>T("波纹","RIPPLES"),
            Effect.Caustics=>T("水底焦散","CAUSTICS"),
            Effect.Transparency=>T("浅水通透","TRANSMISSION"),
            Effect.Refraction=>T("水下折射","REFRACTION"),
            Effect.Foam=>T("浪尖泡沫","WHITECAPS"),
            Effect.ShoreFoam=>T("岸边泡沫","SHORE FOAM"),
            Effect.OceanFFT=>T("频谱细浪","FFT WAVES"),
            Effect.WaterInteraction=>T("局部波场","LOCAL WAVES"),
            Effect.Wake=>T("艇后尾迹","WAKE"),
            Effect.Mist=>T("水雾","MIST"),
            Effect.Droplets=>T("飞溅水滴","SPLASH"),
            Effect.SprayCurtain=>T("转弯水幕","SIDE SPRAY"),
            Effect.GpuSpray=>T("显卡粒子","GPU SPRAY"),
            Effect.LensDrops=>T("镜头挂水","LENS DROPS"),
            Effect.GlassDrops=>T("座舱挂水","GLASS DROPS"),
            Effect.Wet=>T("动态湿润","WET SURFACE"),
            Effect.Hull=>T("艇体细节","HULL DETAIL"),
            Effect.Finish=>T("精细材质","PBR FINISH"),
            Effect.Heat=>T("喷口热浪","HEAT HAZE"),
            Effect.Motion=>T("动态模糊","MOTION BLUR"),
            Effect.Depth=>T("景深","FOCUS"),
            Effect.Flare=>T("镜头光斑","LENS FLARE"),
            Effect.Clouds=>T("体积云","VOLUME CLOUD"),
            Effect.CloudShadow=>T("云影","CLOUD SHADE"),
            Effect.Scattering=>T("大气散射","SCATTERING"),
            Effect.Beams=>T("体积光","LIGHT SHAFTS"),
            Effect.Fog=>T("空间雾","FOG"),
            Effect.Rain=>T("近景降雨","RAINFALL"),
            Effect.Lightning=>T("闪电","LIGHTNING"),
            Effect.Exposure=>T("明暗适应","ADAPTATION"),
            Effect.Bloom=>Preferences.Web?T("高光增强","HIGHLIGHTS"):T("泛光","BLOOM"),
            Effect.Grade=>T("电影调色","FILM LUT"),
            Effect.Tone=>T("色调映射","TONEMAP"),
            Effect.Fringe=>T("色差","FRINGE"),
            Effect.Grain=>T("胶片颗粒","GRAIN"),
            Effect.Vignette=>T("暗角","VIGNETTE"),
            Effect.Distort=>T("镜头畸变","DISTORTION"),
            Effect.Sharpen=>T("细节锐化","SHARPEN"),
            _=>T("恢复预设","RESET")
        };

#if UNITY_ANDROID && !UNITY_EDITOR
        static readonly string[] modes={"","2× MSAA","4× MSAA","","FXAA","SMAA"};
        static readonly string[] up={"","FSR 1"};
#else
        static readonly string[] modes={"","2× MSAA","4× MSAA","8× MSAA","FXAA","SMAA","TAA","SSAA"};
        static readonly string[] up={"","FSR 1","STP","FSR 2","DLSS","DLAA","MFX S","MFX T"};
#endif
        static readonly string[] scale={"","100%","67%","75%","85%","115%"};
        static readonly string[] rates={"","30","45","60","90","120","Hz"};
        static readonly string[] weatherZh={"","自动","晴","阴","小雨","大雨","海雾","雷暴","风暴","极光"};
        static readonly string[] weatherEn={"","AUTO","SUN","CLOUD","RAIN","HEAVY","FOG","THUNDER","STORM","AURORA"};

        string DetailValue(Effect e)
        {
            int v=options.Level(e);
            if(e==Effect.Range) return Preferences.ShadowMetres(v)+" m";
            if(v==0) return e==Effect.Scale || e==Effect.Target?T("自动","AUTO"):
                e==Effect.Cascades? "1":e==Effect.Cadence?T("每帧","FULL"):Toggle(false);
            return e switch
            {
                Effect.Antialias=>modes[v],
#if !UNITY_ANDROID || UNITY_EDITOR
                Effect.Upscale when !En && v==6=>"MFX 空间",
                Effect.Upscale when !En && v==7=>"MFX 时域",
#endif
                Effect.Upscale=>up[v],
                Effect.Scale=>scale[v],
                Effect.Target=>rates[v],
                Effect.Weather=>En?weatherEn[v]:weatherZh[v],
                Effect.Cascades=>(v+1).ToString(),
                Effect.Shadows=>(512<<v).ToString(),
#if !UNITY_ANDROID || UNITY_EDITOR
                Effect.Soft when v==2=>"PCSS",
#endif
                Effect.Soft=>"PCF",
                Effect.Occlusion=>v==3?T("视域","HORIZON"):"SSAO "+v,
                Effect.Cadence=>"1 / "+(v+1),
                Effect.Tone=>v==1?T("自然","NEUTRAL"):"ACES",
                _=>Preferences.MaxLevel(e)==1?Toggle(true):v==1?T("低","LOW"):v==2?T("中","MID"):T("高","HIGH")
            };
        }

        internal void SelectGroup(int group)
        {
            Group=(group+Categories.Length)%Categories.Length;
            Row=(int)Categories[Group][0];
        }

        internal void MoveChoice(int change)
        {
            var entries=Categories[Group];
            int k=System.Array.IndexOf(entries,(Effect)Row);
            int count=entries.Length+1;
            int next=((k<0?entries.Length:k)+count+change)%count;
            Row=next==entries.Length?(int)Effect.Count:(int)entries[next];
        }

        /// <summary>Keep the player's saved choice visible while explaining the effective shadow path.</summary>
        string ShadowStatus(Effect e)
        {
            var plan=ShadowPlan.Resolve(options);
            if(plan.Map==0) return T("实时阴影已关闭。请先开启阴影精度。","Shadows are off. Enable a shadow map first.");
            bool unavailable=CoastalShadows.AllocationFailed && plan.Reach>0;
            if(e is Effect.FarShadows or Effect.MirrorShadows or Effect.ShadowCache)
            {
                if(!plan.Supported) return T("设备仅支持近景实时阴影。","Only live shadows are available on this device.");
                if(unavailable) return T("静态阴影贴图建立失败，保留实时阴影。","Static shadow allocation failed. Live shadows remain active.");
                if(e==Effect.MirrorShadows)
                {
                    if(!options.Enabled(Effect.Reflection)) return T("先在显示中开启海面倒影。","Enable reflections under Display first.");
                    return plan.Mirror?T("倒影中保留固定景物的阴影。","Reflections include shadows from fixed scenery."):
                        T("倒影中的阴影已关闭。","Shadows in reflections are off.");
                }
                if(e==Effect.ShadowCache)
                {
                    if(plan.Far==0 && !plan.Mirror) return T("先开启远景阴影或倒影中的阴影。","Enable far shadows or shadows in reflections first.");
                    return plan.Cache?T("重复使用静态阴影，减少每帧开销。","Static shadows are reused across frames."):
                        T("每次更新都重新绘制较低精度的静态阴影。","Static shadows are redrawn at lower detail on each update.");
                }
            }
            if(e==Effect.ShadowBlend)
                return plan.Blend?T("阴影交界处平滑过渡。","Shadow boundaries blend smoothly."):
                    T("阴影平滑过渡未启用。","Shadow blending is inactive.");
            return T("实时 ","LIVE ")+plan.Range+" m  /  "+plan.Cascades+T(" 级"," BANDS")+"  /  "+plan.Map+
                T("    远景 ","    FAR ")+(!unavailable && plan.Far>0?plan.Far+" m":Toggle(false));
        }

        string EffectNote(Effect e)
        {
            if((e==Effect.FrameGeneration || e==Effect.NativeHud || e==Effect.Upscale || e==Effect.Antialias ||
                e==Effect.Scale || e==Effect.Target || e==Effect.Adaptive) &&
                GraphicsSupport.Note(options,e,En) is string note) return note;
            if(e is Effect.Shadows or Effect.Cascades or Effect.Range or Effect.FarShadows or
                Effect.ShadowCache or Effect.MirrorShadows or Effect.ShadowBlend) return ShadowStatus(e);
            if(e==Effect.Soft && !options.Enabled(Effect.Shadows)) return T("需要开启阴影精度。","Enable shadow maps first.");
#if !UNITY_ANDROID || UNITY_EDITOR
            if(e==Effect.Soft && options.Level(e)==2 &&
                UnityEngine.SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 &&
                UnityEngine.SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Direct3D12)
                return T("当前设备改用普通柔和阴影。","This device uses the regular soft shadow filter.");
#endif
            if(Preferences.Web && (e is Effect.Probe or Effect.Occlusion or Effect.Contact or Effect.SSR or
               Effect.Indirect or Effect.Flare or Effect.LensDrops or Effect.Sharpen or Effect.Exposure or
               Effect.Motion or Effect.Depth or Effect.Tone or Effect.Grade or Effect.Fringe or Effect.Grain or
               Effect.Vignette or Effect.Distort))
                return T("网页版已停用此效果，请在桌面版体验。","This effect is available in the desktop game.");
            if(Preferences.Web && (e==Effect.Refraction || e==Effect.Transparency || e==Effect.Heat))
                return T("网页使用轻量近似，不读取场景颜色。","The browser uses a lightweight approximation without a scene colour copy.");
            if(e==Effect.Cadence && !options.Enabled(Effect.Reflection)) return T("需要开启海面倒影。","Enable reflections first.");
            if((e==Effect.Lightning || e==Effect.Motion || e==Effect.Flare) && options.LessMotion)
                return T("减少镜头晃动时抑制该效果。","Reduced motion suppresses this effect.");
            if((e==Effect.Rain || e==Effect.Lightning) && options.Level(Effect.Weather)<1)
                return T("需要开启赛道天气。","Enable course weather first.");
            return null;
        }

        string Advice(Effect e)
        {
            if(EffectNote(e) is string message) return message;
            if(e==Effect.Count) return T("清除所有分组的单项设置。","Clear manual choices in all groups.");
            return Group switch
            {
                0=>T("黄点表示手动设置，切换画质时保留。","Yellow dots mark choices kept across presets."),
                1=>T("阴影距离控制近景。远处建筑可单独开启远景阴影。","Range sets live coverage. Use far shadows for distant buildings."),
                7=>T("环境反射和间接光在桥下和港口更明显。","Reflections and indirect light stand out under bridges and in ports."),
                2=>T("细浪、折射和波场只改变外观，关闭可减轻负载。","Waves and refraction add detail without changing handling."),
                3=>T("近景水滴与水幕可单独降低，保留前方视野。","Lower spray and droplets for a clearer racing line."),
                4=>T("景深与模糊建议拍照时使用。","Focus and blur work best in photos."),
                5=>T("云层与光束高档开销大。天气不改变比赛判定。","Clouds and shafts are costly. Weather is cosmetic."),
                _=>T("镜头效果作用于场景。原生仪表可保持文字清晰。","Use a native HUD to keep text independent of camera effects.")
            };
        }


        string TouchGraphics()
        {
            var sheet=touchOptions;
            var reset=sheet.Reset;
            var resetInk=ui.ExactHot(reset.x,reset.y,reset.width,reset.height)?Lime:Sky;
            marks.Draw(Mark.Replay,reset.x+20,reset.center.y,29,resetInk);
            ui.Text(T("恢复全部预设","RESET ALL"),reset.x+46,reset.center.y-15,23,resetInk,En,0,.6f,reset.width-50);
            ui.Text(Preset(options.Quality),reset.x+46,reset.center.y+15,21,Ice,false,0,.65f,reset.width-50);
            if(ui.ExactClick(reset.x,reset.y,reset.width,reset.height)) Choose(Op.Tune,(int)Effect.Count+1);

            for(int i=0;i<Categories.Length;i++)
                TouchTab(sheet.GroupBox(i),En?EnGroup[i]:ZhGroup[i],i==Group,Op.Display,3+i,true);
            var entries=Categories[Group];
            int first=sheet.Page*sheet.PerPage;
            for(int i=first;i<Min(first+sheet.PerPage,entries.Length);i++)
            {
                var e=entries[i];
                TouchSelector(sheet.RowBox(i),(int)e,EffectLabel(e),DetailValue(e),true,true,Preferences.MaxLevel(e)==1);
            }
            return EffectNote((Effect)Row)??T("点名称看说明，黄点表示单独设置。","Tap a name for details. Yellow dots mark manual settings.");
        }

        string GraphicsPanel()
        {
            if(ui.TouchUI) return TouchGraphics();
            float span=panelW-86,cell=span/Categories.Length;
            ui.Text(Preset(options.Quality),px+panelW-103,py+103,23,Sky,false,1,.7f,panelW*.29f);
            for(int i=0;i<Categories.Length;i++)
            {
                float x=px+43+i*cell;
                bool active=i==Group;
                ui.Rect(x,py+229,cell-3,40,active?Sky:C(0x15334c));
                ui.Text(En?EnGroup[i]:ZhGroup[i],x+cell*.5f-1,py+249,19,active?Ink:Ice,false,.5f,.26f,cell-9);
                if(ui.Click(x,py+228,cell,43)) Choose(Op.Display,3+i);
            }
            float w=(span-10)*.5f;
            var entries=Categories[Group];
            for(int i=0;i<entries.Length;i++)
            {
                var e=entries[i];int row=(int)e;
                float x=px+43+(i%2)*(w+10),y=py+306+(i/2)*55;
                bool hot=ui.Hot(x,y-26,w,52),on=options.Enabled(e);
                ui.Rect(x,y-25,w,50,hot?Over:Row==row?C(0x164664):C(0x0d2842));
                if(Row==row) ui.Rect(x,y-18,3,36,Lime);
                if(options.Pinned(e)) ui.Dot(x+12,y,3.2f,Lime,10);
                ui.Text(EffectLabel(e),x+20,y,21,hot?Sky:Milk,false,0,.15f,w*.503f-35);
                float hint=x+w*.503f;
                ui.Arc(hint,y,9,1,0,360,hot?Lime:Soft,18);
                ui.Text("i",hint,y,14,hot?Lime:Ice,false,.5f);
                float center=x+w*.80f-7;
                ui.Text(DetailValue(e),center,y,20,on?Sky:Soft,false,.5f,.14f,w*.40f-38);
                ui.Chevron(x+w-14,y,13,1,Ice,2.4f);
                ui.Chevron(x+w*.60f,y,13,-1,Ice,2.4f);
                if(ui.Click(x,y-26,w,52))
                {
                    Row=row;
                    if(ui.Pointer.x<x+w*.55f) Choose(Op.Guide,row);
                    else Choose(Op.Tune,(row+1)*(ui.Pointer.x<center-7?-1:1));
                }
            }
            float left=px+44,bottom=py+574;
            ui.Text(T("恢复全部预设","RESET ALL"),left+7,bottom,20,Row==(int)Effect.Count?Lime:Sky,false,0,.45f,span*.4f);
            if(ui.Click(left,bottom-20,span*.40f,40)) Choose(Op.Tune,(int)Effect.Count+1);
            ui.Text(T("点名称看说明","TAP NAME FOR INFO")+(Preferences.Android?"":"  /  I"),left+span*.48f,bottom,17,Ice,false,.5f,0,span*.38f);
            ui.Text(T("分组","GROUP")+"   "+(Group+1)+" / "+Categories.Length+(Preferences.Android?"":"    [  ]"),px+panelW-48,bottom,18,Soft,false,1,.6f,span*.39f);
            return Advice((Effect)Row);
        }
    }
}
