using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using static System.Math;
using V=System.Numerics.Vector3;

namespace Tidebreak
{
    /// <summary>One offline exposure. Only the snapshot touches scene objects. Workers own all later data.</summary>
    internal sealed class HangarPhoto : IDisposable
    {
        Task<string> task;
        CancellationTokenSource cancel;
        int done,total;
        public bool Running=>task!=null;
        public float Progress=>total==0?0:(float)Volatile.Read(ref done)/total;
        public string LastPath {get;private set;}="";
        public string Status {get;private set;}="";

        internal static Vector2Int Dimensions(float aspect,int edge)
        {
            edge=Mathf.Clamp(edge,64,2_560);
            aspect=Mathf.Clamp(aspect,.25f,4f);
            return aspect>=1?new Vector2Int(edge,Mathf.RoundToInt(edge/aspect)):
                new Vector2Int(Mathf.RoundToInt(edge*aspect),edge);
        }

        /// <summary>Freeze the current livery and exact lens angle, or cancel an active exposure.</summary>
        public void Toggle(Camera camera,Transform owner,int edge=1_280,int samples=12)
        {
            if(Running) { cancel.Cancel(); Status="Cancelling"; return; }
            LastPath="";
            done=total=0;
#if UNITY_WEBGL && !UNITY_EDITOR
            Status="Desktop only";
#else
            var parts=new List<Part>();
            foreach(var draw in owner.GetComponentsInChildren<MeshRenderer>())
            {
                if(!draw.enabled || !draw.sharedMaterial) continue;
                string material=draw.sharedMaterial.name;
                if(material!="Lacquer" && material!="Glaze") continue;
                var filter=draw.GetComponent<MeshFilter>();
                if(!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable) continue;
                var m=filter.sharedMesh;
                parts.Add(new Part { Points=m.vertices, Tint=m.colors32, Indices=m.triangles,
                    Matrix=draw.localToWorldMatrix, Glass=material=="Glaze" });
            }
            if(parts.Count==0) { Status="No visible craft"; return; }
            var size=Dimensions(camera.aspect,edge);
            samples=Mathf.Clamp(samples,1,128);
            var lens=camera.transform;
            var view=new Exposure {
                Size=size,Samples=samples,Parts=parts,Eye=Vec(lens.position),Forward=Vec(lens.forward),
                Right=Vec(lens.right),Up=Vec(lens.up),HalfHeight=Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f),
                Sun=Vec(Shader.GetGlobalVector("_SunVector")),Light=Swatch("_SunTint"),
                Top=Swatch("_Zenith"),Sky=Swatch("_Horizon"),Sea=Swatch("_SeaLight"),Deep=Swatch("_SeaDeep"),
                Seconds=Shader.GetGlobalVector("_Motion").x
            };
            string dir=Path.Combine(Application.persistentDataPath,"Hangar");
            string file=Path.Combine(dir,"Tidebreak-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+".png");
            total=size.y*samples;
            cancel=new CancellationTokenSource();
            Status="Tracing";
            var token=cancel.Token;
            task=Task.Run(()=>
            {
                var pixels=view.Render(token,()=>Interlocked.Increment(ref done));
                token.ThrowIfCancellationRequested();
                var png=Encode(pixels,size.x,size.y);
                Directory.CreateDirectory(dir);
                token.ThrowIfCancellationRequested();
                using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    stream.Write(png,0,png.Length);
                return file;
            },token);
#endif
        }

        /// <summary>Publish a completed exposure without waiting on the render thread.</summary>
        public void Poll()
        {
            if(!Running || !task.IsCompleted) return;
            if(task.IsCanceled) Status="Cancelled";
            else if(task.IsFaulted)
            {
                Status="Photo failed";
                Debug.LogException(task.Exception.GetBaseException());
            }
            else
            {
                LastPath=task.Result;
                Status="Saved";
                Debug.Log("TIDEBREAK_PHOTO "+LastPath);
            }
            task=null;
            cancel.Dispose();cancel=null;
        }

        public void Dispose()
        {
            if(!Running) return;
            cancel.Cancel();
            var pending=cancel;
            task.ContinueWith(t=>{ _=t.Exception;pending.Dispose(); },TaskScheduler.Default);
            task=null;cancel=null;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        static V Vec(Vector3 p)=>new V(p.x,p.y,p.z);
        static V Swatch(string name)
        {
            V v=Vec(Shader.GetGlobalVector(name));
            return v*v;
        }
        sealed class Part
        {
            public Vector3[] Points;
            public int[] Indices;
            public Color32[] Tint;
            public Matrix4x4 Matrix;
            public bool Glass;
        }
        struct Triangle
        {
            public V A,E,F,N,Colour;
            public int Kind;
        }
        struct Node
        {
            public V Min,Max;
            public int Start,Count,Next;
        }

        // A stackless BVH skips the whole contiguous subtree when its box is missed.
        sealed class Exposure
        {
            public List<Part> Parts;
            public V Eye,Forward,Right,Up,Sun,Light,Top,Sky,Sea,Deep;
            public float HalfHeight,Seconds;
            public Vector2Int Size;
            public int Samples;
            Triangle[] triangles;
            readonly List<Node> nodes=new List<Node>();

            static float Axis(V p,int axis)=>axis==0?p.X:axis==1?p.Y:p.Z;

            int Build(int start,int end,int depth)
            {
                var low=new V(float.MaxValue);
                var high=new V(float.MinValue);
                for(int i=start;i<end;i++)
                {
                    ref var t=ref triangles[i];
                    low=V.Min(low,V.Min(t.A,V.Min(t.A+t.E,t.A+t.F)));
                    high=V.Max(high,V.Max(t.A,V.Max(t.A+t.E,t.A+t.F)));
                }
                var node=new Node { Min=low-new V(.0001f),Max=high+new V(.0001f),Start=start,Count=end-start };
                int index=nodes.Count;
                nodes.Add(default);
                if(node.Count>6 && depth<36)
                {
                    var extent=high-low;
                    int axis=extent.Y>extent.X?1:0;
                    if(extent.Z>Axis(extent,axis)) axis=2;
                    float split=Axis(low+high,axis)*1.5f;
                    int mid=start;
                    for(int i=start;i<end;i++)
                    {
                        ref var t=ref triangles[i];
                        if(Axis(t.A*3+t.E+t.F,axis)>=split) continue;
                        (triangles[mid],triangles[i])=(triangles[i],triangles[mid]);
                        mid++;
                    }
                    if(mid==start || mid==end) mid=(start+end)/2;
                    node.Count=0;
                    Build(start,mid,depth+1);
                    Build(mid,end,depth+1);
                }
                node.Next=nodes.Count;
                nodes[index]=node;
                return index;
            }

            void Prepare(CancellationToken token)
            {
                var list=new List<Triangle>();
                foreach(var part in Parts)
                {
                    token.ThrowIfCancellationRequested();
                    int[] idx=part.Indices;
                    var p=new V[part.Points.Length];
                    for(int i=0;i<p.Length;i++) p[i]=Vec(part.Matrix.MultiplyPoint3x4(part.Points[i]));
                    for(int j=0;j<idx.Length;j+=3)
                    {
                        int a=idx[j];
                        V e=p[idx[j+1]]-p[a],f=p[idx[j+2]]-p[a],n=V.Cross(e,f);
                        if(n.LengthSquared()<1e-17f) continue;
                        var c=a<part.Tint.Length?part.Tint[a]:new Color32(220,233,248,0);
                        V value=new V(c.r,c.g,c.b)/255;
                        list.Add(new Triangle { A=p[a],E=e,F=f,N=V.Normalize(n),Colour=value*value,
                            Kind=part.Glass?-1:c.a });
                    }
                }
                if(list.Count==0) throw new InvalidDataException("The hangar has no triangles to photograph.");
                triangles=list.ToArray();
                Parts.Clear();
                Build(0,triangles.Length,0);
            }

            static float Inverse(float d)=>Abs(d)<1e-10f?1e10f:1/d;

            // Two-sided Möller-Trumbore. Solar visibility stops at the first opaque blocker.
            int Hit(V o,V d,ref float far,bool shadow=false)
            {
                var inv=new V(Inverse(d.X),Inverse(d.Y),Inverse(d.Z));
                int found=-1;
                for(int index=0;index<nodes.Count;)
                {
                    var box=nodes[index];
                    V a=(box.Min-o)*inv,b=(box.Max-o)*inv;
                    V lo=V.Min(a,b),hi=V.Max(a,b);
                    if(Max(0,Max(lo.X,Max(lo.Y,lo.Z)))>Min(far,Min(hi.X,Min(hi.Y,hi.Z))))
                    {
                        index=box.Next;
                        continue;
                    }
                    index++;
                    int end=box.Start+box.Count;
                    for(int i=box.Start;i<end;i++)
                    {
                        ref var item=ref triangles[i];
                        if(shadow && item.Kind<0) continue;
                        V cross=V.Cross(d,item.F);
                        float det=V.Dot(item.E,cross);
                        if(Abs(det)<1e-10f) continue;
                        V v=o-item.A;
                        float u=V.Dot(v,cross)/det;
                        if(u<0 || u>1) continue;
                        V side=V.Cross(v,item.E);
                        float w=V.Dot(d,side)/det;
                        if(w<0 || u+w>1) continue;
                        float r=V.Dot(item.F,side)/det;
                        if(r<=.00035f || r>=far) continue;
                        if(shadow) return i;
                        far=r;found=i;
                    }
                }
                return found;
            }

            static float Random01(ref uint seed)
            {
                seed^=seed<<13; seed^=seed>>17;seed^=seed<<5;
                return (seed>>8)*(1f/16_777_216f);
            }
            static V Scatter(ref uint seed)
            {
                V p;
                do p=new V(Random01(ref seed)*2-1,Random01(ref seed)*2-1,Random01(ref seed)*2-1);
                while(p.LengthSquared()>=1 || p.LengthSquared()<.00001f);
                return V.Normalize(p);
            }

            // Next-event lighting plus stochastic diffuse, clear-coat and thin-glass paths.
            V Trace(V o,V d,ref uint seed,ref Guide guide,bool record)
            {
                V radiance=V.Zero,weight=V.One;
                for(int bounce=0;bounce<4;bounce++)
                {
                    float water=d.Y<-.0001f && o.Y>0?-o.Y/d.Y:float.MaxValue;
                    float far=water;
                    int id=Hit(o,d,ref far);
                    if(record && bounce==0 && id>=0)
                    {
                        ref var first=ref triangles[id];
                        guide=new Guide { Normal=first.N,Albedo=first.Colour,Depth=far,Kind=first.Kind };
                    }
                    if(id<0 && water>340)
                    {
                        float solar=Max(0,V.Dot(d,Sun));
                        V environment=V.Lerp(Sky,Top,Min(1,Max(0,d.Y)*1.6f));
                        return radiance+weight*(environment+Light*(float)(.35*Pow(solar,14)+3*Pow(solar,900)));
                    }
                    V point=o+d*far;
                    if(id<0)
                    {
                        float x=point.X,z=point.Z;
                        float a=(float)(.051*Cos(x*1.6+z*.97+Seconds)+.025*Sin(z*5.7+x*3.3));
                        float b=(float)(.039*Sin(z*2.3-x*1.1+Seconds)+.017*Cos(x*9.4-z*6.2));
                        // Reduce sub-pixel wave slopes with distance and avoid rays reflecting back
                        // into the plane at grazing angles. Both would leave black specks at the horizon.
                        float detail=1/(1+water*water*.0017f);
                        V wave=V.Normalize(new V(a*detail,1,b*detail));
                        float fresnel=.035f+.87f*(float)Pow(1-Max(0,V.Dot(-d,wave)),5);
                        V bed=V.Lerp(Deep,Sea,(float)(.55+.18*Sin(x*.29+z*.34)+a*2+b));
                        float haze=1-detail;
                        bed=V.Lerp(bed,Sky,.82f*haze);
                        float maxSun=25;
                        float gain=Hit(point,Sun,ref maxSun,true)<0?1f:.48f;
                        radiance+=weight*bed*(gain*(1-fresnel));
                        weight*=fresnel;
                        d=V.Reflect(d,wave);
                        d.Y=Abs(d.Y);
                        o=point+wave*.0006f;
                        continue;
                    }
                    ref var surface=ref triangles[id];
                    V n=surface.N;
                    if(V.Dot(n,d)>0) n=-n;
                    float edge=(float)Pow(1-Max(0,V.Dot(-d,n)),5);
                    int kind=surface.Kind;
                    if(kind<0)
                    {
                        if(Random01(ref seed)<.085f+.82f*edge) d=V.Reflect(d,n);
                        else weight*=new V(.80f,.92f,.99f);
                        o=point+d*.0007f;
                        continue;
                    }
                    bool metal=kind>=51 && kind<74;
                    bool coat=kind>=74 && kind<144;
                    V pigment=surface.Colour;
                    float baseSpec=metal?.48f:coat?.092f:kind>=144?.28f:.038f;
                    float glossy=baseSpec+(1-baseSpec)*edge;
                    if(kind>=205) radiance+=weight*pigment*1.6f;
                    V key=V.Normalize(Sun+.025f*Scatter(ref seed));
                    V reflected=V.Reflect(d,n);
                    float lambert=V.Dot(key,n),limit=30;
                    o=point+n*.00065f;
                    if(lambert>0 && Hit(o,key,ref limit,true)<0)
                    {
                        float spot=(float)Pow(Max(0,V.Dot(reflected,key)),coat?410:metal?140:58);
                        radiance+=weight*Light*(pigment*(lambert*(1-glossy)*1.16f)+new V(spot*glossy*2.3f));
                    }
                    if(Random01(ref seed)<glossy)
                    {
                        d=V.Normalize(reflected+Scatter(ref seed)*(coat?.035f:metal?.11f:.16f));
                        if(V.Dot(n,d)<=0) d=reflected;
                        if(metal) weight*=V.Lerp(pigment,V.One,.65f);
                    }
                    else
                    {
                        d=V.Normalize(n+Scatter(ref seed));
                        weight*=pigment;
                    }
                    if(weight.LengthSquared()<.00004f) break;
                }
                return radiance+weight*Sky*.22f;
            }

            struct Guide
            {
                internal V Normal,Albedo;
                internal float Depth;
                internal int Kind;
            }

            // Two small, edge-aware dilated filter steps share paths across the same painted panel.
            // The first-hit guide keeps glass, water, lettering and thin mechanical seams separate.
            static void Filter(V[] input,V[] output,Guide[] guides,int w,int h,int step,ParallelOptions settings)
            {
                Parallel.For(0,h,settings,y=>
                {
                    for(int x=0;x<w;x++)
                    {
                        int centre=x+y*w;
                        ref var a=ref guides[centre];
                        if(a.Depth==0) {output[centre]=input[centre];continue;}
                        var sum=input[centre]*4;
                        float count=4;
                        for(int j=-1;j<=1;j++)
                        for(int i=-1;i<=1;i++)
                        {
                            int u=x+i*step,v=y+j*step;
                            if(i==0 && j==0 || u<0 || v<0 || u>=w || v>=h) continue;
                            int k=u+v*w;
                            ref var b=ref guides[k];
                            if(b.Depth<=0 || b.Kind!=a.Kind || Abs(b.Depth-a.Depth)>.024f*a.Depth*step) continue;
                            float alignment=Abs(V.Dot(a.Normal,b.Normal));
                            if(alignment<.91f || V.DistanceSquared(a.Albedo,b.Albedo)>.003f) continue;
                            float weight=(i*j==0?2:1)*alignment;
                            sum+=input[k]*weight;
                            count+=weight;
                        }
                        output[centre]=sum/count;
                    }
                });
            }

            static byte Display(float c)
            {
                c=Max(0,c);
                // Shoulder for highlights, then gamma encode the PNG.
                if(c>.72f) c=.72f+.28f*(1-.28f/(c-.44f));
                return (byte)Min(255,255*Pow(c,1/2.2)+.5);
            }

            public byte[] Render(CancellationToken token,Action row)
            {
                Prepare(token);
                int w=Size.x,h=Size.y;
                var buffer=new V[w*h];
                var guides=new Guide[w*h];
                var settings=new ParallelOptions {CancellationToken=token,
                    MaxDegreeOfParallelism=Max(1,Min(8,Environment.ProcessorCount-2))};
                for(int sample=0;sample<Samples;sample++)
                {
                    int pass=sample;
                    Parallel.For(0,h,settings,y=>
                    {
                        uint seed=unchecked(((uint)(pass*h+y)+1)*2_654_435_761u);
                        for(int x=0;x<w;x++)
                        {
                            if((x&31)==0) token.ThrowIfCancellationRequested();
                            float u=(2*(x+Random01(ref seed))-w)*HalfHeight/h;
                            float v=(h-2*(y+Random01(ref seed)))*HalfHeight/h;
                            var direction=V.Normalize(Forward+Right*u+Up*v);
                            buffer[y*w+x]+=Trace(Eye,direction,ref seed,ref guides[y*w+x],pass==0);
                        }
                        row();
                    });
                }
                var temporary=new V[buffer.Length];
                Filter(buffer,temporary,guides,w,h,1,settings);
                Filter(temporary,buffer,guides,w,h,2,settings);
                var pixels=new byte[w*h*3];
                for(int i=0;i<buffer.Length;i++)
                {
                    var c=buffer[i]/Samples;
                    pixels[i*3]=Display(c.X); pixels[i*3+1]=Display(c.Y); pixels[i*3+2]=Display(c.Z);
                }
                return pixels;
            }
        }

        // A small RGB8 PNG writer keeps encoding on the worker without invoking engine APIs.
        static void Number(Stream output,uint value)
        {
            for(int shift=24;shift>=0;shift-=8) output.WriteByte((byte)(value>>shift));
        }
        static void Chunk(Stream output,string type,byte[] data)
        {
            Number(output,(uint)data.Length);
            uint crc=uint.MaxValue;
            foreach(byte[] part in new[]{System.Text.Encoding.ASCII.GetBytes(type),data})
            {
                output.Write(part,0,part.Length);
                foreach(byte b in part)
                {
                    crc^=b;
                    for(int i=0;i<8;i++) crc=(crc&1)==1?0xedb88320u^(crc>>1):crc>>1;
                }
            }
            Number(output,~crc);
        }

        internal static byte[] Encode(byte[] pixels,int width,int height)
        {
            using var png=new MemoryStream();
            png.Write(new byte[]{137,80,78,71,13,10,26,10},0,8);
            using var header=new MemoryStream();
            Number(header,(uint)width);Number(header,(uint)height);
            header.Write(new byte[]{8,2,0,0,0},0,5);
            Chunk(png,"IHDR",header.ToArray());
            using var packed=new MemoryStream();
            packed.WriteByte(120);packed.WriteByte(1);
            uint a=1,b=0;
            using(var deflate=new DeflateStream(packed,System.IO.Compression.CompressionLevel.Fastest,true))
            {
                int stride=width*3;
                for(int y=0;y<height;y++)
                {
                    deflate.WriteByte(0);
                    b=(b+a)%65_521;
                    deflate.Write(pixels,y*stride,stride);
                    for(int i=0;i<stride;i++)
                    {
                        a=(a+pixels[y*stride+i])%65_521;
                        b=(b+a)%65_521;
                    }
                }
            }
            Number(packed,(b<<16)+a);
            Chunk(png,"IDAT",packed.ToArray());Chunk(png,"IEND",Array.Empty<byte>());
            return png.ToArray();
        }
#endif
    }
}
