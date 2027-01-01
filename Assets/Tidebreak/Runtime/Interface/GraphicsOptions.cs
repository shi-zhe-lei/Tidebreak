using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    // Ordinals are persisted as bits. Append choices here rather than renumbering saves.
    internal enum Effect
    {
        Light,Shadows,Bloom,Antialias,Waves,Transparency,Foam,Reflection,Hull,Finish,Sky,Weather,Adaptive,Count
    }

    internal sealed partial class Preferences
    {
        // Zeroed fields in an older profile mean "follow the preset" for every setting.
        public int GraphicsOverrides,GraphicsValues;
        internal static bool Web=>Application.platform==RuntimePlatform.WebGLPlayer;
        internal static bool Mac=>Application.platform==RuntimePlatform.OSXPlayer;

        internal static bool DefaultEffect(Effect effect,int quality,bool web,bool mac)
        {
            return effect switch
            {
                Effect.Light=>quality>=1,
                Effect.Shadows=>quality>=(web || mac?3:2),
                Effect.Reflection=>quality>=(web || mac?2:1),
                Effect.Antialias=>quality>=1,
                Effect.Foam=>quality>=1,
                Effect.Waves=>quality>=1,
                Effect.Transparency=>quality>=2,
                Effect.Hull=>quality>=2,
                Effect.Finish=>quality>=2,
                Effect.Bloom=>quality>=2,
                Effect.Sky=>quality>=1,
                Effect.Weather=>quality>=1,
                Effect.Adaptive=>mac || web,
                _=>false
            };
        }

        internal bool Pinned(Effect effect)=>(GraphicsOverrides & (1<<(int)effect))!=0;
        internal bool Enabled(Effect effect)=>Pinned(effect)?
            (GraphicsValues & (1<<(int)effect))!=0:DefaultEffect(effect,Quality,Web,Mac);

        /// <summary>A manual selection survives changes to the base preset. Reset releases all pins.</summary>
        internal void ChangeEffect(int row)
        {
            if(row==(int)Effect.Count) { GraphicsOverrides=GraphicsValues=0;return; }
            if((uint)row>=(uint)Effect.Count) return;
            int bit=1<<row;
            if(Enabled((Effect)row)) GraphicsValues&=~bit;
            else GraphicsValues|=bit;
            GraphicsOverrides|=bit;
        }
    }

    /// <summary>Limit internal pixel cost on dense screens without changing the window or display mode.</summary>
    internal struct ResolutionBudget
    {
        float elapsed,sum,floor;
        int frames,headroom;
        public float Scale {get;private set;}
        public float Ceiling {get;private set;}

        internal static float NativeScale(int quality)=>quality switch {0=>.7f,1=>.87f,2=>1f,_=>1.15f};
        internal static float Maximum(int quality,int width,int height,bool adaptive)
        {
            float fixedScale=NativeScale(quality);
            if(!adaptive || width<2 || height<2) return fixedScale;
            float pixels=quality switch {0=>1_250_000,1=>1_850_000,2=>2_850_000,_=>4_500_000};
            return Clamp(Sqrt(pixels/width/height),.5f,fixedScale);
        }

        public void Reset(float ceiling,int width=0,int height=0)
        {
            this=default;
            Scale=Ceiling=ceiling;
            // HUD and scene share a target. Preserve at least 720 pixels on the shorter
            // axis when the chosen preset allows it. Never enlarge a low preset.
            int shorter=Min(width,height);
            floor=Min(ceiling,Max(Max(.5f,ceiling*.72f),shorter>0?720f/shorter:0));
        }

        /// <summary>Ignore loading stalls. Lower after sustained misses and recover slowly to avoid oscillation.</summary>
        public bool Observe(float seconds,int cap)
        {
            if(seconds<=0 || seconds>.15f || Ceiling<=0) return false;
            float target=cap<=0?60:Min(60,cap);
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
