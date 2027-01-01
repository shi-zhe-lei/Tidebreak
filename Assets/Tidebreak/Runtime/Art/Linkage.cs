using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Geo;

namespace Tidebreak
{
    internal static partial class Foil
    {
        // The outer petals overlap the duct. Their bore clears the moving rotor and spinner.
        static readonly Color32 Inconel=Ink(0x78685f,68);
        internal static Mesh ThrustCollar()
        {
            var g=new Geo();
            for(int j=0;j<16;j++)
            {
                float theta=j*22.5f;
                var a=Polar(theta-10.75f);
                var b=Polar(theta+10.75f);
                var radial=Polar(theta);
                var rear=-Fwd*(j%2==0?.244f:.211f);
                Plate(g,a*.459f,b*.459f,b*.413f+rear,a*.413f+rear,radial*.022f,
                    j%2==0?Inconel:Steel,Carbon);
                g.Beam(radial*.46f,radial*.425f+rear*.85f,.026f,.018f,Titanium);
                g.Beam(a*.413f+rear,b*.413f+rear,.021f,.022f,j%4==0?Neon:SteelHi);
                var mount=radial*.469f-Fwd*.032f;
                g.Tube(mount,mount+radial*.018f,.031f,.025f,Bolt,6);
                g.Tube(mount+radial*.018f,mount+radial*.021f,.013f,.011f,Black,6);
            }
            g.Arc(-Fwd*.071f,.421f,.024f,.042f,0,Tau,36,Inconel);
            g.Arc(-Fwd*.102f,.412f,.017f,.012f,0,Tau,36,Neon);
            return g.Finish("Vectoring petals");
        }

        // Unit length along +Z. The sleeve stops at 55%; the polished rod meets a cross pin on the flap.
        internal static Mesh PushRod()
        {
            var g=new Geo();
            g.Tube(Vector3.zero,Fwd*.55f,.044f,.044f,Steel,12);
            g.Tube(Fwd*.08f,Fwd*.47f,.048f,.048f,Carbon,12);
            g.Tube(Fwd*.48f,Fwd*.56f,.053f,.053f,Copper,12);
            g.Tube(Fwd*.56f,Fwd,.024f,.024f,SteelHi,10);
            for(int j=0;j<2;j++)
            {
                var p=Fwd*j;
                g.Tube(p-Right*.065f,p+Right*.065f,.032f,.032f,Titanium,10);
                for(int k=-1;k<=1;k+=2)
                {
                    var q=p+Right*(k*.044f);
                    g.Box(q,V(.019f,.08f,.104f),Steel);
                    g.Tube(q+Right*(k*.022f),q+Right*(k*.032f),.023f,.022f,Bolt,6);
                }
            }
            return g.Finish("Trim actuator");
        }

        // Accessible from the inspection camera, behind the switch panel and both cooling intakes.
        internal static Mesh InspectionParts()
        {
            var g=new Geo();
            for(int k=-1;k<=1;k+=2)
            {
                var p=V(k*.261f,1.005f,.398f);
                for(int j=0;j<21;j++)
                {
                    var d=Polar(-26+11*j);
                    g.Beam(p+d*.056f,p+d*(j%4==0?.045f:.051f),.002f,.002f,j<3?Heat:White);
                }
                g.Arc(p,.074f,.004f,.011f,0,Tau,32,SteelHi);
                for(int j=0;j<5;j++)
                {
                    var s=V(k*(.382f+j*.014f),.976f,.452f-j*.076f);
                    g.Tube(s,s+V(0,.024f,-.006f),.01f,.007f,SteelHi,8);
                    g.Box(s+V(0,.025f,-.007f),V(.037f,.013f,.013f),j==3?Heat:Rubber);
                    g.Box(s-Right*(k*.025f),V(.007f,.006f,.018f),j<3?Core:Steel);
                }
                // The fins match the pitch of the existing service hatch. Tube heads have recessed hex sockets.
                for(int j=0;j<6;j++)
                {
                    var a=V(k*(1.626f+.016f*j),.576f-.024f*j,-.357f+.222f*j);
                    var b=V(k*2.189f,.535f-.026f*j,-.214f+.222f*j);
                    g.Beam(a,b,.104f,.043f,Carbon);
                    g.Beam(a+Up*.024f,b+Up*.024f,.012f,.012f,j==5?Copper:Steel);
                    for(int pin=0;pin<6;pin++)
                    {
                        var fin=Vector3.Lerp(a,b,.12f+pin*.15f);
                        g.Beam(fin+Up*.022f,fin+V(0,.013f,.055f),.017f,.016f,Titanium);
                    }
                }
                var basePoint=V(k*.951f,.863f,-3.373f);
                g.Beam(basePoint,basePoint+V(-k*.092f,.007f,.017f),.093f,.12f,Black);
                g.Tube(basePoint-Right*.101f,basePoint+Right*.101f,.057f,.057f,Copper,8);
                for(int i=0;i<3;i++)
                {
                    var q=V(k*(1.97f+.014f*i),.54f-.025f*i,-.347f+.222f*i);
                    g.Tube(q,q+Up*.021f,.022f,.022f,SteelHi,8);
                    g.Tube(q+Up*.021f,q+Up*.023f,.012f,.012f,Black,6);
                }
            }
            return g.Finish("Instrument and intercooler internals");
        }

        // The shader billboards four short heat sheets and eight rolling exhaust puffs per nozzle.
        // Each vertex keeps the physical nozzle point. The red byte staggers lifetime along the plume.
        internal static Mesh ExhaustVolume()
        {
            var g=new Geo();
            for(int side=-1;side<=1;side+=2)
            {
                var origin=V(side*1.64f,.113f,-4.29f);
                for(int i=0;i<12;i++)
                {
                    bool smoke=i>=4;
                    var tag=new Color32((byte)(smoke?(i-4)*32:i*64),(byte)(smoke?255:0),0,255);
                    g.Quad(origin-Right-Up,origin+Right-Up,origin+Right+Up,origin-Right+Up,tag);
                }
            }
            var mesh=g.Finish("Thermal wake",false);
            mesh.bounds=new Bounds(V(0,.82f,-6.64f),V(7,5,7));
            return mesh;
        }

        /// <summary>Keep rigging, livery and all three hulls legible beyond the racing camera.</summary>
        internal static Mesh Distant(int skin)
        {
            var l=Livery.All[skin];
            var paint=Ink(l.Body,Coat);
            var stripe=Ink(l.Stripe,Coat);
            var trim=Ink(l.Trim,Ceramic);
            var g=new Geo();
            Loft(g,paint,trim,Carbon,new(-3.25f,0,.13f,.75f,.44f),new(-1.14f,0,.18f,1,.71f),
                new(.58f,0,.18f,.88f,.56f),new(3.87f,0,.24f,.06f,.045f));
            Loft(g,Ink(0x154663,Glass),Black,trim,new(-2.96f,0,.66f,.53f,.13f),
                new(-.84f,0,1.03f,.73f,.66f),new(.21f,0,1.04f,.68f,.52f),new(1.47f,0,.54f,.16f,.08f));
            g.Box(V(0,.17f,-1.3f),V(3.49f,.34f,2.67f),Carbon);
            g.Box(V(0,1.34f,-3.58f),V(3.84f,.124f,.74f),paint);
            g.Box(V(0,1.37f,-3.96f),V(3.83f,.049f,.05f),Heat);
            for(int k=-1;k<=1;k+=2)
            {
                Loft(g,paint,trim,Carbon,new(-3.64f,k*1.64f,.11f,.48f,.46f),
                    new(-2.3f,k*1.74f,.19f,.72f,.69f),new(.61f,k*1.91f,.1f,.55f,.47f),
                    new(3.33f,k*1.67f,.19f,.28f,.25f),new(4.535f,k*1.395f,.295f,.04f,.04f));
                g.Beam(V(k*1.91f,.572f,.61f),V(k*1.4f,.34f,4.52f),.119f,.044f,stripe);
                g.Beam(V(k*.71f,.24f,-2.64f),V(k*.94f,1.31f,-3.52f),.16f,.16f,Carbon);
                g.Box(V(k*2.46f,.19f,-1.03f),V(.71f,.095f,.91f),paint);
                var centre=V(k*1.64f,.113f,-3.54f);
                g.Tube(centre,centre-Fwd*.52f,.55f,.45f,Titanium,10);
                g.Tube(centre-Fwd*.52f,centre-Fwd*.55f,.35f,.34f,Neon,10);
                Stabiliser(g,k,skin,paint,trim,stripe,false);
            }
            return g.Finish("Distant "+l.English);
        }
    }
}
