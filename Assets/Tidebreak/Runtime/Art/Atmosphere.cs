using System;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Tidebreak
{
    /// <summary>Deterministic coastal fronts. Rendering receives wind and rain, the simulation does not.</summary>
    internal sealed class Atmosphere : IDisposable
    {
        internal readonly struct Front
        {
            public readonly Vector4 Climate;
            public readonly float Wind,Aurora;
            public Front(float cloud,float rain,float fog,float wind,float thunder=0,float aurora=0)
            {
                Climate=new Vector4(cloud,rain,fog,thunder);
                Wind=wind;
                Aurora=aurora;
            }
        }

        // UI order: clear, overcast, drizzle, rain, fog, thunder, storm, aurora.
        static readonly Front[] Presets={
            default,
            new Front(.16f,0,.035f,.22f),
            new Front(.83f,0,.24f,.38f),
            new Front(.73f,.28f,.34f,.34f),
            new Front(.92f,.86f,.52f,.64f),
            new Front(.64f,0,1,.12f),
            new Front(.89f,.72f,.42f,.76f,1),
            new Front(1,1,.68f,1,.76f),
            new Front(.21f,0,.06f,.31f,0,1)
        };
        static readonly int[,] Routes={
            {1,2,1,1},{1,2,3,1},{8,8,2,8},{5,3,2,5},{3,4,7,2},{2,6,4,1}
        };

        static readonly int ClimateId=Shader.PropertyToID("_Climate"),WindId=Shader.PropertyToID("_WeatherWind"),
            FlowId=Shader.PropertyToID("_WeatherFlow"),AirId=Shader.PropertyToID("_AirTiers"),
            DetailId=Shader.PropertyToID("_FrontDetail");
        readonly Transform parent;
        MeshRenderer rain;
        Mesh streaks;
        Material drops;
        int count,route=-1;
        float last,clock,travel;
        public Atmosphere(Transform parent)=>this.parent=parent;

        /// <summary>Horizontal wind in world XZ, shared with the surface spectrum and spray.</summary>
        internal static Vector2 Direction(int scene)=>(scene switch
        {
            0=>new Vector2(.86f,.50f),1=>new Vector2(-.94f,.34f),2=>new Vector2(.56f,-.83f),
            3=>new Vector2(-.74f,-.67f),4=>new Vector2(-.31f,.95f),_=>new Vector2(.98f,-.2f)
        }).normalized;

        /// <summary>Hold each front for 32 seconds, then crossfade for 13. Lightning is one soft local pulse.</summary>
        internal static Front Sample(int selector,int scene,float t,bool flashes)
        {
            if(selector<0 || selector>=Presets.Length) return default;
            scene=Clamp(scene,0,Routes.GetLength(0)-1);
            float phase=Repeat(t,180)/45;
            int segment=Min((int)phase,3);
            float blend=selector==0?SmoothStep(0,1,((phase-segment)*45-32)/13):0;
            var a=Presets[selector==0?Routes[scene,segment]:selector];
            var b=Presets[selector==0?Routes[scene,(segment+1)%4]:selector];
            Vector4 c=Vector4.Lerp(a.Climate,b.Climate,blend);
            float pulse=flashes?1-SmoothStep(0,1,Abs(Repeat(t+scene*2,15)-7)/.56f):0;
            return new Front(c.x,c.y,c.z,Lerp(a.Wind,b.Wind,blend),c.w*pulse,Lerp(a.Aurora,b.Aurora,blend));
        }

        /// <summary>Advect the layers continuously through weather changes. Reset the origin when switching venues.</summary>
        public void Frame(float t,int scene,bool lessMotion,bool moored,int selector,int clouds,int beams,
            int fog,int scattering,int shadows,int rain,bool lightning)
        {
            var front=Sample(selector,scene,t,lightning && !lessMotion && !moored);
            var direction=Direction(scene);
            float rate=lessMotion?.2f:1f;
            if(route!=scene || t<last || t-last>1)
            {
                clock=t*rate;
                travel=clock*front.Wind;
                route=scene;
            }
            else
            {
                float step=(t-last)*rate;
                clock+=step;
                travel+=front.Wind*step;
            }
            last=t;
            Shader.SetGlobalVector(ClimateId,front.Climate);
            Shader.SetGlobalVector(WindId,new Vector4(direction.x,direction.y,front.Wind,clock));
            Shader.SetGlobalVector(FlowId,new Vector4(direction.x*travel,direction.y*travel,moored?1:0,front.Aurora));
            Shader.SetGlobalVector(AirId,new Vector4(clouds,beams,fog,scattering));
            Shader.SetGlobalVector(DetailId,new Vector4(shadows,rain,selector>=0?1:0,lessMotion?.55f:1f));
            SetRain(moored || front.Climate.y<.01f?0:rain);
        }

        internal static int DropCount(int tier)=>tier switch {1=>600,2=>1_360,3=>2_640,_=>0};

        // Seeds and corners are static. Only the selected density changes the submitted index range.
        void SetRain(int tier)
        {
            int desired=DropCount(tier);
            if(count==desired) return;
            count=desired;
            if(!rain)
            {
                streaks=RainMesh();
                drops=Geo.Material("WeatherRain");
                rain=Geo.Attach(parent,streaks,drops,4); // Excluded by the reflection camera.
            }
            rain.enabled=desired>0;
            if(!rain.enabled) return;
            var range=streaks.GetSubMesh(0);
            range.indexCount=desired*6;
            streaks.SetSubMesh(0,range,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        }

        static Mesh RainMesh()
        {
            int n=DropCount(3);
            var seed=new Vector3[n*4];
            var corners=new Vector2[n*4];
            var triangles=new int[n*6];
            var random=new System.Random(10_927);
            for(int i=0;i<n;i++)
            {
                var position=new Vector3((float)random.NextDouble(),(float)random.NextDouble(),(float)random.NextDouble());
                int v=i*4,k=i*6;
                seed[v]=seed[v+1]=seed[v+2]=seed[v+3]=position;
                corners[v]=new Vector2(-1,-1);corners[v+1]=new Vector2(1,-1);
                corners[v+2]=new Vector2(1,1);corners[v+3]=new Vector2(-1,1);
                triangles[k]=v;triangles[k+1]=v+1;triangles[k+2]=v+2;
                triangles[k+3]=v;triangles[k+4]=v+2;triangles[k+5]=v+3;
            }
            return new Mesh {name="Wind-driven rain",vertices=seed,uv=corners,triangles=triangles,
                bounds=new Bounds(Vector3.zero,Vector3.one*20_000)};
        }

        static void Release(Object value)
        {
            if(!value) return;
            if(Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }

        public void Dispose()
        {
            if(rain) Release(rain.gameObject);
            Release(streaks);
            Release(drops);
        }
    }
}
