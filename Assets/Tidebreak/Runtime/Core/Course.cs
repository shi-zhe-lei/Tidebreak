using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    public enum Feature { Gate, Air, Boom, Ramp }

    /// <summary>Authored fraction of a lap and fraction of the channel half-width.</summary>
    public readonly struct LineSpec
    {
        public readonly float Distance, Lane;
        public readonly Feature Kind;
        public LineSpec(float distance, float lane, Feature kind) { Distance = distance; Lane = lane; Kind = kind; }
    }

    public sealed class CourseSpec
    {
        public readonly string Chinese, English, Code;
        public readonly float Width;
        public readonly float[] Points, Bridges;
        public readonly LineSpec[] Lines;

        public CourseSpec(string chinese, string english, string code, float width,
                          float[] knots, LineSpec[] lines, float[] bridges)
        {
            Chinese = chinese; English = english; Code = code; Width = width;
            Points = knots; Lines = lines; Bridges = bridges;
        }

        /// <summary>All three circuits use the same physical units. Z increases down the opening straight.</summary>
        public static readonly CourseSpec[] List = {
            new CourseSpec("晴岬群岛", "Azure Keys", "AZURE", 16f, new float[] {
                0,0, 18,290, 196,440, 494,396, 704,488, 926,346, 942,80, 716,-86, 740,-318, 530,-502, 332,-432, 224,-244, 20,-165
            }, new LineSpec[] {
                new(0.052f, 0f, Feature.Gate), new(0.098f, 0.54f, Feature.Gate), new(0.137f, -0.45f, Feature.Boom),
                new(0.18f, 0.32f, Feature.Ramp), new(0.231f, -0.36f, Feature.Gate), new(0.286f, -0.52f, Feature.Gate),
                new(0.33f, 0.28f, Feature.Boom), new(0.385f, 0.4f, Feature.Gate), new(0.433f, 0f, Feature.Air),
                new(0.49f, -0.42f, Feature.Gate), new(0.539f, -0.3f, Feature.Ramp), new(0.598f, 0.37f, Feature.Gate),
                new(0.643f, 0.3f, Feature.Boom), new(0.688f, -0.38f, Feature.Gate), new(0.744f, 0.4f, Feature.Gate),
                new(0.782f, 0.34f, Feature.Air), new(0.826f, -0.38f, Feature.Gate), new(0.87f, 0.12f, Feature.Boom),
                new(0.91f, 0.47f, Feature.Ramp), new(0.955f, 0f, Feature.Gate)
            }, new float[] { 0.122f, 0.544f, 0.82f }),
            new CourseSpec("赤焰海峡", "Ember Strait", "EMBER", 14.5f, new float[] {
                0,0, -56,266, 86,435, 294,327, 511,462, 721,346, 670,128, 838,20, 1080,152, 1285,-50, 1140,-280, 891,-297, 704,-185, 530,-256, 432,-493, 193,-504, 32,-319, 95,-157
            }, new LineSpec[] {
                new(0.038f, -0.4f, Feature.Gate), new(0.08f, 0.48f, Feature.Gate), new(0.118f, 0f, Feature.Boom),
                new(0.154f, -0.48f, Feature.Gate), new(0.194f, -0.49f, Feature.Ramp), new(0.244f, 0.5f, Feature.Gate),
                new(0.285f, -0.28f, Feature.Air), new(0.324f, -0.45f, Feature.Gate), new(0.363f, 0.33f, Feature.Boom),
                new(0.395f, 0.44f, Feature.Gate), new(0.43f, 0f, Feature.Ramp), new(0.49f, -0.42f, Feature.Gate),
                new(0.527f, 0.52f, Feature.Gate), new(0.56f, 0.5f, Feature.Boom), new(0.596f, -0.53f, Feature.Gate),
                new(0.636f, -0.3f, Feature.Air), new(0.683f, 0f, Feature.Boom), new(0.723f, 0.4f, Feature.Gate),
                new(0.759f, -0.2f, Feature.Ramp), new(0.809f, 0.42f, Feature.Gate), new(0.848f, -0.4f, Feature.Gate),
                new(0.887f, -0.19f, Feature.Boom), new(0.923f, 0.48f, Feature.Gate), new(0.962f, -0.5f, Feature.Gate)
            }, new float[] { 0.085f, 0.335f, 0.352f, 0.756f }),
            new CourseSpec("极光冰港", "Polar Sound", "POLAR", 13f, new float[] {
                0,0, 8,265, 192,429, 403,396, 480,166, 694,130, 913,362, 1154,373, 1206,163, 1093,-43, 1238,-249, 1125,-503, 872,-568, 749,-353, 820,-162, 641,-80, 477,-228, 480,-421, 309,-597, 65,-472, -81,-318, 48,-172
            }, new LineSpec[] {
                new(0.033f, 0f, Feature.Gate), new(0.071f, -0.52f, Feature.Boom), new(0.102f, 0.37f, Feature.Gate),
                new(0.137f, 0.4f, Feature.Air), new(0.175f, -0.3f, Feature.Ramp), new(0.226f, -0.42f, Feature.Gate),
                new(0.263f, 0.25f, Feature.Boom), new(0.298f, 0.49f, Feature.Gate), new(0.335f, -0.28f, Feature.Gate),
                new(0.365f, 0f, Feature.Boom), new(0.398f, 0.48f, Feature.Air), new(0.432f, -0.45f, Feature.Gate),
                new(0.466f, -0.26f, Feature.Ramp), new(0.518f, 0.31f, Feature.Gate), new(0.55f, -0.34f, Feature.Boom),
                new(0.585f, 0.42f, Feature.Gate), new(0.619f, -0.32f, Feature.Air), new(0.654f, 0.54f, Feature.Gate),
                new(0.687f, 0.1f, Feature.Boom), new(0.72f, -0.44f, Feature.Gate), new(0.751f, 0.36f, Feature.Ramp),
                new(0.8f, -0.26f, Feature.Gate), new(0.832f, 0f, Feature.Boom), new(0.866f, 0.42f, Feature.Gate),
                new(0.898f, -0.4f, Feature.Gate), new(0.93f, 0f, Feature.Air), new(0.967f, -0.22f, Feature.Gate)
            }, new float[] { 0.14f, 0.28f, 0.435f, 0.7f, 0.724f, 0.748f })
        };
    }

    /// <summary>Signed right-hand frame. Y is intentionally fixed to mean sea level.</summary>
    public readonly struct RouteFrame
    {
        public readonly Vector3 Pos, Forward, Right;
        public readonly float Bend;
        public Quaternion Rotation => Quaternion.LookRotation(Forward);
        public RouteFrame(Vector3 position, Vector3 forward, float bend, float offset)
        {
            Forward=forward;
            Right=new Vector3(forward.z,0,-forward.x);
            Pos=position+Right*offset;
            Bend=bend;
        }
    }

    public readonly struct Line
    {
        public readonly float S, X, Radius;
        public readonly Feature Kind;
        public Line(LineSpec spec, int metres, float width)
        {
            S=Round(spec.Distance*metres); X=spec.Lane*width; Kind=spec.Kind;
            Radius=Kind==Feature.Boom ? 6.1f : Kind==Feature.Ramp ? 5.6f : 5.2f;
        }
    }

    /// <summary>One arc-length table feeds the planner, collision solver, scenery, mini-map and camera.</summary>
    public sealed class Course
    {
        public readonly CourseSpec Spec;
        public readonly int Id, Length;
        public readonly float Width;
        public readonly Vector3[] Path;
        public readonly Line[] Lines;
        readonly Vector3[] tangent;
        readonly float[] bend;

        /// <summary>Sample a closed Catmull-Rom curve once, then place knots one metre apart.</summary>
        public Course(int id)
        {
            Spec = CourseSpec.List[id];
            Id=id; Width=Spec.Width;
            int count=Spec.Points.Length/2;
            Vector3 At(int i)
            {
                int k=((i+count)%count)*2;
                return new Vector3(Spec.Points[k],0,Spec.Points[k+1]);
            }
            const int detail=200;
            var points = new Vector3[count*detail+1];
            var arc = new double[points.Length];
            for (int i=0;i<points.Length;i++)
            {
                int j=i/detail;
                float t=(i%detail)/(float)detail;
                var a=At(j-1); var b=At(j); var c=At(j+1); var d=At(j+2);
                points[i]=b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
                if (i>0) arc[i]=arc[i-1]+Vector3.Distance(points[i],points[i-1]);
            }
            double total=arc[arc.Length-1];
            Length=(int)Math.Round(total);
            Path=new Vector3[Length]; tangent=new Vector3[Length]; bend=new float[Length];
            for(int i=0,hi=1;i<Length;i++)
            {
                double distance=total*i/Length;
                while(arc[hi]<distance) hi++;
                float f=(float)((distance-arc[hi-1])/(arc[hi]-arc[hi-1]));
                Path[i]=Vector3.LerpUnclamped(points[hi-1],points[hi],f);
            }
            for(int i=0;i<Length;i++)
                tangent[i]=(Path[(i+1)%Length]-Path[(i+Length-1)%Length]).normalized;
            for(int i=0;i<Length;i++)
                bend[i]=Vector3.Cross(tangent[(i+Length-5)%Length],tangent[(i+5)%Length]).y*.1f;
            Lines=Array.ConvertAll(Spec.Lines, spec=>new Line(spec,Length,Width));
        }

        /// <summary>Accept signed and multi-lap distances including the exact start/finish seam.</summary>
        public RouteFrame Frame(float distance,float offset=0)
        {
            float s=distance%Length;
            if (s<0) s+=Length;
            int i=FloorToInt(s)%Length, j=(i+1)%Length;
            float f=s-Floor(s);
            return new RouteFrame(Vector3.LerpUnclamped(Path[i],Path[j],f),
                Vector3.LerpUnclamped(tangent[i],tangent[j],f).normalized, Lerp(bend[i],bend[j],f), offset);
        }

        /// <summary>Horizontal surface height contract shared with Ocean.hlsl.</summary>
        public float Wave(Vector3 p,float time) =>
            (Sin(.21f*p.x-.16f*p.z+time*1.8f)*.095f + Sin(.078f*p.x+.125f*p.z+time*1.31f)*.175f +
             Sin(-.41f*p.x-.33f*p.z+time*2.2f)*.041f + Sin(.036f*p.x-.05f*p.z+time*.77f)*.23f)*(1+.19f*Id);
    }
}
