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

        public const int CupSize=3;
        public static int Count=>List.Length;

        /// <summary>Wave heights for open sea, sheltered basins and canals. Mirrors the render uniform.</summary>
        public static float SeaState(int id)=>id switch { 3=>.77f, 4=>.92f, 5=>.63f, _=>1+.19f*id };

        /// <summary>All circuits share physical units. Z increases down the opening straight.</summary>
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
                0,0, 0,282, 103,509, 324,603, 531,498, 766,475, 1034,630,
                1278,605, 1450,425, 1440,180, 1245,9, 966,-24, 787,-142, 829,-319,
                1055,-431, 1095,-639, 884,-738, 550,-672, 234,-585, 31,-398, 0,-196
            }, new LineSpec[] {
                new(0.03029f, 0f, Feature.Gate), new(0.06638f, 0.32f, Feature.Gate), new(0.09892f, -0.26f, Feature.Boom),
                new(0.13145f, 0.45f, Feature.Gate), new(0.16586f, -0.14f, Feature.Ramp), new(0.20849f, -0.48f, Feature.Gate),
                new(0.24327f, -0.22f, Feature.Gate), new(0.28141f, 0.12f, Feature.Air), new(0.31507f, 0.48f, Feature.Gate),
                new(0.34779f, 0.27f, Feature.Boom), new(0.38332f, 0.45f, Feature.Gate), new(0.41791f, 0.13f, Feature.Air),
                new(0.45251f, -0.34f, Feature.Gate), new(0.48897f, 0.08f, Feature.Gate), new(0.52767f, 0.34f, Feature.Ramp),
                new(0.57143f, -0.22f, Feature.Gate), new(0.60546f, -0.49f, Feature.Gate), new(0.64136f, 0.37f, Feature.Boom),
                new(0.67464f, 0.3f, Feature.Gate), new(0.70849f, 0.46f, Feature.Gate), new(0.74233f, -0.16f, Feature.Gate),
                new(0.77973f, 0f, Feature.Gate), new(0.81470f, 0.32f, Feature.Ramp), new(0.85883f, 0.15f, Feature.Air),
                new(0.89286f, -0.43f, Feature.Boom), new(0.92371f, 0.26f, Feature.Gate), new(0.95269f, 0.32f, Feature.Boom),
                new(0.97794f, 0f, Feature.Gate)
            }, new float[] { 0.061f, 0.254f, 0.542f, 0.798f }),
            new CourseSpec("极光冰港", "Polar Sound", "POLAR", 13f, new float[] {
                0,0, 0,188, -101,343, -122,511, 37,644, 255,570, 315,399,
                242,228, 308,90, 478,124, 598,335, 742,576, 934,655, 1111,529,
                1111,312, 1025,136, 1111,-36, 1272,-183, 1260,-374, 1065,-451, 906,-309,
                875,-115, 724,-64, 585,-230, 575,-427, 425,-529, 225,-453, 69,-523,
                -93,-398, -58,-226
            }, new LineSpec[] {
                new(0.02445f, -0.18f, Feature.Gate), new(0.05574f, -0.42f, Feature.Gate), new(0.08295f, 0.34f, Feature.Boom),
                new(0.10952f, 0.48f, Feature.Gate), new(0.13836f, 0.12f, Feature.Air), new(0.16640f, 0.41f, Feature.Gate),
                new(0.19654f, 0.36f, Feature.Boom), new(0.22653f, -0.46f, Feature.Gate), new(0.25473f, -0.32f, Feature.Gate),
                new(0.28259f, -0.2f, Feature.Ramp), new(0.32024f, 0f, Feature.Gate), new(0.35202f, 0.33f, Feature.Air),
                new(0.38152f, -0.25f, Feature.Boom), new(0.40906f, 0.4f, Feature.Gate), new(0.43840f, 0.26f, Feature.Gate),
                new(0.47164f, -0.16f, Feature.Gate), new(0.49870f, -0.45f, Feature.Boom), new(0.52526f, -0.26f, Feature.Gate),
                new(0.55248f, 0.06f, Feature.Ramp), new(0.58963f, 0.42f, Feature.Gate), new(0.61701f, 0.09f, Feature.Air),
                new(0.64439f, 0.48f, Feature.Gate), new(0.67112f, 0.35f, Feature.Boom), new(0.69573f, -0.42f, Feature.Gate),
                new(0.72360f, -0.47f, Feature.Gate), new(0.75212f, -0.22f, Feature.Ramp), new(0.78846f, 0.34f, Feature.Gate),
                new(0.81519f, 0.28f, Feature.Boom), new(0.84208f, 0.45f, Feature.Gate), new(0.86864f, -0.4f, Feature.Air),
                new(0.89668f, 0.35f, Feature.Gate), new(0.92308f, 0.21f, Feature.Gate), new(0.95372f, -0.14f, Feature.Boom),
                new(0.97947f, 0f, Feature.Gate)
            }, new float[] { 0.412f, 0.455f, 0.505f }),
            new CourseSpec("雾湾船坞", "Harbour Works", "DOCKS", 16f, new float[] {
                0,0, 0,320, 45,620, 260,765, 520,720, 640,495, 860,440, 1060,640, 1310,690, 1500,510,
                1470,305, 1225,222, 1040,80, 1155,-110, 1490,-180, 1550,-420, 1390,-600, 1040,-610, 815,-506, 746,-262,
                535,-232, 365,-430, 95,-422, -66,-225
            }, new LineSpec[] {
                new(0.02926f, 0f, Feature.Gate), new(0.05788f, 0.48f, Feature.Gate), new(0.08332f, 0.24f, Feature.Boom),
                new(0.10956f, -0.48f, Feature.Gate), new(0.13563f, -0.36f, Feature.Ramp), new(0.17252f, 0.36f, Feature.Gate),
                new(0.20051f, 0.48f, Feature.Air), new(0.22261f, 0f, Feature.Gate), new(0.25107f, -0.24f, Feature.Boom),
                new(0.28272f, 0.36f, Feature.Gate), new(0.30514f, 0.48f, Feature.Gate), new(0.33010f, 0.24f, Feature.Ramp),
                new(0.36699f, -0.24f, Feature.Gate), new(0.39323f, -0.48f, Feature.Air), new(0.41819f, 0.24f, Feature.Gate),
                new(0.44506f, 0.48f, Feature.Boom), new(0.47225f, -0.36f, Feature.Gate), new(0.50135f, -0.48f, Feature.Gate),
                new(0.52632f, -0.24f, Feature.Ramp), new(0.56321f, 0.24f, Feature.Gate), new(0.59485f, 0.12f, Feature.Boom),
                new(0.62267f, 0.48f, Feature.Gate), new(0.64398f, 0.24f, Feature.Air), new(0.67308f, -0.48f, Feature.Gate),
                new(0.70345f, -0.36f, Feature.Gate), new(0.72730f, 0.36f, Feature.Boom), new(0.75338f, 0.12f, Feature.Gate),
                new(0.78121f, 0.48f, Feature.Ramp), new(0.81810f, -0.12f, Feature.Gate), new(0.84576f, -0.48f, Feature.Gate),
                new(0.86945f, -0.36f, Feature.Air), new(0.89664f, 0.36f, Feature.Gate), new(0.92845f, 0f, Feature.Boom),
                new(0.95198f, -0.36f, Feature.Gate), new(0.97551f, 0f, Feature.Gate)
            }, new float[] { 0.071f, 0.239f, 0.399f, 0.623f, 0.835f }),
            new CourseSpec("千瀑峡谷", "Jade Falls", "JADE", 14.5f, new float[] {
                0,0, 32,290, -115,518, -50,726, 205,780, 407,603, 640,662, 738,878, 935,965, 1130,814,
                1120,575, 1350,480, 1555,677, 1810,617, 1920,417, 1785,197, 1496,221, 1350,69, 1495,-155, 1770,-231,
                1830,-449, 1633,-650, 1370,-619, 1157,-409, 952,-490, 845,-734, 572,-827, 357,-688, 439,-406, 650,-237,
                568,-47, 309,-96, 165,-319, -72,-267
            }, new LineSpec[] {
                new(0.02079f, -0.48f, Feature.Gate), new(0.03695f, 0f, Feature.Boom), new(0.05571f, 0.48f, Feature.Gate),
                new(0.07651f, 0.24f, Feature.Air), new(0.09560f, -0.24f, Feature.Gate), new(0.11459f, -0.48f, Feature.Ramp),
                new(0.14081f, -0.12f, Feature.Gate), new(0.16047f, 0.36f, Feature.Boom), new(0.18228f, 0f, Feature.Gate),
                new(0.19878f, -0.36f, Feature.Gate), new(0.21596f, -0.24f, Feature.Air), new(0.23901f, 0.36f, Feature.Gate),
                new(0.25766f, 0.48f, Feature.Ramp), new(0.28387f, -0.12f, Feature.Gate), new(0.30467f, -0.48f, Feature.Gate),
                new(0.32490f, 0f, Feature.Boom), new(0.34309f, 0.48f, Feature.Gate), new(0.36174f, 0.36f, Feature.Air),
                new(0.38004f, -0.24f, Feature.Gate), new(0.40095f, -0.48f, Feature.Boom), new(0.42084f, 0.36f, Feature.Gate),
                new(0.43643f, 0.24f, Feature.Ramp), new(0.46265f, -0.48f, Feature.Gate), new(0.48503f, -0.12f, Feature.Gate),
                new(0.50096f, 0.24f, Feature.Air), new(0.51882f, 0.48f, Feature.Gate), new(0.54085f, 0.36f, Feature.Boom),
                new(0.55961f, -0.36f, Feature.Gate), new(0.57747f, -0.24f, Feature.Ramp), new(0.60368f, 0f, Feature.Gate),
                new(0.62301f, 0.48f, Feature.Air), new(0.64391f, 0.36f, Feature.Gate), new(0.66154f, -0.12f, Feature.Boom),
                new(0.67838f, -0.48f, Feature.Gate), new(0.70098f, 0.24f, Feature.Gate), new(0.72065f, 0.48f, Feature.Ramp),
                new(0.74686f, 0f, Feature.Gate), new(0.76754f, -0.48f, Feature.Boom), new(0.78902f, 0.36f, Feature.Gate),
                new(0.80608f, 0.48f, Feature.Air), new(0.82461f, 0f, Feature.Gate), new(0.84428f, -0.48f, Feature.Gate),
                new(0.86405f, -0.24f, Feature.Boom), new(0.88383f, 0.36f, Feature.Gate), new(0.90044f, 0.24f, Feature.Ramp),
                new(0.92666f, -0.36f, Feature.Gate), new(0.94926f, -0.48f, Feature.Air), new(0.96587f, 0.24f, Feature.Gate),
                new(0.98260f, 0f, Feature.Gate)
            }, new float[] { 0.118f, 0.288f, 0.527f, 0.68f, 0.88f }),
            new CourseSpec("霓虹环城", "Neon Circuit", "NEON", 15.5f, new float[] {
                0,0, 0,340, 95,617, 411,678, 584,540, 579,318, 780,232, 982,423, 935,720, 1150,923,
                1417,847, 1540,622, 1860,562, 2030,785, 2310,746, 2475,519, 2395,225, 2065,198, 1914,38, 2070,-172,
                2455,-270, 2565,-541, 2350,-740, 1990,-678, 1740,-855, 1455,-766, 1380,-486, 1600,-310, 1475,-95, 1200,-153,
                995,-440, 1065,-748, 798,-912, 573,-800, 490,-578, 241,-508, -63,-613, -159,-361
            }, new LineSpec[] {
                new(0.01644f, 0f, Feature.Gate), new(0.03083f, 0.48f, Feature.Ramp), new(0.05156f, -0.12f, Feature.Gate),
                new(0.06586f, -0.48f, Feature.Gate), new(0.07953f, -0.24f, Feature.Boom), new(0.09534f, 0.48f, Feature.Gate),
                new(0.11080f, 0.12f, Feature.Air), new(0.12653f, -0.36f, Feature.Gate), new(0.14065f, 0f, Feature.Boom),
                new(0.15459f, 0.48f, Feature.Gate), new(0.17228f, 0.12f, Feature.Gate), new(0.18738f, -0.36f, Feature.Ramp),
                new(0.20811f, -0.12f, Feature.Gate), new(0.22500f, 0.24f, Feature.Boom), new(0.24198f, 0.48f, Feature.Gate),
                new(0.25476f, -0.12f, Feature.Air), new(0.26959f, -0.48f, Feature.Gate), new(0.28585f, 0f, Feature.Gate),
                new(0.30105f, 0.36f, Feature.Ramp), new(0.32178f, -0.24f, Feature.Gate), new(0.33554f, -0.48f, Feature.Gate),
                new(0.35109f, -0.12f, Feature.Boom), new(0.36842f, 0.48f, Feature.Gate), new(0.38138f, 0.36f, Feature.Air),
                new(0.39505f, -0.24f, Feature.Gate), new(0.41328f, -0.48f, Feature.Ramp), new(0.43401f, 0f, Feature.Gate),
                new(0.44670f, 0.48f, Feature.Gate), new(0.46314f, 0.36f, Feature.Boom), new(0.47914f, -0.36f, Feature.Gate),
                new(0.49370f, -0.48f, Feature.Gate), new(0.50835f, 0.24f, Feature.Air), new(0.52274f, 0.48f, Feature.Gate),
                new(0.53945f, 0.24f, Feature.Ramp), new(0.56018f, -0.24f, Feature.Gate), new(0.57242f, 0f, Feature.Boom),
                new(0.58851f, 0.48f, Feature.Gate), new(0.60620f, 0.24f, Feature.Air), new(0.61889f, -0.36f, Feature.Gate),
                new(0.63301f, 0.12f, Feature.Gate), new(0.65034f, 0.48f, Feature.Ramp), new(0.67107f, 0f, Feature.Gate),
                new(0.68537f, -0.36f, Feature.Boom), new(0.70029f, 0.36f, Feature.Gate), new(0.71558f, 0.48f, Feature.Gate),
                new(0.73220f, 0f, Feature.Air), new(0.74614f, -0.48f, Feature.Gate), new(0.75936f, 0.36f, Feature.Boom),
                new(0.77723f, -0.24f, Feature.Gate), new(0.79278f, -0.36f, Feature.Ramp), new(0.81351f, 0.24f, Feature.Gate),
                new(0.82986f, 0.48f, Feature.Gate), new(0.84675f, -0.12f, Feature.Air), new(0.86033f, -0.48f, Feature.Gate),
                new(0.87499f, -0.24f, Feature.Boom), new(0.89036f, 0.48f, Feature.Gate), new(0.90609f, 0.24f, Feature.Ramp),
                new(0.92682f, -0.12f, Feature.Gate), new(0.93986f, -0.36f, Feature.Boom), new(0.95514f, 0.36f, Feature.Gate),
                new(0.97310f, 0.12f, Feature.Air), new(0.98624f, 0f, Feature.Gate)
            }, new float[] { 0.09f, 0.12f, 0.26f, 0.417f, 0.57f, 0.634f, 0.751f, 0.878f })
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
        public readonly CourseChallenge[] Challenges;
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
            Challenges=CourseChallenge.For(this);
        }

        /// <summary>Steering previews use the same metre table as Frame without rebuilding a 3D pose.</summary>
        internal float BendAt(float distance)
        {
            float s=distance%Length;
            if(s<0) s+=Length;
            int i=FloorToInt(s)%Length;
            return Lerp(bend[i],bend[(i+1)%Length],s-Floor(s));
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
             Sin(-.41f*p.x-.33f*p.z+time*2.2f)*.041f + Sin(.036f*p.x-.05f*p.z+time*.77f)*.23f)*CourseSpec.SeaState(Id);
    }
}
