using System.Collections.Generic;
using UnityEngine;

namespace Tidebreak
{
    /// <summary>Low-altitude static scenery used by the racing HUD. No physics objects or mesh readbacks.</summary>
    internal sealed class Sightline
    {
        const int ChunkSize=32;
        readonly List<Range> sectors=new();
        readonly List<Range> chunks=new();
        readonly List<Face> faces=new();

        readonly struct Range
        {
            internal readonly Bounds Box;
            internal readonly int Start,End;
            internal Range(Bounds box,int start,int end) {Box=box;Start=start;End=end;}
        }

        readonly struct Face
        {
            readonly Vector3 origin,u,v;
            internal Face(Vector3 a,Vector3 ab,Vector3 ac) {origin=a;u=ab;v=ac;}

            /// <summary>Two-sided Möller–Trumbore, restricted to the open segment. Shared edges count as hits.</summary>
            internal bool Intersects(Vector3 eye,Vector3 delta)
            {
                const float epsilon=.00001f;
                var p=Vector3.Cross(delta,v);
                float det=Vector3.Dot(u,p);
                if(Mathf.Abs(det)<epsilon) return false;
                var d=eye-origin;
                float inv=1/det;
                float x=Vector3.Dot(d,p)*inv;
                if(x < -epsilon || x>1+epsilon) return false;
                var q=Vector3.Cross(d,u);
                float y=Vector3.Dot(delta,q)*inv;
                if(y < -epsilon || x+y>1+epsilon) return false;
                float t=Vector3.Dot(v,q)*inv;
                return t>epsilon && t<1-epsilon;
            }
        }

        /// <summary>Index each coastal batch before Geo reuses its buffers. Sequential faces belong to nearby props.</summary>
        internal void Add(Geo geo)
        {
            int first=chunks.Count,begin=faces.Count;
            Bounds sector=default,chunk=default;
            void CloseChunk()
            {
                if(begin==faces.Count) return;
                if(first==chunks.Count) sector=chunk;
                else sector.Encapsulate(chunk);
                chunks.Add(new Range(chunk,begin,faces.Count));
                begin=faces.Count;
            }

            for(int i=0;i<geo.Idx.Count;i+=3)
            {
                int index=geo.Idx[i];
                if(geo.UV[index].y>=3) continue; // Passage furniture can fade through the chase camera.
                var a=geo.Points[index];var b=geo.Points[geo.Idx[i+1]];var c=geo.Points[geo.Idx[i+2]];
                if(a.y<.15f && b.y<.15f && c.y<.15f || a.y>16 && b.y>16 && c.y>16) continue;
                var ab=b-a;var ac=c-a;
                float crossSq=Vector3.Cross(ab,ac).sqrMagnitude;
                // Require 3 m² of surface and a minimum triangle altitude of 75 cm. Poles and rails stay transparent.
                if(crossSq<36 || crossSq<.5625f*Mathf.Max(ab.sqrMagnitude,Mathf.Max(ac.sqrMagnitude,(b-c).sqrMagnitude))) continue;
                if(faces.Count==begin) chunk=new Bounds(a,Vector3.zero);
                else chunk.Encapsulate(a);
                chunk.Encapsulate(b);chunk.Encapsulate(c);
                faces.Add(new Face(a,ab,ac));
                if(faces.Count-begin==ChunkSize) CloseChunk();
            }
            CloseChunk();
            if(chunks.Count!=first) sectors.Add(new Range(sector,first,chunks.Count));
        }

        /// <summary>Reject entire sectors and small batches before testing actual surfaces, including bridge openings.</summary>
        internal bool Blocked(Vector3 eye,Vector3 target)
        {
            var delta=target-eye;
            var span=new Bounds(eye,Vector3.zero);
            span.Encapsulate(target);
            span.Expand(.02f); // Allow for rounding at kilometre-scale coordinates.
            foreach(var sector in sectors)
            {
                if(!span.Intersects(sector.Box)) continue;
                for(int i=sector.Start;i<sector.End;i++)
                {
                    var chunk=chunks[i];
                    if(!span.Intersects(chunk.Box)) continue;
                    for(int j=chunk.Start;j<chunk.End;j++)
                        if(faces[j].Intersects(eye,delta)) return true;
                }
            }
            return false;
        }
    }
}
