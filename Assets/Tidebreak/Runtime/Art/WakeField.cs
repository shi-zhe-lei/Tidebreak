using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>A small world-space wave grid. Running it at fixed time steps lets wakes from different
    /// boats interfere and rebound from scenery without feeding any force back to the simulation.</summary>
    internal sealed class WakeField : IDisposable
    {
        const float Step=1f/30,Cell=.58f;
        static readonly int Region=Shader.PropertyToID("_WakeRegion"),Field=Shader.PropertyToID("_WakeField");
        readonly WakePath[] sources=new WakePath[6];
        readonly Color32[] pixels;
        readonly int size,tier;
        readonly float[] scratch;
        readonly byte[] wall,wallBuffer;
        float[] current,previous;
        Texture2D texture;
        WakePath owner;
        int left,bottom,count,probe;
        float tick=float.NegativeInfinity,lastImpact=float.NegativeInfinity;
        Vector3 impulse;
        float power;
        internal int Size=>size;

        public WakeField(int quality)
        {
            tier=quality;
            size=quality==1?64:quality==2?96:128;
            current=new float[size*size];
            previous=new float[current.Length];
            scratch=new float[current.Length];
            wall=new byte[current.Length];
            wallBuffer=new byte[current.Length];
            pixels=new Color32[current.Length];
        }

        public void Begin()
        {
            count=0;
            owner=null;
            power=0;
        }

        public void Contact(WakePath path,bool local)
        {
            if(count<sources.Length) sources[count++]=path;
            if(local) owner=path;
        }

        public void Impact(Vector3 point,float strength)
        {
            if(strength>power) { power=strength; impulse=point; }
        }

        public void Reset()
        {
            Begin();
            tick=lastImpact=float.NegativeInfinity;
            Array.Clear(current,0,current.Length);
            Array.Clear(previous,0,previous.Length);
            Array.Clear(wall,0,wall.Length);
            Disable();
        }

        internal static void Disable()
        {
            Shader.SetGlobalVector(Region,Vector4.zero);
            Shader.SetGlobalTexture(Field,null);
        }

        /// <summary>Scroll whole cells. Both time slices and the boundary move by precisely the same amount.</summary>
        internal void Recenter(Vector3 focus)
        {
            int x=RoundToInt(focus.x/Cell)-size/2,z=RoundToInt(focus.z/Cell)-size/2;
            int dx=x-left,dz=z-bottom;
            if(dx==0 && dz==0) return;
            left=x;bottom=z;
            // Only copy the interior. A newly exposed rim cannot pin a displaced crest.
            int width=size-2-Abs(dx),height=size-2-Abs(dz);
            void Scroll(Array array,Array buffer)
            {
                Array.Clear(buffer,0,buffer.Length);
                if(width>0 && height>0)
                {
                    int dst=size+1+Max(0,-dx)+Max(0,-dz)*size;
                    int src=size+1+Max(0,dx)+Max(0,dz)*size;
                    for(int j=0;j<height;j++,dst+=size,src+=size) Array.Copy(array,src,buffer,dst,width);
                }
                Array.Copy(buffer,array,array.Length);
            }
            Scroll(current,scratch);
            Scroll(previous,scratch);
            Scroll(wall,wallBuffer);
        }

        // Throw out the old near field on a seek. In the menu the apparent current scrolls underneath the boat.
        public void End(float time,Vector3 travel,Coast coast,bool showroom)
        {
            if(owner==null)
            {
                if(!float.IsNegativeInfinity(tick)) Reset();
                return;
            }
            if(time<tick-.0001f || time>tick+.18f)
            {
                Array.Clear(current,0,current.Length);
                Array.Clear(previous,0,previous.Length);
                Array.Clear(wall,0,wall.Length);
                tick=time-Step;
                lastImpact=float.NegativeInfinity;
            }
            if(power>.12f && time-lastImpact>.52f)
            {
                Recenter(owner.Head.Center);
                Disturb(impulse+travel,.26f*power,true);
                lastImpact=time;
                tick=Min(tick,time-Step);
            }
            bool changed=false;
            while(tick+Step<=time+.00001f)
            {
                tick+=Step;
                float age=Max(0,time-tick);
                if(!owner.TrySample(age,out var focus)) focus=owner.Head;
                Recenter(focus.Center);
                if(coast!=null && !showroom && tier>1 && (probe++&1)==0)
                    Probe(coast,focus,((probe>>1)&1)==0?1:-1);
                for(int i=0;i<count;i++)
                {
                    if(!sources[i].TrySample(age,out var p)) continue;
                    if(Abs(p.Center.x-focus.Center.x)>size*Cell*.55f || Abs(p.Center.z-focus.Center.z)>size*Cell*.55f) continue;
                    float powerPerFoot=.023f+.039f*p.Drive;
                    if(p.Contact.x>.02f) Disturb(p.Center-p.Across*1.95f,p.Contact.x*powerPerFoot,false);
                    if(p.Contact.y>.02f) Disturb(p.Center+p.Across*1.95f,p.Contact.y*powerPerFoot,false);
                }
                Integrate();
                changed=true;
            }
            if(changed || !texture) Publish();
            Shader.SetGlobalTexture(Field,texture);
            Shader.SetGlobalVector(Region,new Vector4((left-.5f)*Cell-travel.x,(bottom-.5f)*Cell-travel.z,
                1/(size*Cell),.58f+.2f*tier));
        }

        // Query visible solid faces at the waterline. Alternating the two sides bounds geometry queries to 15 Hz.
        void Probe(Coast coast,WakePath.Point p,float sign)
        {
            var start=p.Center+Vector3.up*.26f;
            var axis=p.Across*sign;
            float high=Min(size*.45f*Cell,25);
            if(!coast.Blocked(start,start+axis*high)) return;
            float low=0;
            for(int i=0;i<6;i++)
            {
                float mid=(low+high)*.5f;
                if(coast.Blocked(start,start+axis*mid)) high=mid;
                else low=mid;
            }
            var contact=start+axis*high;
            var tangent=new Vector3(-axis.z,0,axis.x);
            for(int i=-14;i<=14;i++) Boundary(contact+tangent*(i*Cell*.48f));
        }

        internal void Boundary(Vector3 p)
        {
            int x=RoundToInt(p.x/Cell)-left,z=RoundToInt(p.z/Cell)-bottom;
            if(x<=0 || z<=0 || x>=size-1 || z>=size-1) return;
            int n=x+z*size;
            wall[n]=1;
            current[n]=previous[n]=0;
        }

        /// <summary>A negative pressure centre and positive shoulder produce an outward travelling crown.</summary>
        internal void Disturb(Vector3 p,float amount,bool landing)
        {
            float cx=p.x/Cell-left,cz=p.z/Cell-bottom;
            int r=landing?6:2;
            if(cx<-r || cz<-r || cx>size+r || cz>size+r) return;
            int x=RoundToInt(cx),z=RoundToInt(cz);
            for(int j=Max(z-r,1);j<=Min(z+r,size-2);j++)
                for(int i=Max(x-r,1);i<=Min(x+r,size-2);i++)
                {
                    int n=i+j*size;
                    if(wall[n]!=0) continue;
                    float d=((i-cx)*(i-cx)+(j-cz)*(j-cz))/(r*r);
                    if(d>=1) continue;
                    float pressure=amount*(4*d-1)*(1-d)*(1-d);
                    current[n]=Clamp(current[n]+pressure,-.23f,.23f);
                    previous[n]=Clamp(previous[n]+pressure*.66f,-.23f,.23f);
                }
        }

        /// <summary>Damped 2D wave equation with Courant number 0.6. Rigid cells have zero normal flux.</summary>
        internal void Integrate()
        {
            int n=size+1;
            for(int z=1;z<size-1;z++,n+=2)
            {
                for(int x=1;x<size-1;x++,n++)
                {
                    if(wall[n]!=0) continue;
                    float h=current[n];
                    float lap=(wall[n-1]==0?current[n-1]:h)+(wall[n+1]==0?current[n+1]:h)+
                              (wall[n-size]==0?current[n-size]:h)+(wall[n+size]==0?current[n+size]:h)-4*h;
                    float value=h+(h-previous[n])*.944f+.36f*lap;
                    if(x<5 || z<5 || x>=size-5 || z>=size-5) value*=.74f;
                    previous[n]=Clamp(value*.998f,-.26f,.26f);
                }
            }
            var tmp=current;current=previous;previous=tmp;
        }

        void Publish()
        {
            if(!texture)
                texture=new Texture2D(size,size,TextureFormat.RGBA32,false,true)
                {name="Local crossing wakes",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            int n=size+1;
            for(int z=1;z<size-1;z++,n+=2)
                for(int x=1;x<size-1;x++,n++)
                {
                    pixels[n]=new Color32(Pack((current[n+1]-current[n-1])*(.5f/Cell)),
                        Pack((current[n+size]-current[n-size])*(.5f/Cell)),Pack(current[n]),(byte)(wall[n]*255));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false,false);
        }

        static byte Pack(float x)=>(byte)Clamp(128+x*400,0,255);
        internal float Height(int x,int y)=>current[x+size*y];

        public void Dispose()
        {
            Disable();
            SeaEffects.Release(texture);
            texture=null;
        }
    }
}
