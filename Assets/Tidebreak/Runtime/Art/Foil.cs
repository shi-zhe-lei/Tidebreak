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

    /// <summary>Twin stepped sponsons, stressed bridge, underbody, jet nozzles and a faceted smoke canopy.</summary>
    internal static class Foil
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

        /// <summary>Build a single draw-call hull, using +Z as the bow. Origin sits just above the keel.</summary>
        public static Mesh Build(int index)
        {
            var l=Livery.All[index];
            var c=Ink(l.Body,Coat); var ivory=Ink(l.Trim,Coat); var stripe=Ink(l.Stripe,Coat);
            var g=new Geo();
            // Double chine and narrow centre nose.
            Loft(g,Black,Steel,Rubber,new(-3.05f,0,-.13f,.84f,.29f),new(-1,0,-.09f,1,.44f),
                new(1.3f,0,-.08f,.72f,.33f),new(3.1f,0,.06f,.32f,.12f),new(3.73f,0,.16f,.04f,.035f));
            Loft(g,ivory,c,Black,new(-2.92f,0,.24f,.88f,.31f),new(-1.78f,0,.33f,.98f,.47f),
                new(-.16f,0,.39f,.93f,.44f),new(1.5f,0,.31f,.69f,.30f),
                new(3.08f,0,.21f,.35f,.18f),new(3.76f,0,.17f,.035f,.042f));
            Loft(g,c,c,c,new(.59f,0,.62f,.46f,.096f),new(1.53f,0,.59f,.43f,.054f),
                new(3.14f,0,.335f,.24f,.08f),new(3.8f,0,.19f,.028f,.025f));
            // Canopy seal, smoky clearcoat and the rear spine.
            Loft(g,Black,Black,Steel,new(-1.87f,0,.72f,.56f,.1f),new(-1,0,.89f,.78f,.42f),
                new(.18f,0,.82f,.75f,.39f),new(1.18f,0,.633f,.41f,.12f),new(1.45f,0,.625f,.19f,.038f));
            var glass=Ink(0x103f58,Glass);
            Loft(g,glass,glass,Black,new(-1.64f,0,.86f,.58f,.24f),new(-.88f,0,.956f,.75f,.475f),
                new(.07f,0,.92f,.74f,.37f),new(.96f,0,.742f,.5f,.16f),new(1.32f,0,.67f,.18f,.03f));
            Loft(g,c,ivory,Black,new(-3.08f,0,.37f,.47f,.22f),new(-1.84f,0,.81f,.62f,.37f),
                new(-1.12f,0,1.05f,.65f,.366f),new(-.87f,0,1.29f,.46f,.151f));
            g.Quad(V(-.19f,1.452f,-.89f),V(.19f,1.452f,-.89f),V(.15f,1.31f,.08f),V(-.15f,1.31f,.08f),ivory);
            // Roof scoop.
            g.Box(V(0,1.37f,-1.24f),V(.52f,.15f,.46f),Black,Quaternion.Euler(-12,0,0));
            for(int j=0;j<5;j++)
                g.Box(V(0,1.255f-j*.087f,-1.75f-j*.216f),V(.66f-j*.045f,.066f,.102f),Steel,Quaternion.Euler(-22,0,0));

            for(int k=-1;k<=1;k+=2)
            {
                // Swept lifting surfaces with a dark slot between them and the spray rail.
                Plate(g,V(k*.64f,.46f,1.65f),V(k*1.83f,.27f,.88f),V(k*2.18f,.12f,-2.63f),
                    V(k*.68f,.42f,-2.39f),Up*.24f,ivory,Black);
                Plate(g,V(k*.72f,.5f,1.25f),V(k*1.93f,.323f,.19f),V(k*1.91f,.255f,-.31f),
                    V(k*.72f,.465f,.74f),Up*.04f,c,Rubber);
                for(int j=0;j<5;j++)
                    g.Box(V(k*1.01f,.455f,-.4f-j*.252f),V(.39f,.048f,.147f),Black,Quaternion.Euler(3,k*9,-k*12));
                // Front planing edges, inset pinstripes and white sponsor panels.
                Loft(g,c,ivory,Black,new(-3.41f,k*1.63f,.11f,.49f,.45f),new(-2.14f,k*1.74f,.19f,.674f,.596f),
                    new(-.43f,k*1.86f,.096f,.623f,.513f),new(1.37f,k*1.87f,.052f,.475f,.398f),
                    new(3.45f,k*1.63f,.143f,.28f,.244f),new(4.53f,k*1.4f,.254f,.04f,.047f));
                Loft(g,Black,Black,Steel,new(-3.54f,k*1.63f,-.16f,.42f,.192f),new(-1.99f,k*1.78f,-.272f,.602f,.228f),
                    new(1.2f,k*1.88f,-.19f,.456f,.22f),new(3.55f,k*1.6f,.059f,.218f,.151f),new(4.52f,k*1.4f,.232f,.035f,.04f));
                g.Quad(V(k*1.62f,.62f,-.44f),V(k*1.99f,.62f,-.44f),V(k*2.053f,.464f,1.37f),V(k*1.76f,.464f,1.37f),ivory);
                g.Quad(V(k*1.76f,.464f,1.37f),V(k*2.053f,.464f,1.37f),V(k*1.74f,.40f,3.44f),V(k*1.66f,.40f,3.44f),ivory);
                g.Quad(V(k*1.50f,.622f,-.43f),V(k*1.596f,.622f,-.43f),V(k*1.736f,.46f,1.37f),V(k*1.66f,.46f,1.37f),stripe);
                g.Quad(V(k*1.66f,.46f,1.37f),V(k*1.736f,.46f,1.37f),V(k*1.64f,.397f,3.46f),V(k*1.587f,.397f,3.46f),stripe);
                for(int j=0;j<3;j++)
                {
                    float z=.83f-j*.282f;
                    g.Beam(V(k*1.67f,.548f+j*.024f,z),V(k*2.14f,.515f+j*.024f,z+.16f),.10f,.038f,Black);
                }
                // Nacelle fairing and side cooling vanes.
                Loft(g,ivory,c,Black,new(-3.56f,k*1.68f,.36f,.434f,.32f),new(-2.06f,k*1.73f,.59f,.54f,.32f),
                    new(-1.27f,k*1.86f,.59f,.49f,.24f),new(-.97f,k*1.85f,.57f,.425f,.15f));
                g.Box(V(k*1.84f,.621f,-.919f),V(.638f,.182f,.063f),Black);
                g.Box(V(k*1.84f,.608f,-.881f),V(.455f,.03f,.027f),Core);
                Number(g,l.Number,V(k*1.73f-.25f,.919f,-2.06f),Right*.33f,V(0,-.043f,.49f),Black);
                for(int j=0;j<6;j++)
                    g.Box(V(k*(2.444f-.005f*j),.194f,-1.97f+j*.173f),V(.063f,.34f,.105f),Black,Quaternion.Euler(-21,0,0));
                g.Beam(V(k*2.458f,.23f,-.61f),V(k*2.406f,.184f,.11f),.067f,.065f,White);
                g.Beam(V(k*2.187f,.205f,2.29f),V(k*1.915f,.259f,3.51f),.058f,.076f,Core);
                // Outboard canard and forked high tail.
                Plate(g,V(k*2.16f,.11f,.17f),V(k*2.762f,.29f,-.75f),V(k*2.72f,.23f,-1.46f),V(k*2.22f,.08f,-1.36f),Up*.081f,c,Black);
                Plate(g,V(k*1.711f,.705f,-2.06f),V(k*2.114f,1.892f,-3.47f),V(k*2.16f,1.932f,-3.987f),
                    V(k*1.76f,.593f,-3.423f),Right*k*.115f,c,ivory);
                g.Quad(V(k*1.907f,1.218f,-2.666f),V(k*2.04f,1.60f,-3.142f),
                    V(k*2.089f,1.618f,-3.86f),V(k*1.977f,1.285f,-3.704f),ivory);
                g.Beam(V(k*2.1f,1.883f,-3.444f),V(k*2.143f,1.941f,-4),.108f,.088f,stripe);
                g.Box(V(k*1.79f,.698f,-3.422f),V(.618f,.071f,.168f),Ink(0xff422d,Glow));
                // Counter-rotating jet stacks with hot annuli.
                var nozzle=V(k*1.64f,.067f,-3.25f);
                g.Tube(nozzle,nozzle-Fwd*.51f,.50f,.453f,Black,20);
                g.Tube(nozzle-Fwd*.36f,nozzle-Fwd*.48f,.47f,.455f,SteelHi,20,false);
                g.Tube(nozzle-Fwd*.49f,nozzle-Fwd*.68f,.442f,.398f,Steel,20);
                g.Arc(nozzle-Fwd*.688f,.363f,.087f,.028f,0,Tau,28,Core);
                g.Arc(nozzle-Fwd*.702f,.25f,.217f,.024f,0,Tau,22,Ink(0x169cde,Glow));
                g.Tube(nozzle-Fwd*.65f,nozzle-Fwd*.827f,.158f,.071f,White,12);
                for(int j=0;j<10;j++)
                {
                    float theta=Tau*j/10;
                    var r=V(Cos(theta),Sin(theta),0);
                    g.Beam(nozzle+r*.48f-Fwd*.11f,nozzle+r*.412f-Fwd*.647f,.084f,.059f,Rubber);
                }
            }
            g.Box(V(0,.223f,-2.997f),V(1.605f,.44f,.258f),Black);
            g.Box(V(0,.385f,-3.135f),V(1.43f,.052f,.059f),Ink(0xff3721,Glow));
            for(int j=-4;j<=4;j++)
                g.Box(V(.157f*j,.15f,-3.135f),V(.085f,.19f,.11f),Steel,Quaternion.Euler(0,0,12));
            Plate(g,V(-1.89f,1.23f,-3.25f),V(1.89f,1.23f,-3.25f),V(1.97f,1.26f,-3.694f),
                V(-1.97f,1.26f,-3.694f),Up*.112f,c,Black);
            g.Box(V(0,1.222f,-3.717f),V(1.54f,.09f,.044f),White);
            for(int i=-1;i<=1;i+=2) g.Beam(V(.67f*i,.46f,-2.81f),V(i*.88f,1.17f,-3.417f),.13f,.104f,Steel);
            return g.Finish("TB–"+l.Number.ToString("00")+" / "+l.English);
        }
    }
}
