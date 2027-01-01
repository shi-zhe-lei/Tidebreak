using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>Small deterministic mesh workshop. Each scenery sector or hydrofoil costs one opaque draw.</summary>
    internal sealed class Geo
    {
        public const float Tau=PI*2;
        public const byte Matte=0, Beach=6, Limestone=13, Corrugated=20, CoastalRock=26, Volcanic=34, Glacier=44, Alloy=60, Coat=115, Glass=180, Windows=200, Cascade=211, Lava=233, Glow=245;
        public static readonly Vector3 Up=Vector3.up, Right=Vector3.right, Fwd=Vector3.forward;
        public static readonly Quaternion Q=Quaternion.identity;
        public readonly List<Vector3> Points=new();
        public readonly List<Vector2> UV=new();
        public readonly List<Color32> Colors=new();
        public readonly List<int> Idx=new();
        public Matrix4x4 Matrix=Matrix4x4.identity;
        // A spare UV band marks race furniture that can pass between a chase camera and its boat.
        public bool Passage;

        public static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        public static Color32 Ink(int rgb,byte type=0)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,type);
        public static Color32 Fade(Color32 c,float k)=>new Color32((byte)Clamp(c.r*k,0,255),(byte)Clamp(c.g*k,0,255),(byte)Clamp(c.b*k,0,255),c.a);
        public static Color32 Blend(Color32 a,Color32 b,float t)=>Color32.Lerp(a,b,t);

        /// <summary>Define a local coordinate frame for the next batch of faces.</summary>
        public void At(Vector3 pos,Quaternion rotation,float scale=1) =>
            Matrix=Matrix4x4.TRS(pos,rotation,Vector3.one*scale);

        public void Clear()
        {
            Points.Clear(); UV.Clear(); Colors.Clear(); Idx.Clear(); Matrix=Matrix4x4.identity;
        }

        public void Vertex(Vector3 p,Color32 color,float u=0,float v=0)
        {
            Points.Add(Matrix.MultiplyPoint3x4(p)); Colors.Add(color); UV.Add(new Vector2(u,Passage?4+v:v));
        }

        public void Triangle(int a,int b,int c) { Idx.Add(a); Idx.Add(b); Idx.Add(c); }

        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color32 color)
        {
            int start=Points.Count;
            Vertex(a,color); Vertex(b,color); Vertex(c,color);
            Triangle(start,start+1,start+2);
        }

        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 color)
        {
            int start=Points.Count;
            Vertex(a,color,0,0); Vertex(b,color,1,0); Vertex(c,color,1,1); Vertex(d,color,0,1);
            QuadIndex(start);
        }

        public void QuadIndex(int i) { Triangle(i,i+1,i+2); Triangle(i,i+2,i+3); }

        /// <summary>Box dimensions are full lengths. Rotation is relative to the batch frame.</summary>
        public void Box(Vector3 center,Vector3 size,Color32 c,Quaternion? rotation=null)
        {
            var q=rotation??Q;
            var dx=q*Right*(size.x*.5f); var dy=q*Up*(size.y*.5f); var dz=q*Fwd*(size.z*.5f);
            var a=center-dx-dz; var b=center+dx-dz; var e=center-dx+dz; var d=center+dx+dz;
            Quad(a-dy,a+dy,b+dy,b-dy,c); Quad(d-dy,d+dy,e+dy,e-dy,c);
            Quad(b-dy,b+dy,d+dy,d-dy,c); Quad(e-dy,e+dy,a+dy,a-dy,c);
            Quad(a+dy,e+dy,d+dy,b+dy,c); Quad(a-dy,b-dy,d-dy,e-dy,c);
        }

        public void Beam(Vector3 a,Vector3 b,float width,float height,Color32 c)
        {
            var dir=b-a;
            if(dir.sqrMagnitude<.000001f) return;
            Box((a+b)*.5f,V(width,height,dir.magnitude),c,Quaternion.LookRotation(dir,Abs(dir.normalized.y)>.999f ? Fwd : Up));
        }

        /// <summary>A tapered, optionally hollow strut, oriented between arbitrary points.</summary>
        public void Tube(Vector3 a,Vector3 b,float baseR,float endR,Color32 c,int sides=10,bool cap=true)
        {
            var axis=(b-a).normalized;
            var u=Vector3.Cross(axis,Abs(axis.y)>.95f ? Fwd : Up).normalized;
            var v=Vector3.Cross(axis,u);
            var last=u;
            for(int j=1;j<=sides;j++)
            {
                float theta=Tau*j/sides;
                var next=u*Cos(theta)+v*Sin(theta);
                var p=a+last*baseR; var q=a+next*baseR;
                var r=b+next*endR; var s=b+last*endR;
                if(endR>0) Quad(p,q,r,s,c); else Tri(p,q,b,c);
                if(cap) { Tri(a,q,p,c); if(endR>0) Tri(b,s,r,c); }
                last=next;
            }
        }

        public void Oval(Vector3 pos,Vector3 radius,Color32 color,int sides=10,int rings=6,Quaternion? rotation=null)
        {
            var q=rotation??Q;
            Vector3 Sample(int i,int j)
            {
                float a=Tau*i/sides, b=PI*(j/(float)rings-.5f);
                return pos+q*V(radius.x*Cos(a)*Cos(b),radius.y*Sin(b),radius.z*Sin(a)*Cos(b));
            }
            for(int j=0;j<rings;j++)
            {
                var lo=Sample(0,j); var hi=Sample(0,j+1);
                for(int i=1;i<=sides;i++)
                {
                    var top=Sample(i,j+1); var bottom=Sample(i,j);
                    if(j==0) Tri(lo,hi,top,color);
                    else if(j==rings-1) Tri(lo,hi,bottom,color);
                    else Quad(lo,hi,top,bottom,color);
                    lo=bottom; hi=top;
                }
            }
        }

        /// <summary>Annular face in XY, with a measured thickness in Z. Use radians.</summary>
        public void Arc(Vector3 center,float radius,float thickness,float depth,float a,float b,int pieces,Color32 color)
        {
            var dz=Fwd*(depth*.5f);
            var last=V(Cos(a),Sin(a),0);
            for(int i=1;i<=pieces;i++)
            {
                float r=Lerp(a,b,i/(float)pieces);
                var dir=V(Cos(r),Sin(r),0);
                var l=center+last*radius; var m=center+dir*radius;
                var n=m-dir*thickness; var o=l-last*thickness;
                Quad(l-dz,o-dz,n-dz,m-dz,color);
                if(depth>0)
                {
                    Quad(l+dz,m+dz,n+dz,o+dz,color);
                    Quad(l-dz,m-dz,m+dz,l+dz,color);
                    Quad(o-dz,o+dz,n+dz,n-dz,color);
                    if(i==1) Quad(l-dz,l+dz,o+dz,o-dz,color);
                    if(i==pieces) Quad(m-dz,n-dz,n+dz,m+dz,color);
                }
                last=dir;
            }
        }

        /// <summary>Upload to a reusable mesh. Only hard-surface batches need per-face normals.</summary>
        public void Upload(Mesh mesh,bool normals=true)
        {
            mesh.Clear(false);
            if(Points.Count>65_530 && mesh.indexFormat!=IndexFormat.UInt32) mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(Points); mesh.SetColors(Colors); mesh.SetUVs(0,UV);
            mesh.SetTriangles(Idx,0,true);
            if(normals) mesh.RecalculateNormals();
        }

        public Mesh Finish(string name,bool normals=true)
        {
            var mesh=new Mesh { name=name };
            Upload(mesh,normals); return mesh;
        }

        /// <summary>All runtime meshes are explicitly destroyed with their visual owner.</summary>
        public static MeshRenderer Attach(Transform parent,Mesh mesh,Material material,int layer=0)
        {
            var obj=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.layer=layer; obj.transform.SetParent(parent,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            var draw=obj.GetComponent<MeshRenderer>();
            draw.sharedMaterial=material;
            // Only solid world geometry and racing shells supply a directional caster pass.
            bool solid=material && (material.name=="Surface" || material.name=="Lacquer");
            draw.shadowCastingMode=solid?ShadowCastingMode.On:ShadowCastingMode.Off;
            draw.receiveShadows=solid;
            draw.lightProbeUsage=LightProbeUsage.Off; draw.reflectionProbeUsage=ReflectionProbeUsage.Off;
            draw.motionVectorGenerationMode=material && material.name=="Lacquer"?
                MotionVectorGenerationMode.Object:MotionVectorGenerationMode.Camera;
            return draw;
        }
        public static Material Material(string key)=>new Material(Resources.Load<Shader>(key)) {name=key};
    }
}
