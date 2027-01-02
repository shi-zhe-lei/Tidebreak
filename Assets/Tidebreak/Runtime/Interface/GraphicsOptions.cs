using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    // The first thirteen IDs read 1.7 bit masks. Further levels use an append-only integer table.
    internal enum Effect
    {
        Light,Shadows,Bloom,Antialias,Waves,Transparency,Foam,Reflection,Hull,
        Finish,Sky,Weather,Adaptive,Upscale,Scale,NativeHud,Target,Cadence,
        Cascades,Range,Soft,Contact,Occlusion,Indirect,SSR,Probe,Caustics,
        Refraction,ShoreFoam,OceanFFT,WaterInteraction,Wake,Mist,Droplets,SprayCurtain,GpuSpray,
        LensDrops,GlassDrops,Wet,Wear,Smoke,Heat,Motion,Depth,Flare,
        Clouds,CloudShadow,Scattering,Beams,Fog,Rain,Lightning,Exposure,Grade,
        Tone,Fringe,Grain,Vignette,Distort,Sharpen,FrameGeneration,
        FarShadows,ShadowCache,MirrorShadows,ShadowBlend,Count
    }

    internal sealed partial class Preferences
    {
        public int GraphicsOverrides,GraphicsValues;
        // Zero follows the preset. One explicitly disables an effect.
        public int[] GraphicsLevels=new int[(int)Effect.Count];
        internal static bool Web=>Application.platform==RuntimePlatform.WebGLPlayer;
        internal static bool Mac=>Application.platform==RuntimePlatform.OSXPlayer;
#if UNITY_ANDROID && !UNITY_EDITOR
        internal static bool Android=>true;
#else
        internal static bool Android=>false;
#endif
        internal const int Presets=5;
        static readonly int[] limits={1,3,3,7,3,1,3,3,3,3,1,9,1,7,5,1,6,3,3,10,2,3,3,3,3,3,3,3,1,3,3,3,3,3,3,1,3,1,3,1,1,1,3,3,3,3,3,3,3,3,3,1,3,3,2,3,3,3,3,3,1,1,1,1,1};
        // IDs 0–3 are saved by older games. Use a separate order for stepping through metres.
        static readonly int[] distances={30,50,95,145,80,160,200,280,300,400,600};
        static readonly int[] distanceOrder={0,1,4,2,3,5,6,7,8,9,10};
        internal static int ShadowMetres(int value)=>distances[Clamp(value,0,distances.Length-1)];
        internal static int MaxLevel(Effect e)=>(uint)e<(uint)Effect.Count?limits[(int)e]:0;

        // Preserve the saved IDs. Native phones only offer modes implemented by their renderer.
        static readonly int[] androidAA={0,1,2,4,5};
        internal static bool Selectable(Effect e,bool android)=>
            (uint)e<(uint)Effect.Count && e is not (Effect.Wear or Effect.Smoke) &&
            (!android || e!=Effect.FrameGeneration);

        /// <summary>Adapt imported desktop choices without rewriting their stored values.</summary>
        internal static int AndroidLevel(Effect e,int value)=>e switch
        {
            Effect.FrameGeneration=>0,
            Effect.Upscale=>value==1?1:0,
            Effect.Antialias=>value switch {3 or 7=>2,6=>4,_=>value},
            Effect.Soft=>Min(value,1),
            _=>value
        };

        internal static bool DefaultEffect(Effect effect,int quality,bool web,bool mac)=>
            Baseline(effect,quality,web,mac)>0;

        internal static int Baseline(Effect e,int q,bool web,bool mac)
        {
            bool portable=web || mac;
            int tier=Clamp(q-(portable && q==2?1:0),1,3);
            int shadowTier=Max(0,q-(web?2:mac?1:0));
            int value=e switch
            {
                Effect.Antialias=>q==0?0:q==1 || portable && q==2?1:2,
                Effect.Adaptive=>portable?1:0,
                Effect.Shadows or Effect.Cascades=>Min(shadowTier,3),
                Effect.Range=>web?shadowTier:shadowTier switch {1=>4,2=>5,3=>7,4=>9,_=>0},
                Effect.FarShadows or Effect.MirrorShadows=>!web && shadowTier>=2?1:0,
                Effect.ShadowCache or Effect.ShadowBlend=>1,
                Effect.Soft=>q>=3?1:0,
                Effect.Reflection=>q>=(portable?2:1)?tier:0,
                Effect.Cadence=>portable && q<=2?1:0,
                Effect.Weather=>q>0?1:0,
                Effect.Wear or Effect.Smoke=>1,
                Effect.Light or Effect.Foam or Effect.Waves or Effect.Sky or Effect.Caustics=>q>0?tier:0,
                Effect.Hull or Effect.Finish or Effect.Transparency or Effect.Wet or Effect.ShoreFoam=>q>=2?tier:0,
                Effect.Bloom=>q>=2?(q==2?1:2):0,
                Effect.Wake or Effect.Droplets or Effect.Mist or Effect.SprayCurtain=>tier,
                Effect.NativeHud=>1,
                Effect.Rain or Effect.Scattering or Effect.Fog=>q>=2?1:0,
                Effect.GlassDrops or Effect.Refraction or Effect.Heat or Effect.CloudShadow=>q>=3?1:0,
                Effect.Clouds or Effect.Beams or Effect.Probe or Effect.WaterInteraction=>q>=3?(q==4?2:1):0,
                Effect.Contact or Effect.Occlusion or Effect.Grade or Effect.Vignette or Effect.OceanFFT or
                    Effect.SSR or Effect.Indirect or Effect.Exposure or Effect.Flare or Effect.LensDrops=>q==4?1:0,
                Effect.Tone=>q==4?2:0,
                _=>0
            };
            return Min(MaxLevel(e),value);
        }

        // M1/M2 and player saves reserve these slots even though both effects are always active.
        internal static void ClearImpactOverrides(int[] levels)=>
            levels[(int)Effect.Wear]=levels[(int)Effect.Smoke]=0;

        internal void ValidateGraphics()
        {
            if(GraphicsLevels==null || GraphicsLevels.Length!=(int)Effect.Count)
                System.Array.Resize(ref GraphicsLevels,(int)Effect.Count);
            for(int i=0;i<GraphicsLevels.Length;i++)
                if((uint)GraphicsLevels[i]>MaxLevel((Effect)i)+1) GraphicsLevels[i]=0;
            ClearImpactOverrides(GraphicsLevels);
            GraphicsOverrides&=8191; GraphicsValues&=GraphicsOverrides;
        }

        internal bool Pinned(Effect e)
        {
            int i=(int)e;
            return Selectable(e,Android) &&
                ((GraphicsLevels!=null && i<GraphicsLevels.Length && GraphicsLevels[i]>0) ||
                 i<13 && (GraphicsOverrides & (1<<i))!=0);
        }

        internal int Level(Effect e)
        {
            int i=(int)e;
            if((uint)i>=(uint)Effect.Count) return 0;
            if(e is Effect.Wear or Effect.Smoke) return 1;
            int value;
            if(GraphicsLevels!=null && i<GraphicsLevels.Length && GraphicsLevels[i]>0)
                value=Min(MaxLevel(e),GraphicsLevels[i]-1);
            else
            {
                value=Android?AndroidGraphics.Baseline(e,Quality):Baseline(e,Quality,Web,Mac);
                if(i<13 && (GraphicsOverrides & (1<<i))!=0)
                    value=(GraphicsValues & (1<<i))==0?0:Max(1,value);
            }
            return Android?AndroidLevel(e,value):value;
        }

        internal bool Enabled(Effect e)=>Level(e)>0;

        /// <summary>Cycle in display order, skipping unsupported modes in either direction.</summary>
        internal static int NextLevel(Effect e,int old,int step,bool android)
        {
            if(android) old=AndroidLevel(e,old);
            if(step==0) return old>0?0:1;
            int[] order=e==Effect.Range?distanceOrder:android && e==Effect.Antialias?androidAA:null;
            int n=order!=null?order.Length:android && (e is Effect.Upscale or Effect.Soft)?2:MaxLevel(e)+1;
            int index=order!=null?System.Array.IndexOf(order,old):old;
            int next=(index+n+step%n)%n;
            return order!=null?order[next]:next;
        }

        /// <summary>Store selections independently, including explicit off. Zero step toggles for diagnostics.</summary>
        internal void ChangeEffect(int row,int step=0)
        {
            if(row==(int)Effect.Count)
            {
                GraphicsOverrides=GraphicsValues=0;
                GraphicsLevels=new int[(int)Effect.Count];
                return;
            }
            var e=(Effect)row;
            if(!Selectable(e,Android)) return;
            ValidateGraphics();
            int value=NextLevel(e,Level(e),step,Android);
            GraphicsLevels[row]=value+1;
            if(row>=13) return;
            int bit=1<<row;
            if(value!=0) GraphicsValues|=bit;
            else GraphicsValues&=~bit;
            GraphicsOverrides|=bit;
        }

        internal int BudgetGoal()
        {
            int hz=FrameCap;
            int target=Level(Effect.Target) switch {1=>30,2=>45,3=>60,4=>90,5=>120,6=>hz>0?hz:120,_=>60};
            return hz>0?Min(target,hz):target;
        }
    }
    /// <summary>Limit internal pixel cost on dense screens without changing the window or display mode.</summary>
    internal struct ResolutionBudget
    {
        float elapsed,sum,floor;
        int frames,headroom;
        public float Scale {get;private set;}
        public float Ceiling {get;private set;}

        internal static float NativeScale(int quality)=>quality switch {0=>.7f,1=>.87f,2=>1f,3=>1.15f,_=>1.25f};
        internal static float Maximum(int quality,int width,int height,bool adaptive)
        {
            float fixedScale=NativeScale(quality);
            if(!adaptive || width<2 || height<2) return fixedScale;
            float pixels=quality switch {0=>1_250_000,1=>1_850_000,2=>2_850_000,_=>4_500_000};
            return Clamp(Sqrt(pixels/width/height),.5f,fixedScale);
        }

        /// <summary>Limit the expensive temporal reconstruction itself on dense screens.
        /// A manual percentage controls its output. The HUD still uses the entire display.
        /// Keep a stable size for the session so short stalls cannot churn MetalFX history.</summary>
        internal static Vector2Int TemporalOutput(int width,int height,int quality,int scale)
        {
            if(width<8 || height<8) return new Vector2Int(width,height);
            float fraction=scale switch { 2=>.67f,3=>.75f,4=>.85f,_=>1f };
            if(scale==0 && quality<4)
            {
                float pixels=quality switch {0=>2_073_600,1=>2_800_000,2=>4_096_000,_=>5_760_000};
                fraction=Min(1,Sqrt(pixels/width/height));
            }
            if(fraction>=1) return new Vector2Int(width,height);
            return new Vector2Int(Max(8,RoundToInt(width*fraction)),Max(8,RoundToInt(height*fraction)));
        }

        public void Reset(float ceiling,int width=0,int height=0)
        {
            this=default;
            Scale=Ceiling=ceiling;
            // Keep distant gates legible with at least 720 scene pixels on the shorter
            // axis when the chosen preset allows it. Never enlarge a low preset.
            int shorter=Min(width,height);
            floor=Min(ceiling,Max(Max(.5f,ceiling*.72f),shorter>0?720f/shorter:0));
        }

        /// <summary>Ignore loading stalls. Lower after sustained misses and recover slowly to avoid oscillation.</summary>
        public bool Observe(float seconds,int cap,int targetHz=60)
        {
            if(seconds<=0 || seconds>.15f || Ceiling<=0) return false;
            float target=cap<=0?targetHz:Min(targetHz,cap);
            elapsed+=seconds;
            sum+=seconds*target;
            frames++;
            if(elapsed<1.25f) return false;
            float cost=sum/frames;
            float prior=Scale;
            elapsed=sum=0; frames=0;
            if(cost>1.115f)
            {
                Scale=Max(floor,Scale-.065f);
                headroom=0;
            }
            else if(cost<=1.025f)
            {
                if(++headroom>=4) { Scale=Min(Ceiling,Scale+.025f);headroom=0; }
            }
            else headroom=0;
            return !Approximately(Scale,prior);
        }
    }
}
