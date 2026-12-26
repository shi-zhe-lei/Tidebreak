using System;
using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Tidebreak
{
    /// <summary>Analytic spray, jet plumes and wake lines. A pooled transparent mesh replaces per-droplet objects.</summary>
    internal sealed class Wake : IDisposable
    {
        readonly Geo batch=new();
        readonly Mesh mesh=new Mesh{name="Spindrift and jets"};
        readonly Material material=Material("Spray");
        readonly Vector4[] seeds=new Vector4[384];
        readonly Camera lens;
        float time;
        int level;
        Vector3 eye,right,up;
        readonly MeshRenderer draw;

        public Wake(Transform parent,Camera cam)
        {
            lens=cam;
            var r=new System.Random(97);
            for(int i=0;i<seeds.Length;i++)
                seeds[i]=new Vector4((float)r.NextDouble(),(float)r.NextDouble(),(float)r.NextDouble(),(float)r.NextDouble());
            mesh.MarkDynamic(); draw=Attach(parent,mesh,material,4);
        }

        public void Begin(float elapsed,int quality)
        {
            batch.Clear(); time=elapsed;level=quality;
            eye=lens.transform.position;right=lens.transform.right;up=lens.transform.up;
        }

        void Billboard(Vector3 p,Vector3 a,Vector3 b,Color32 ink)=>
            batch.Quad(p-a-b,p+a-b,p+a+b,p-a+b,ink);

        /// <summary>Expand the white V at sea level and shed a sheet of spray from each moving sponson.</summary>
        public void Ship(Transform hull,float speed,float height,float steer,float boost,bool local,bool home,float landing=0)
        {
            var t=hull.position; float distance=(t-eye).sqrMagnitude;
            if(distance>50_000 || Vector3.Dot(lens.transform.forward,t-eye)<-1) return;
            var x=hull.right; var f=hull.forward;
            float amount=Clamp01((speed-3)/48);
            float power=Clamp01(speed/80+boost*.48f);
            for(int k=-1;k<=1;k+=2)
            {
                var origin=hull.TransformPoint(V(k*1.64f,.067f,-3.99f));
                float drag=.65f+power*.48f+boost*.16f;
                if(!home)
                {
                    var halo=new Color32(51,207,255,(byte)(130+power*114));
                    Billboard(origin,right*(1.3f+boost*.88f),up*(1.28f+boost*.81f),halo);
                    Billboard(origin-f*.16f,right*(2.23f+boost*.93f),up*.13f,new Color32(105,219,255,217));
                    if(amount>.1f)
                    {
                        float len=.64f+amount*.67f+boost*1.12f;
                        for(int j=0;j<4;j++)
                        {
                            var nozzle=origin-f*(j*.43f+.12f)*len;
                            float radius=(.58f-.102f*j)*drag;
                            Billboard(nozzle,right*radius,up*radius,new Color32(141,238,255,(byte)(243-j*36)));
                        }
                        Billboard(origin-f*len*.99f,f*len*1.22f,x*.51f,halo);
                        Billboard(origin-f*len*.99f,f*len*1.22f,hull.up*.51f,halo);
                    }
                }
                float water=(1-SmoothStep(0,1,Clamp01(height/.94f)))*amount;
                if(water<=.015f) continue;
                float intensity=water*(.82f+Max(0,k*steer)*.73f+landing*.75f);
                int count=local ? (48+level*40) : distance<4_200?38:11;
                if(home) count+=48;
                for(int i=0;i<count;i++)
                {
                    var seed=seeds[(i+(k+1)*79)%seeds.Length];
                    float age=Repeat(time*(home?1.24f:2.13f)*(.63f+seed.z*.78f)+seed.w,1);
                    bool cloud=i%3==0;
                    float tail=age*(5.6f+seed.x*8.6f);
                    float lateral=2.12f+age*(1.48f+seed.y*3.12f)*intensity;
                    float arc=4*age*(1-age);
                    float y=-.52f+arc*(.16f+seed.z*seed.z*1.37f)*intensity;
                    var center=t+x*(lateral*k)+f*(.88f-seed.y*2.64f-tail);
                    center.y=t.y+y;
                    float fade=(1-age)*intensity*Min(1,age*9);
                    float size=cloud ? (.29f+.82f*age)*(.53f+seed.x) : .022f+seed.x*.046f;
                    var tint=new Color32(221,251,255,(byte)Clamp(fade*(cloud?219:360),0,240));
                    if(cloud)
                        Billboard(center,right*size*1.45f,up*size,tint);
                    else
                        Billboard(center,(right*.54f+up*.51f)*size,(-f*2.55f+x*k+up*(1-2*age))*size,tint);
                }
                if(local || distance<5_800)
                {
                    var color=new Color32(201,252,255,(byte)(144*water));
                    for(int i=0;i<22;i++)
                    {
                        float v=(i/22f)*20;
                        var p=t+x*(k*(2.06f+v*.31f))+f*(-v-.5f);
                        p.y-=.43f;
                        Billboard(p,x*(.51f+.055f*v),f*2.86f,color);
                    }
                }
            }
        }

        /// <summary>Brief directional spray from a landing or hard impact.</summary>
        public void Splash(Vector3 p,float strength)
        {
            if(strength<.01f) return;
            float age=1-strength;
            for(int i=0;i<62;i++)
            {
                var v=seeds[i];
                float a=v.x*Tau;
                var pos=p+V(Cos(a),0,Sin(a))*(1.75f+age*(4+v.y*6))+Up*(v.z*8*age*strength);
                Billboard(pos,right*.27f,up*.57f,new Color32(242,253,255,(byte)(201*strength)));
            }
        }
        public void End()
        {
            draw.enabled=batch.Points.Count>0;
            if(draw.enabled) batch.Upload(mesh,false);
        }
        public void Dispose()
        {
            Object.Destroy(mesh); Object.Destroy(material);
        }
    }
}
