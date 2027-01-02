using System;
using UnityEngine;

namespace Tidebreak
{
    /// <summary>Portable options only. The host stores three independent slots without applying them locally.</summary>
    internal sealed class MobileProfile
    {
        const string Prefix="M2.",Legacy="M1.",Digits="0123456789ABCDEF";
        const int LegacyEffects=61,Effects=(int)Effect.Count,Header=3+12+8;
        internal const string SlotPrefix="tb.mobile.options.v1.";
        internal int Quality,View;
        internal bool Muted;
        int music,fx,language,stats,bearings,skin,difficulty,overrides,values;
        bool lessMotion,hint;
        readonly int[] levels=new int[Effects];

        /// <summary>Capture a detached copy. Original mask bits matter even when explicit levels are absent.</summary>
        internal static string Pack(Preferences p)
        {
            var profile=new MobileProfile
            {
                Quality=p.Quality,View=p.View,Muted=p.Muted,music=p.Music,fx=p.Fx,language=p.Language,
                stats=p.Stats,lessMotion=p.LessMotion,hint=p.Hint,bearings=(int)p.Bearings,skin=p.Skin,
                difficulty=p.Class,overrides=p.GraphicsOverrides&8191,values=p.GraphicsValues&p.GraphicsOverrides&8191
            };
            if(p.GraphicsLevels!=null)
                Array.Copy(p.GraphicsLevels,profile.levels,Math.Min(p.GraphicsLevels.Length,Effects));
            Preferences.ClearImpactOverrides(profile.levels);
            return profile.Encode();
        }

        /// <summary>One hexadecimal digit per bounded value, four per legacy mask. No arbitrary strings.</summary>
        internal string Encode()
        {
            // Preserve the old wire format until an extended range or a new override is needed.
            bool extended=levels[(int)Effect.Range]>4;
            for(int i=LegacyEffects;i<Effects;i++) extended|=levels[i]!=0;
            int count=extended?Effects:LegacyEffects;
            var text=new char[Header+count];
            (extended?Prefix:Legacy).CopyTo(0,text,0,Prefix.Length);
            int pos=Prefix.Length;
            void Put(int n,int max)
            {
                if((uint)n>max) throw new ArgumentOutOfRangeException(nameof(n));
                text[pos++]=Digits[n];
            }
            void Mask(int n)
            {
                for(int shift=12;shift>=0;shift-=4) Put((n>>shift)&15,15);
            }
            Put(Quality,Preferences.Presets-1);Put(View,3);Put(Muted?1:0,1);
            Put(music,10);Put(fx,10);Put(language,1);Put(stats,2);Put(lessMotion?1:0,1);
            Put(hint?1:0,1);Put(bearings,2);Put(skin,5);Put(difficulty,Race.Master);
            Mask(overrides);Mask(values);
            for(int i=0;i<count;i++) Put(levels[i],Preferences.MaxLevel((Effect)i)+1);
            return new string(text);
        }

        /// <summary>Validate every field before making the profile available. Unknown versions fail closed.</summary>
        internal static bool TryRead(string text,out MobileProfile profile)
        {
            profile=null;
            if(text==null) return false;
            bool legacy=text.StartsWith(Legacy,StringComparison.Ordinal);
            int count=legacy?LegacyEffects:Effects;
            if(text.Length!=Header+count || !legacy && !text.StartsWith(Prefix,StringComparison.Ordinal)) return false;
            int pos=Prefix.Length;
            bool valid=true;
            int Next(int max)
            {
                int value=Digits.IndexOf(text[pos++]);
                if((uint)value>max) valid=false;
                return value;
            }
            int Mask()=>(Next(1)<<12)|(Next(15)<<8)|(Next(15)<<4)|Next(15);
            var item=new MobileProfile
            {
                Quality=Next(Preferences.Presets-1),View=Next(3),Muted=Next(1)!=0,
                music=Next(10),fx=Next(10),language=Next(1),stats=Next(2),lessMotion=Next(1)!=0,
                hint=Next(1)!=0,bearings=Next(2),skin=Next(5),difficulty=Next(Race.Master),
                overrides=Mask(),values=Mask()
            };
            if(!valid || (item.values&~item.overrides)!=0) return false;
            for(int i=0;i<count;i++) item.levels[i]=Next(legacy && i==(int)Effect.Range?4:Preferences.MaxLevel((Effect)i)+1);
            if(!valid) return false;
            Preferences.ClearImpactOverrides(item.levels);
            profile=item;
            return true;
        }

        /// <summary>Apply only on the receiving phone after pairing. Preserve other device and race data.</summary>
        internal void Apply(Preferences p)
        {
            p.Quality=Quality;p.View=View;p.Muted=Muted;
            p.Music=music;p.Fx=fx;p.Language=language;p.Stats=stats;
            p.LessMotion=lessMotion;p.Hint=hint;p.Bearings=(BearingMode)bearings;
            p.Skin=skin;p.Class=difficulty;
            p.GraphicsOverrides=overrides;p.GraphicsValues=values;
            p.ValidateGraphics();
            Array.Copy(levels,p.GraphicsLevels,Effects);
        }

        /// <summary>Host main thread only. A rejected upload never overwrites a previous slot.</summary>
        internal static void Save(int slot,string text)
        {
            if((uint)slot>=3 || !TryRead(text,out _)) return;
            PlayerPrefs.SetString(SlotPrefix+slot,text);
            PlayerPrefs.Save();
        }

        internal static string Load(int slot)
        {
            if((uint)slot>=3) return "";
            string text=PlayerPrefs.GetString(SlotPrefix+slot,"");
            return TryRead(text,out _)?text:"";
        }
    }
}
