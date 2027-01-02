using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>Cross sections of static banks at mean water level. Excludes moving craft and race furniture.</summary>
    internal sealed class Shoreline
    {
        // Mesh lifetime belongs to Coast. Keep only references, including elevated and inland batches.
        internal readonly List<Mesh> Casters=new();
        readonly List<(Vector2 a,Vector2 b)> edges=new();
        readonly Vector2 origin;
        readonly float density;
        internal readonly int Width,Height;
        internal Vector4 Transform=>new(density/Width,density/Height,-origin.x*density/Width,-origin.y*density/Height);
        internal int Segments=>edges.Count;

        internal Shoreline(Course course,bool home)
        {
            var lo=new Vector2(-120,-85);
            var hi=new Vector2(120,235);
            if(!home)
            {
                foreach(var v in course.Path)
                {
                    var p=new Vector2(v.x,v.z);
                    lo=Vector2.Min(lo,p); hi=Vector2.Max(hi,p);
                }
                lo-=Vector2.one*165;hi+=Vector2.one*165;
            }
            origin=lo;
            var size=hi-lo;
            density=Min(home?2:.85f,1_536f/Max(size.x,size.y));
            Width=Clamp(CeilToInt(size.x*density),1,1_536);
            Height=Clamp(CeilToInt(size.y*density),1,1_536);
        }

        /// <summary>Use the finished mesh bounds to skip dry rooftops, submerged details and distant scenery.</summary>
        internal bool Intersects(Bounds box)
        {
            var a=box.min;
            var b=box.max;
            const float margin=12;
            return a.y<0 && b.y>=0 && b.x>=origin.x-margin && b.z>=origin.y-margin &&
                a.x<=origin.x+Width/density+margin && a.z<=origin.y+Height/density+margin;
        }

        static Vector2 Hit(Vector3 a,Vector3 b)
        {
            float t=a.y/(a.y-b.y);
            return new Vector2(a.x+t*(b.x-a.x),a.z+t*(b.z-a.z));
        }

        /// <summary>Intersect only straddling faces while the CPU geometry is still available.</summary>
        internal void Trace(Geo g)
        {
            for(int i=0;i<g.Idx.Count;i+=3)
            {
                var a=g.Points[g.Idx[i]];
                var b=g.Points[g.Idx[i+1]];
                var c=g.Points[g.Idx[i+2]];
                bool ab=(a.y<0)==(b.y<0), ac=(a.y<0)==(c.y<0);
                if(ab && ac) continue;
                if(ab) (a,c)=(c,a);
                else if(ac) (a,b)=(b,a);
                var start=Hit(a,b);
                var end=Hit(a,c);
                if((start-end).sqrMagnitude<.0225f) continue;
                edges.Add((start,end));
            }
        }

        /// <summary>Max-combine soft banks, including the ends of jetties. No accumulation at overlapping meshes.</summary>
        internal byte[] Raster()
        {
            var pixels=new byte[Width*Height];
            float radius=Max(3,density*9);
            int r=CeilToInt(radius);
            int side=2*r+1;
            var brush=new byte[side*side];
            for(int y=-r;y<=r;y++) for(int x=-r;x<=r;x++)
                brush[(y+r)*side+x+r]=(byte)RoundToInt(255*Clamp01(1-Sqrt(x*x+y*y)/radius));
            foreach(var (a,b) in edges)
            {
                Vector2 p=(a-origin)*density,delta=(b-a)*density;
                if(Max(p.x,p.x+delta.x)<-r || Min(p.x,p.x+delta.x)>=Width+r ||
                   Max(p.y,p.y+delta.y)<-r || Min(p.y,p.y+delta.y)>=Height+r) continue;
                int n=Max(1,CeilToInt(Max(Abs(delta.x),Abs(delta.y))));
                delta/=n;
                for(int step=0;step<=n;step++,p+=delta)
                {
                    int left=FloorToInt(p.x)-r, top=FloorToInt(p.y)-r;
                    int x0=Max(1,left),x1=Min(Width-1,left+side);
                    int y0=Max(1,top),y1=Min(Height-1,top+side);
                    for(int y=y0;y<y1;y++)
                    {
                        int target=y*Width,source=(y-top)*side-left;
                        for(int x=x0;x<x1;x++)
                        {
                            byte strength=brush[source+x];
                            if(pixels[target+x]<strength) pixels[target+x]=strength;
                        }
                    }
                }
            }
            return pixels;
        }
    }
}
