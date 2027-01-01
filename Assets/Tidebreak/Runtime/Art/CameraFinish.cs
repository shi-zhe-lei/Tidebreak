using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>Keep each optical effect inactive until requested. The colour strip is generated in linear space.</summary>
    internal sealed class CameraFinish : IDisposable
    {
        readonly Bloom bloom;
        readonly ColorLookup grade;
        readonly MotionBlur motion;
        readonly DepthOfField focus;
        readonly FilmGrain grain;
        readonly ChromaticAberration fringe;
        readonly LensDistortion warp;
        readonly Vignette vignette;
        Texture2D strip;
        int size;
        public bool Active {get;private set;}

        public CameraFinish(VolumeProfile stack)
        {
            bloom=stack.Add<Bloom>(); bloom.threshold.Override(1.16f);
            bloom.scatter.Override(.53f); bloom.highQualityFiltering.Override(false);
            bloom.tint.Override(new Color(1,.951f,.875f)); bloom.clamp.Override(6);
            grade=stack.Add<ColorLookup>();
            motion=stack.Add<MotionBlur>();
            focus=stack.Add<DepthOfField>();
            grain=stack.Add<FilmGrain>();
            fringe=stack.Add<ChromaticAberration>();
            warp=stack.Add<LensDistortion>();
            vignette=stack.Add<Vignette>();
        }

        Texture2D Film(int n)
        {
            if(strip && size==n) return strip;
            Dispose();
            size=n;
            strip=new Texture2D(n*n,n,TextureFormat.RGBA32,false,true)
                {name="Tide / copper and cyan",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[n*n*n];
            static float Curve(float v)=>v+.24f*v*(1-v)*(2*v-1);
            for(int b=0;b<n;b++) for(int g=0;g<n;g++) for(int r=0;r<n;r++)
            {
                float f=1f/(n-1),x=r*f,y=g*f,z=b*f;
                float luminance=x*.213f+y*.715f+z*.072f;
                float toe=(1-luminance)*(1-luminance),shoulder=luminance*luminance;
                pixels[r+n*(b+n*g)]=new Color(Curve(x)+.063f*shoulder,Curve(y)+toe*.021f,
                    Curve(z)+toe*.045f-shoulder*.056f,1);
            }
            strip.SetPixels32(pixels);strip.Apply(false,true);
            return strip;
        }

        public void Configure(Preferences p,int lutSize)
        {
            int Level(Effect e)=>Preferences.Web?0:p.Level(e);
            Active=false;
            bool On(Effect e)
            {
                bool active=Level(e)>0;
                Active|=active;
                return active;
            }
            if(bloom.active=On(Effect.Bloom))
            {
                bloom.intensity.Override(.07f+.10f*Level(Effect.Bloom));
                bloom.highQualityFiltering.Override(Level(Effect.Bloom)==3);
            }
            if(grade.active=On(Effect.Grade))
            {
                grade.texture.Override(Film(lutSize));grade.contribution.Override(.33f*Level(Effect.Grade));
            }
            else if(strip) { grade.texture.Override(null);Dispose(); }
            if(motion.active=!p.LessMotion && On(Effect.Motion))
            {
                motion.mode.Override(MotionBlurMode.CameraAndObjects);
                motion.intensity.Override(.13f*Level(Effect.Motion)); motion.clamp.Override(.018f);
            }
            if(focus.active=On(Effect.Depth))
            {
                int strength=Level(Effect.Depth);
                focus.mode.Override(DepthOfFieldMode.Gaussian);
                focus.gaussianStart.Override(112-strength*21);
                focus.gaussianEnd.Override(275-strength*50);
                focus.gaussianMaxRadius.Override(.46f*strength);
            }
            if(grain.active=On(Effect.Grain)) grain.intensity.Override(.16f*Level(Effect.Grain));
            if(fringe.active=On(Effect.Fringe)) fringe.intensity.Override(.14f*Level(Effect.Fringe));
            if(warp.active=On(Effect.Distort))
            {
                warp.intensity.Override(-.072f*Level(Effect.Distort));
                warp.scale.Override(1+.025f*Level(Effect.Distort));
            }
            if(vignette.active=On(Effect.Vignette))
            {
                vignette.intensity.Override(.10f*Level(Effect.Vignette));vignette.smoothness.Override(.38f);
            }
        }

        public void Dispose()
        {
            if(strip) SeaEffects.Release(strip);
            strip=null;
        }
    }
}
