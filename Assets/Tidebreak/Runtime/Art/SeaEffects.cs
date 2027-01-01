using System;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Tidebreak
{
    /// <summary>Owns the optional wind spectrum and sea material inputs. The camera owner requests URP copies.</summary>
    internal sealed class SeaEffects : IDisposable
    {
        static readonly int Ocean=Shader.PropertyToID("_Ocean"),Optics=Shader.PropertyToID("_SeaOptics"),
            Spectrum=Shader.PropertyToID("_WindSpectrum"),Wind=Shader.PropertyToID("_SeaWind");
        WindSpectrum waves;
        int tier,venue=-1;
        Texture2D tile;
        float next=float.NegativeInfinity;
        bool reduced;

        public void Configure(Preferences options,int detail)
        {
            int refraction=options.Level(Effect.Refraction);
            bool shore=options.Enabled(Effect.ShoreFoam),clear=options.Enabled(Effect.Transparency);
            bool depth=!Preferences.Web && (clear || shore || refraction>0);
            Shader.SetGlobalVector(Ocean,new Vector4(options.Level(Effect.Waves),depth?1:0,
                options.Level(Effect.Foam),clear?1:0));
            Shader.SetGlobalVector(Optics,new Vector4(options.Level(Effect.Caustics),shore?1:0,
                Preferences.Web?0:refraction,Preferences.Web?refraction:0));
            int level=options.Level(Effect.OceanFFT);
            reduced=options.LessMotion;
            if(level==tier) return;
            ReleaseTile();
            tier=level;
        }

        /// <summary>Field evaluation uses absolute race time so seeking or pausing cannot accelerate the waves.</summary>
        public void Frame(float t,int scene,bool moored)
        {
            Vector2 wind=Atmosphere.Direction(scene);
            if(tier>0)
            {
                if(waves==null || scene!=venue)
                {
                    venue=scene;
                    waves=new WindSpectrum(tier,wind,scene);
                    next=float.NegativeInfinity;
                    if(!tile)
                        tile=new Texture2D(waves.Size,waves.Size,TextureFormat.RGBA32,false,true)
                        {name="Wind / inverse Fourier field",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
                }
                float interval=tier==1?1f/24:tier==2?1f/36:1f/48;
                if(t>=next || t<next-interval-.00001f)
                {
                    waves.Evaluate(t);
                    tile.SetPixels32(waves.Pixels);
                    tile.Apply(false,false);
                    next=t+interval;
                }
                Shader.SetGlobalTexture(Spectrum,tile);
            }
            float gain=(moored?.46f:1)*(reduced?.58f:1)*CourseSpec.SeaState(scene);
            Shader.SetGlobalVector(Wind,new Vector4(wind.x,wind.y,tier>0?gain:0,1f/WindSpectrum.Period));
        }

        internal static void Release(Object item)
        {
            if(!item) return;
            if(Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }

        void ReleaseTile()
        {
            Shader.SetGlobalVector(Wind,Vector4.zero);
            Shader.SetGlobalTexture(Spectrum,null);
            Release(tile);
            tile=null;
            waves=null;
        }

        public void Dispose()
        {
            tier=0;
            ReleaseTile();
            Shader.SetGlobalVector(Ocean,Vector4.zero);
            Shader.SetGlobalVector(Optics,Vector4.zero);
        }
    }

    /// <summary>A periodic Phillips spectrum, evaluated using a two-dimensional radix-2 inverse FFT.
    /// A small CPU tile works on WebGL and Metal without compute support or texture readback.</summary>
    internal sealed class WindSpectrum
    {
        // Exactly fifty periods per kilometre. The showroom wraps its scrolling surface at that distance.
        internal const float Period=20;
        internal readonly int Size;
        internal readonly Color32[] Pixels;
        readonly Vector2[] seed,field,roots;
        readonly float[] frequencies;
        readonly int[] reverse;
        readonly float gain;

        public WindSpectrum(int tier,Vector2 wind,int scene)
        {
            Size=tier<3?32:64;
            int count=Size*Size;
            Pixels=new Color32[count];
            seed=new Vector2[count];
            field=new Vector2[count];
            frequencies=new float[count];
            roots=new Vector2[Size/2];
            reverse=new int[Size];
            for(int i=0;i<Size;i++)
            {
                reverse[i]=(reverse[i>>1]>>1)|((i&1)*(Size/2));
                if(i<Size/2) roots[i]=new Vector2(Cos(2*PI*i/Size),Sin(2*PI*i/Size));
            }
            var random=new System.Random(4_081+scene*97);
            float energy=0;
            float fetch=3.8f*CourseSpec.SeaState(scene);
            for(int j=0,n=0;j<Size;j++) for(int i=0;i<Size;i++,n++)
            {
                // Suppress the unpaired Nyquist bands and DC before evaluating 1/k^4.
                if(i==Size/2 || j==Size/2 || n==0) continue;
                var k=new Vector2(i>Size/2?i-Size:i,j>Size/2?j-Size:j)*(2*PI/Period);
                float k2=k.sqrMagnitude;
                float cosine=Vector2.Dot(wind,k)/Sqrt(k2);
                float direction=(.04f+.96f*cosine*cosine)*(cosine<0?.13f:1);
                float power=direction*Exp(-1/(k2*fetch*fetch)-k2*.019f)/(k2*k2);
                float phase=(float)random.NextDouble()*2*PI;
                float length=Sqrt(-2*Log(Max(.000001f,(float)random.NextDouble()))*power);
                seed[n]=new Vector2(Cos(phase)*length,Sin(phase)*length);
                frequencies[n]=Sqrt(9.81f*Sqrt(k2));
                energy+=length*length;
            }
            // Set the RMS displacement here, incorporating the transform's normalization.
            gain=(tier==1?.028f:tier==2?.046f:.068f)/Sqrt(2*energy);
        }

        /// <summary>Hermitian pairs keep the spatial displacement real after both inverse transforms.</summary>
        internal void Evaluate(float t)
        {
            int size=Size,mask=size-1;
            for(int y=0,n=0;y<size;y++) for(int x=0;x<size;x++,n++)
            {
                int partner=((-y)&mask)*size+((-x)&mask);
                if(partner<n) continue;
                float phase=frequencies[n]*t;
                float c=Cos(phase)*gain,s=Sin(phase)*gain;
                var a=seed[n];var b=seed[partner];
                float real=(a.x+b.x)*c+(a.y+b.y)*s;
                float imag=(a.y-b.y)*c-(a.x-b.x)*s;
                field[n]=new Vector2(real,imag);
                field[partner]=new Vector2(real,-imag);
            }
            for(int j=0;j<size;j++) Inverse(j*size,1);
            for(int i=0;i<size;i++) Inverse(i,size);
            float derivative=.5f*size/Period;
            for(int y=0,n=0;y<size;y++) for(int x=0;x<size;x++,n++)
            {
                float l=field[y*size+((x-1)&mask)].x,r=field[y*size+((x+1)&mask)].x;
                float u=field[((y-1)&mask)*size+x].x,d=field[((y+1)&mask)*size+x].x;
                float h=field[n].x;
                Pixels[n]=new Color32(Pack((r-l)*derivative),Pack((d-u)*derivative),Pack(h),
                    Pack((4*h-l-r-u-d)*derivative*derivative));
            }
        }

        static byte Pack(float x)=>(byte)Clamp(128+x*400,0,255);

        // The same butterflies operate horizontally or vertically. The lookup tables never change per frame.
        void Inverse(int start,int stride)
        {
            for(int i=1;i<Size;i++)
            {
                if(reverse[i]<=i) continue;
                int a=start+i*stride,b=start+reverse[i]*stride;
                var tmp=field[a];field[a]=field[b];field[b]=tmp;
            }
            for(int span=1;span<Size;span*=2)
            {
                int step=Size/(2*span);
                for(int i=0;i<Size;i+=span*2) for(int k=0;k<span;k++)
                {
                    int a=start+(i+k)*stride,b=a+span*stride;
                    var w=roots[k*step];var v=field[b];var u=field[a];
                    float real=v.x*w.x-v.y*w.y,imag=v.x*w.y+v.y*w.x;
                    field[a]=new Vector2(u.x+real,u.y+imag);
                    field[b]=new Vector2(u.x-real,u.y-imag);
                }
            }
        }

        internal Vector2 Sample(int index)=>field[index];
    }
}
