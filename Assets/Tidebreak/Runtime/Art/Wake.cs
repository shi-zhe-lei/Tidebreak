using System;
using System.Collections.Generic;
using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>One dynamic mesh for all hulls. UV bands explicitly separate spray, nozzles, foam and drops.</summary>
    internal sealed class Wake : IDisposable
    {
        const float Mist=0,Jet=2,Foam=4,Drop=6,Impact=8,Curtain=10,Soot=12;
        readonly Geo batch=new();
        readonly Mesh mesh=new Mesh{name="Spindrift and jets"};
        readonly Material material=Material("Spray");
        readonly Dictionary<Transform,WakePath> paths=new(6);
        readonly Vector4[] seeds=new Vector4[512];
        readonly Camera lens;
        readonly Transform parent;
        readonly MeshRenderer draw;
        Course course;
        float time;
        Coast coast;
        WakeField field;
        Plume plume;
        int wake=2,mist=2,drops=2,curtain=2,interaction,weather;
        bool gpu,showroom,quiet;
        Vector3 wind;
        Vector3 eye,right,up,travel,look;

        public Wake(Transform parent,Camera cam)
        {
            lens=cam; this.parent=parent;
            var r=new System.Random(97);
            for(int i=0;i<seeds.Length;i++)
                seeds[i]=new Vector4((float)r.NextDouble(),(float)r.NextDouble(),(float)r.NextDouble(),(float)r.NextDouble());
            mesh.MarkDynamic(); draw=Attach(parent,mesh,material,4);
        }

        /// <summary>Apply changes before Begin. Disabled simulation buffers never leak into subsequent heats.</summary>
        public void Configure(Preferences options,Coast scenery=null)
        {
            coast=scenery;
            quiet=options.LessMotion;
            weather=options.Level(Effect.Weather)-1;
            wake=options.Level(Effect.Wake);
            mist=options.Level(Effect.Mist);
            drops=options.Level(Effect.Droplets);
            curtain=options.Level(Effect.SprayCurtain);
            int level=options.Level(Effect.WaterInteraction);
            if(interaction!=level)
            {
                field?.Dispose();
                interaction=level;
                field=level>0?new WakeField(level):null;
            }
            bool useGpu=options.Enabled(Effect.GpuSpray) && (mist>0 || drops>0);
            if(useGpu) plume??=new Plume(parent);
            else if(plume!=null) { plume.Dispose();plume=null; }
            gpu=useGpu && plume.Supported;
        }

        /// <summary>Clear all contacts on a restart, even if the venue and cached meshes are reused.</summary>
        public void Reset(Course track)
        {
            course=track;
            field?.Reset();
            plume?.End();
            foreach(var path in paths.Values) path.Clear();
        }

        public void Begin(float elapsed,int quality,Vector2 current=default)
        {
            batch.Clear(); time=elapsed;showroom=false;
            field?.Begin();
            int scene=course?.Id??0;
            var direction=Atmosphere.Direction(scene);
            wind=V(direction.x,0,direction.y)*Atmosphere.Sample(weather,scene,time,false).Wind;
            travel=V(current.x,0,current.y);
            eye=lens.transform.position;right=lens.transform.right;up=lens.transform.up;look=lens.transform.forward;
        }

        void Billboard(Vector3 p,Vector3 a,Vector3 b,Color32 ink,float kind,float seed=0)
        {
            int first=batch.Points.Count;
            batch.Vertex(p-a-b,ink,kind,seed);   batch.Vertex(p+a-b,ink,kind+1,seed);
            batch.Vertex(p+a+b,ink,kind+1,seed+1);batch.Vertex(p-a+b,ink,kind,seed+1);
            batch.QuadIndex(first);
        }

        void Exhaust(Transform hull,int k,float speed,float boost)
        {
            float power=Clamp01(speed/80+boost*.48f);
            var f=hull.forward;
            var origin=hull.TransformPoint(V(k*1.64f,.067f,-3.99f));
            float drag=.65f+power*.48f+boost*.16f;
            var halo=new Color32(51,207,255,(byte)(130+power*114));
            Billboard(origin,right*(1.3f+boost*.88f),up*(1.28f+boost*.81f),halo,Jet);
            Billboard(origin-f*.16f,right*(.98f+boost*.57f),up*.10f,new Color32(105,219,255,132),Jet);
            float amount=Clamp01((speed-3)/48);
            if(amount<=.1f) return;
            float len=.64f+amount*.67f+boost*1.12f;
            for(int j=0;j<4;j++)
            {
                var nozzle=origin-f*(j*.43f+.12f)*len;
                float radius=(.58f-.102f*j)*drag;
                Billboard(nozzle,right*radius,up*radius,new Color32(141,238,255,(byte)(243-j*36)),Jet);
            }
            Billboard(origin-f*len*.99f,f*len*1.22f,hull.right*.51f,halo,Jet);
            Billboard(origin-f*len*.99f,f*len*1.22f,hull.up*.51f,halo,Jet);
        }

        // Wetness follows the depth of each runner, not the camera or the height of the boat's centre.
        float Wet(Vector3 foot,float centreLevel,float height,float load)
        {
            float surface=course!=null?course.Wave(foot,time):centreLevel;
            float touch=1-SmoothStep(0,1,InverseLerp(-.10f,.42f,foot.y-surface));
            return Clamp01(touch*load)*(1-InverseLerp(.04f,.56f,height));
        }

        /// <summary>Record the water pose even in bow view. The cockpit may use a separate stabilised rotation.</summary>
        public void Ship(Transform hull,float speed,float height,float steer,float boost,bool local,bool home,
                         float landing=0,Quaternion? waterPose=null,Pilot pilot=null)
        {
            var t=hull.position;
            if(!paths.TryGetValue(hull,out var path)) paths.Add(hull,path=new WakePath());
            var pose=waterPose??hull.rotation;
            var side=pose*Right;
            var across=V(side.x,0,side.z).normalized;
            var pivot=t+pose*V(0,-.74f,.22f);
            float drive=Clamp01((speed-2)/64+boost*.13f);
            float water=t.y-height-.64f;
            float load=(.85f+.15f*drive+landing*.54f)*InverseLerp(2,29,speed);
            var wet=new Vector2(Wet(pivot-side*1.95f,water,height,load*(1-steer*.24f)),
                                Wet(pivot+side*1.95f,water,height,load*(1+steer*.24f)));
            pivot.y=0;
            path.Observe(time,pivot+travel,across,wet,drive);

            field?.Contact(path,local);
            if(local) showroom=home;
            float distance=(t-eye).sqrMagnitude;
            if(distance>50_000 || Vector3.Dot(look,t-eye)<-1) return;
            if(gpu && path.Active) plume.Emit(path,local?2:distance<4_200?1:0,mist,drops,travel,home,landing);
            for(int k=-1;k<=1;k+=2)
            {
                if(path.Active)
                {
                    if(wake>0 && (local || distance<10_000)) Surface(path,k,local || distance<2_500?1:2);
                    if(curtain>0 && (local || distance<3_600)) Sheet(path,k,home,steer,landing);
                    if(!gpu)
                    {
                        int count=local?230:distance<4_200?52:12;
                        Spindrift(path,k,count,home,landing);
                    }
                }
                if(!home) Exhaust(hull,k,speed,boost);
            }
            // Composite soot in front of the hot jet and the much brighter foam.
            if(pilot!=null && distance<11_000 && pilot.Strike!=0)
                CollisionTrail(path,pilot,local);
        }

        // Shared vertices form a cross section from churn to the breaking crest and the outer swell.
        // U is the section coordinate; V is length travelled at emission, so texture detail stays on the water.
        void Surface(WakePath path,int k,int stride)
        {
            // Subdivide across the swell too. Long flat triangles cut through the crests in a high camera.
            const int inside=6,outside=3;
            int previous=-1;
            for(int i=-1;i<path.Count;i+=i<0?1:stride)
            {
                var s=i<0?path.Head:path.Tick(i);
                float age=path.Head.Time-s.Time;
                if(i>=0 && age<.0001f) continue;
                float d=path.Head.Metres-s.Metres;
                if(age>1.10f || d>62) break;
                float contact=k<0?s.Contact.x:s.Contact.y;
                float fade=(1-SmoothStep(0,1,InverseLerp(.10f,1.07f,age)))*(1-InverseLerp(36,59,d));
                float a=contact*fade*SmoothStep(0,1,Clamp01(d/1.7f))*(.37f+.21f*wake);
                float crest=1.94f+.093f*d+age*(2.6f+2*s.Drive);
                float outer=crest+.56f+Min(2.4f,.145f*d)+1.45f*age;
                float inner=Max(.12f,1.55f-.22f*d);
                var pos=s.Center-travel;
                var outward=s.Across*k;
                var data=new Color32((byte)(age*220),(byte)(s.Drive*255),(byte)(k<0?29:183),(byte)(a*255));
                int row=batch.Points.Count;
                for(int j=0;j<=inside+outside;j++)
                {
                    float u=j<=inside?j/(float)inside:(j-inside)/(float)outside;
                    float offset=j<=inside?Lerp(inner,crest,u):Lerp(crest,outer,u);
                    float width=j<=inside?.66f*u:.66f+.34f*u;
                    batch.Vertex(pos+outward*offset,data,Foam+width,s.Metres);
                }
                if(previous>=0 && (data.a>0 || batch.Colors[previous].a>0))
                    for(int j=0;j<inside+outside;j++)
                    {
                        int l=previous+j,r=row+j;
                        batch.Triangle(l,r,l+1); batch.Triangle(l+1,r,r+1);
                    }
                previous=row;
            }
        }

        // A broken sheet rolls up from the runner before separating into finer spray.
        // Samples are world-anchored, so the outside wall of a turn continues on its old heading.
        void Sheet(WakePath path,int k,bool home,float steer,float landing)
        {
            int previous=-1;
            int rows=4+curtain*3;
            const int segments=4;
            for(int j=0;j<=rows;j++)
            {
                float along=(float)j/rows;
                float age=along*(home?.32f:.16f);
                if(!path.TrySample(age,out var p)) break;
                float contact=k<0?p.Contact.x:p.Contact.y;
                float power=p.Drive*contact;
                float amount=power*(.55f+.31f*curtain)*(1+k*steer*.25f+landing*.36f);
                float crest=Sin(PI*along);
                float lift=crest*(.38f+.72f*power)*amount;
                float shear=Sin(p.Metres*1.82f+2*k)*.15f+Cos(p.Metres*3.44f)*.09f;
                var origin=p.Center-travel;
                float alpha=Clamp01(amount*crest*.66f);
                var data=new Color32((byte)(along*255),(byte)(power*255),(byte)(k<0?23:185),(byte)(alpha*255));
                int row=batch.Points.Count;
                for(int i=0;i<=segments;i++)
                {
                    float u=i/(float)segments;
                    float offset=1.89f+along*(.49f+.92f*p.Drive)+u*(.36f+.66f*along+shear);
                    var point=origin+p.Across*(offset*k);
                    point.y=.006f+u*(1.42f-.42f*u)*lift*(1+shear);
                    batch.Vertex(point,data,Curtain+u,p.Metres);
                }
                if(previous>=0 && (data.a>0 || batch.Colors[previous].a>0))
                    for(int i=0;i<segments;i++)
                    {
                        int l=previous+i,r=row+i;
                        batch.Triangle(l,r,l+1); batch.Triangle(l+1,r,r+1);
                    }
                previous=row;
            }
        }

        // Emit from past contact points. As the hull turns, droplets keep their original outward momentum.
        void Spindrift(WakePath path,int k,int count,bool home,float landing)
        {
            int mistCount=count*mist/3,dropCount=count*drops/3;
            for(int i=0;i<Max(mistCount,dropCount);i++)
            {
                var seed=seeds[i+(k+1)*121];
                bool mist=i%4==0;
                if(i>=(mist?mistCount:dropCount)) continue;
                float life=(.094f+seed.z*.154f)*(home?1.65f:1)*(mist?.73f:1);
                float phase=Repeat(time/life+seed.w,1);
                float age=life*phase;
                if(!path.TrySample(age,out var s)) continue;
                float wet=k<0?s.Contact.x:s.Contact.y;
                if(wet<.01f) continue;
                float force=(.38f+.62f*s.Drive)*(.44f+.56f*wet);
                var outward=s.Across*k;
                var ahead=V(-s.Across.z,0,s.Across.x);
                float spread=age*(7.1f+seed.y*(mist?12.4f:17.4f))*force;
                float along=.12f-seed.y*1.38f+age*(home?2:9+seed.y*23)*s.Drive;
                var center=s.Center-travel+outward*(1.98f+spread)+ahead*along;
                float rise=(.24f+seed.z*seed.z*1.13f)*(.72f+.73f*seed.x)*force;
                center.y=.045f+4*phase*(1-phase)*rise;
                float alpha=wet*Min(1,phase*9)*(1-phase*phase)*(.6f+.4f*s.Drive);
                if(mist)
                {
                    // Narrow, wind-sheared fans instead of round camera-facing clouds.
                    var plume=(outward*(.55f+seed.y*.5f)-ahead*1.15f+Up*(.65f-phase*.88f)).normalized;
                    var normal=Vector3.Cross(plume,look).normalized;
                    float size=(.14f+.13f*phase)*(.68f+seed.x*.78f)*force;
                    alpha*=1-phase*.66f;
                    Billboard(center,normal*size,plume*size*(1.75f+seed.z*.72f),new Color32(217,241,249,(byte)(alpha*111)),Mist,i*2);
                }
                else
                {
                    float size=(.006f+.014f*seed.x)*(.65f+.35f*force);
                    var axis=(outward*(.48f+seed.y)+Up*((1-2*phase)*1.62f)-ahead*(1.1f+seed.z)).normalized;
                    var across=Vector3.Cross(axis,look).normalized;
                    Billboard(center,across*size,axis*size*(1.5f+seed.y*2.15f+landing),
                        new Color32(225,250,255,(byte)(alpha*242)),Drop);
                }
            }
        }

        /// <summary>A brief crown at the landing point, separate from the moving runners.</summary>
        /// <summary>Detached puffs stay at the previous nozzle position through a turn.
        /// Damage sets the side and duration. Only spray is emitted for light glancing contacts.</summary>
        void CollisionTrail(WakePath path,Pilot pilot,bool local)
        {
            float side=Sign(pilot.Strike),force=Abs(pilot.Strike),since=pilot.StrikeAge;
            if(since<.34f && pilot.H<.85f)
            {
                // Ordinary water spray can be disabled independently of impact feedback.
                int fragments=Max(1,drops)*(local?13:6);
                for(int i=0;i<fragments;i++)
                {
                    var seed=seeds[i+106];
                    float age=since-seed.y*.096f;
                    float progress=age/(.14f+.17f*seed.z);
                    if(age<0 || progress>=1 || !path.TrySample(age,out var pose)) continue;
                    var rightSide=pose.Across*side;
                    var forward=V(-pose.Across.z,0,pose.Across.x);
                    float arc=seed.x*force;
                    var p=pose.Center-travel+rightSide*(2.22f+age*(seed.z-.66f)*9)+forward*(1.37f+age*pilot.V*.29f);
                    p.y=.22f+(1-progress)*progress*(1.8f+10*arc);
                    var axis=(Up*(1-2*progress)-forward*.54f-rightSide*.25f).normalized;
                    float radius=.008f+.032f*arc;
                    Billboard(p,Vector3.Cross(look,axis).normalized*radius,axis*radius*3.7f,
                        new Color32(218,245,255,(byte)(223*(1-progress))),Drop);
                }
            }
            float amount=pilot.SmokeLoad*(quiet?.68f:1);
            if(amount<=0) return;
            int count=local?43:21;
            for(int i=0;i<count;i++)
            {
                var seed=seeds[343+i];
                float life=.26f+.19f*seed.z;
                float phase=Repeat(time/life+seed.w,1);
                float age=phase*life;
                if(age>since || !path.TrySample(age,out var pose)) continue;
                var forward=V(-pose.Across.z,0,pose.Across.x);
                float spread=.32f+phase*1.44f;
                var p=pose.Center-travel+pose.Across*(side*(1.65f+phase*.53f)+(seed.x-.5f)*spread)
                    -forward*(3.26f+age*(2.3f-pilot.V*.74f))+wind*(age*age*13);
                p.y=1.39f+pilot.H+phase*(1.46f+seed.y*2.13f)+phase*phase*.74f;
                float radius=(.35f+.88f*phase)*(.76f+.51f*seed.x)*(.74f+.36f*force);
                float alpha=Min(1,phase*15)*(1-SmoothStep(0,1,phase))*amount;
                Billboard(p,right*radius,up*radius*1.14f,new Color32(255,255,255,(byte)(alpha*216)),Soot,2*i);
            }
        }

        public void Splash(Vector3 p,float strength)
        {
            if(strength<.01f) return;
            field?.Impact(p,strength);
            float age=1-strength;
            for(int i=0;i<drops*32;i++)
            {
                var v=seeds[i];
                float a=v.x*Tau;
                var ray=V(Cos(a),0,Sin(a));
                var pos=p+ray*(1.75f+age*(4+v.y*6));
                pos.y=v.z*8*age*strength;
                float size=.024f+v.w*.047f;
                Billboard(pos,right*size,(Up*(1-2*age)+ray*.75f)*size*3.3f,
                    new Color32(242,253,255,(byte)(216*strength)),Impact);
            }
        }

        public void End()
        {
            field?.End(time,travel,coast,showroom);
            plume?.End();
            draw.enabled=batch.Idx.Count>0;
            if(!draw.enabled) return;
            batch.Upload(mesh,false);
            var bounds=mesh.bounds;
            bounds.Expand(Up*2);
            mesh.bounds=bounds;
        }
        public void Dispose()
        {
            field?.Dispose();
            plume?.Dispose();
            SeaEffects.Release(mesh);
            SeaEffects.Release(material);
        }
    }
}
