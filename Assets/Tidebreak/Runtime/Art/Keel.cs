using UnityEngine;
using static Tidebreak.Geo;

namespace Tidebreak
{
    internal static partial class Foil
    {
        /// <summary>Replaceable keel shoes follow the two planing steps. Only the local boat carries hardware.</summary>
        static void Keel(Geo g,Livery l,Color32 paint,Color32 trim,Color32 stripe,bool detail)
        {
            // The plate laps over the skin at the chine so no open seam is visible on a jump.
            Loft(g,Carbon,Black,Titanium,new(-3.095f,0,-.423f,.441f,.082f),
                new(-2.36f,0,-.478f,.58f,.092f),new(-1.064f,0,-.526f,.606f,.104f),
                new(.43f,0,-.402f,.482f,.096f),new(1.505f,0,-.284f,.35f,.092f),
                new(2.72f,0,-.041f,.182f,.082f),new(3.34f,0,.108f,.073f,.041f));
            for(int k=-1;k<=1;k+=2)
            {
                g.Beam(V(k*.411f,-.487f,-3.09f),V(k*.55f,-.542f,-2.36f),.099f,.068f,paint);
                g.Beam(V(k*.55f,-.542f,-2.36f),V(k*.527f,-.571f,-1.06f),.101f,.073f,paint);
                g.Beam(V(k*.527f,-.571f,-1.06f),V(k*.342f,-.342f,1.48f),.095f,.07f,paint);
                g.Beam(V(k*.342f,-.342f,1.48f),V(k*.057f,.069f,3.32f),.061f,.058f,trim);
                Runner(g,k,paint,trim,stripe,detail);
            }
            if(!detail) return;

            // Keep stencils, hinge plates and locks in one sloped plane rather than floating off the skin.
            Vector3 Hatch(float x,float z,float depth=0)=>V(x,-.651f+.088f*(z+1.064f)-depth,z);
            Plate(g,Hatch(-.418f,-1.02f),Hatch(.418f,-1.02f),Hatch(.327f,.356f),
                Hatch(-.327f,.356f),-Up*.076f,Carbon,Black);
            Plate(g,Hatch(-.358f,-.944f,.014f),Hatch(.358f,-.944f,.014f),Hatch(.287f,.281f,.014f),
                Hatch(-.287f,.281f,.014f),-Up*.025f,Steel,Black);
            Number(g,l.Number,Hatch(.216f,.014f,.022f),V(0,-.0352f,-.4f),-Right*.432f,Enamel);
            for(int k=-1;k<=1;k+=2)
            {
                for(int j=0;j<3;j++) Fastener(g,Hatch(k*(.371f-.037f*j),-.884f+j*.534f,.008f),-Up,.026f);
                g.Beam(Hatch(k*.265f,-.91f,.027f),Hatch(k*.244f,.205f,.027f),.024f,.018f,stripe);
                g.Beam(Hatch(k*.139f,-.771f,.023f),Hatch(k*.085f,-.862f,.023f),.063f,.028f,Copper);
            }
            g.Beam(Hatch(-.292f,.193f,.025f),Hatch(.292f,.193f,.025f),.08f,.033f,Titanium);
            // Recessed aft cooling duct with staggered vanes.
            Vector3 Vent(float x,float z,float d)=>V(x,-.66f-(z+1.064f)*.047f-d,z);
            Plate(g,Vent(-.416f,-2.66f,0),Vent(.416f,-2.66f,0),Vent(.448f,-1.179f,0),
                Vent(-.448f,-1.179f,0),-Up*.095f,Mask,Steel);
            for(int k=-1;k<=1;k+=2)
            {
                g.Beam(Vent(k*.395f,-2.59f,.013f),Vent(k*.418f,-1.212f,.013f),.053f,.046f,Titanium);
                for(int j=0;j<9;j++)
                {
                    var start=Vent(k*.035f,-2.55f+.147f*j,.022f);
                    g.Beam(start,start+V(k*.355f,.009f,.084f),.082f,.051f,j%4==0?SteelHi:Titanium);
                }
            }
            g.Beam(Vent(0,-2.67f,.038f),Vent(0,-1.147f,.038f),.071f,.068f,Black);
            g.Beam(Hatch(0,.451f,.008f),V(0,-.389f,1.526f),.188f,.051f,Carbon);
            g.Beam(V(0,-.389f,1.526f),V(0,-.137f,2.709f),.112f,.053f,Black);
            g.Beam(V(0,-.137f,2.709f),V(0,.058f,3.342f),.085f,.052f,stripe);
        }

        /// <summary>Two bevelled water intakes, foil tips and sacrificial runners share the outer hull datum.</summary>
        static void Runner(Geo g,int k,Color32 paint,Color32 trim,Color32 stripe,bool detail)
        {
            Vector3 Intake(float x,float z,float d=0)=>V(k*(1.862f+.061f*z+x),-.522f+.043f*z-d,z);
            Plate(g,Intake(-.302f,-1.456f),Intake(.302f,-1.456f),Intake(.231f,.498f),
                Intake(-.231f,.498f),-Up*.201f,Black,Steel);
            for(int side=-1;side<=1;side+=2)
            {
                g.Beam(Intake(side*.29f,-1.44f,.018f),Intake(side*.221f,.476f,.018f),.076f,.053f,Titanium);
                g.Beam(Intake(side*.221f,.476f,.018f),V(k*(1.878f+side*.149f),-.395f,1.465f),.07f,.094f,paint);
                g.Beam(V(k*(1.878f+side*.149f),-.395f,1.465f),V(k*(1.783f+side*.069f),-.172f,2.87f),
                    .049f,.065f,trim);
            }
            if(!detail) return;
            for(int j=0;j<13;j++)
            {
                float z=-1.344f+.138f*j;
                float w=.268f-j*.0057f;
                var a=Intake(-w,z,.018f);var b=Intake(w,z+.048f,.018f);
                g.Beam(a,b,.057f,.029f,Steel);
                g.Beam(a-Up*.018f,b-Up*.018f,.023f,.012f,Titanium);
            }
            g.Beam(Intake(0,-1.423f,.045f),Intake(0,.456f,.045f),.052f,.025f,Carbon);
            for(int side=-1;side<=1;side+=2)
            {
                Fastener(g,Intake(side*.288f,-1.338f,.047f),-Up,.022f);
                Fastener(g,Intake(side*.221f,.386f,.047f),-Up,.022f);
                g.Beam(V(k*(1.743f+side*.293f),-.508f,-2.176f),Intake(side*.289f,-1.431f),.066f,.068f,Carbon);
                g.Beam(V(k*(1.743f+side*.293f),-.508f,-2.176f),V(k*(1.64f+side*.199f),-.396f,-3.424f),
                    .064f,.056f,Titanium);
            }
            Plate(g,V(k*1.246f,-.698f,-2.289f),V(k*2.323f,-.698f,-2.66f),
                V(k*2.19f,-.698f,-1.923f),V(k*1.431f,-.698f,-1.587f),-Up*.054f,Carbon,Steel);
            g.Beam(V(k*1.29f,-.703f,-2.261f),V(k*2.29f,-.703f,-2.61f),.053f,.024f,stripe);
            g.Beam(V(k*1.435f,-.692f,-1.59f),V(k*2.192f,-.692f,-1.912f),.052f,.049f,paint);
            for(int j=0;j<3;j++)
            {
                var basePos=V(k*(1.81f+j*.094f),-.708f,-2.221f-.031f*j);
                g.Beam(basePos,basePos+V(k*.091f,0,.178f),.043f,.014f,j==2?stripe:trim);
            }
        }
    }
}
