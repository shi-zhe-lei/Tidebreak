using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Geo;

namespace Tidebreak
{
    /// <summary>Racing livery and hull number. Paint choices do not affect collision or acceleration.</summary>
    public readonly struct Livery
    {
        public readonly int Body, Trim, Stripe, Number;
        public readonly string Chinese, English;
        Livery(int body,int trim,int stripe,int number,string chinese,string english)
        {
            Body=body; Trim=trim; Stripe=stripe; Number=number; Chinese=chinese; English=english;
        }
        public static readonly Livery[] All = {
            new(0xff4122,0xfff7de,0xffc421,7,"游隼","PEREGRINE"),
            new(0x1565ed,0xf1ffff,0x39ffeb,12,"蓝鲸","BLUEFIN"),
            new(0x323249,0xffcfe7,0xff3868,21,"夜莺","NIGHTINGALE"),
            new(0xffbb0b,0x263043,0xfffae1,36,"日珥","SOLARIS"),
            new(0x08b39a,0xf9ffe9,0xcfff40,55,"翠鸟","KINGFISHER"),
            new(0x8345fa,0xffede5,0xecfe39,88,"风暴","TEMPEST")
        };
    }

    /// <summary>Shared sections, solid wings, digit stencils and paint for the racing hydrofoil.</summary>
    internal static partial class Foil
    {
        readonly struct Station
        {
            public readonly float Z, X, Y, W, H;
            public Station(float z,float x,float y,float w,float h) {Z=z; X=x; Y=y; W=w; H=h;}
            public Vector3 Section(int index)
            {
                var u=SectionPoints[index%8];
                return V(X+W*u.x,Y+H*u.y,Z);
            }
        }

        static readonly Vector2[] SectionPoints =
        {
            new(-.62f,1),new(.62f,1),new(1,.36f),new(.93f,-.48f),
            new(.52f,-1),new(-.52f,-1),new(-.93f,-.48f),new(-1,.36f)
        };
        static readonly Color32 Black=Ink(0x111d2c,Coat), Rubber=Ink(0x0f1927);
        static readonly Color32 Steel=Ink(0x475269,Alloy), SteelHi=Ink(0xb4c1cc,Alloy);
        static readonly Color32 Core=Ink(0x8dffff,Glow), White=Ink(0xfffbef,Glow);

        static void Loft(Geo g,Color32 paint,Color32 side,Color32 bottom,params Station[] cross)
        {
            for(int i=0;i<8;i++)
            {
                var f=cross[0]; var b=cross[cross.Length-1];
                g.Tri(V(f.X,f.Y,f.Z),f.Section(i),f.Section(i+1),side);
                g.Tri(V(b.X,b.Y,b.Z),b.Section(i+1),b.Section(i),bottom);
                for(int j=1;j<cross.Length;j++)
                {
                    var a=cross[j-1]; var d=cross[j];
                    var c=i switch {0 or 1 or 7=>paint,2 or 6=>side,_=>bottom};
                    g.Quad(a.Section(i),d.Section(i),d.Section(i+1),a.Section(i+1),c);
                }
            }
        }

        /// <summary>A real thickness trailing edge is retained even from behind the boat.</summary>
        static void Plate(Geo g,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 thickness,Color32 paint,Color32 underside)
        {
            g.Quad(a,b,c,d,paint); g.Quad(a-thickness,d-thickness,c-thickness,b-thickness,underside);
            g.Quad(a,b,b-thickness,a-thickness,underside); g.Quad(c,d,d-thickness,c-thickness,underside);
            g.Quad(b,c,c-thickness,b-thickness,paint); g.Quad(d,a,a-thickness,d-thickness,paint);
        }

        static readonly int[] DigitMask = {63,6,91,79,102,109,125,7,127,111};
        /// <summary>Two slanted racing digits made from paint geometry so skins need no texture downloads.</summary>
        static void Number(Geo g,int number,Vector3 basePos,Vector3 right,Vector3 up,Color32 paint)
        {
            for(int i=0;i<2;i++)
            {
                int mask=DigitMask[i==0?number/10:number%10];
                Vector3 Pt(float x,float y)=>basePos+(x+i*.72f+.17f*y)*right+y*up;
                void Bar(int bit,float x,float y,float w,float h)
                {
                    if((mask & (1<<bit))!=0)
                        g.Quad(Pt(x,y),Pt(x+w,y),Pt(x+w,y+h),Pt(x,y+h),paint);
                }
                Bar(0,0,.82f,.61f,.18f);Bar(1,.43f,.5f,.18f,.46f);Bar(2,.43f,.06f,.18f,.47f);
                Bar(3,0,0,.61f,.18f);Bar(4,0,.06f,.18f,.44f);Bar(5,0,.5f,.18f,.46f);Bar(6,0,.41f,.61f,.18f);
            }
        }
    }
}
