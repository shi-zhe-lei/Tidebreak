using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Geo;

namespace Tidebreak
{
    internal static partial class Foil
    {
        static Vector3 Polar(float degrees)
        {
            float a=degrees*Deg2Rad;
            return V(Cos(a),Sin(a),0);
        }

        /// <summary>Layered bypass duct. The slip ring sits behind a set of separate moving blades.</summary>
        static void Jet(Geo g,int k,Color32 paint,bool detail)
        {
            var origin=V(k*1.64f,.113f,-3.32f);
            var rear=-Fwd;
            int count=detail?36:16;
            g.Tube(origin+Fwd*.21f,origin+rear*.29f,.543f,.526f,Carbon,count);
            g.Tube(origin+rear*.24f,origin+rear*.32f,.55f,.56f,Titanium,count,false);
            g.Tube(origin+rear*.32f,origin+rear*.57f,.54f,.485f,Steel,count,false);
            g.Tube(origin+rear*.57f,origin+rear*.69f,.485f,.46f,Black,count,false);
            g.Arc(origin+rear*.697f,.466f,.067f,.057f,0,Tau,count,Titanium);
            g.Arc(origin+rear*.694f,.425f,.033f,.019f,0,Tau,count,Black);
            g.Arc(origin+rear*.672f,.392f,.043f,.026f,0,Tau,count,Neon);
            g.Tube(origin+rear*.436f,origin+rear*.666f,.334f,.352f,Carbon,count,false);
            g.Tube(origin+rear*.436f,origin+rear*.459f,.356f,.356f,Ink(0x045878,Glow),count);
            g.Arc(origin+rear*.494f,.295f,.079f,.016f,0,Tau,count,Core);
            if(!detail)
            {
                g.Tube(origin+rear*.452f,origin+rear*.723f,.19f,.071f,White,12);
                return;
            }
            for(int j=0;j<18;j++)
            {
                float angle=j*20;
                var a=Polar(angle-8.7f); var b=Polar(angle+8.7f);
                var p=origin+rear*.352f;
                var q=origin+rear*.739f;
                Plate(g,p+a*.556f,p+b*.556f,q+b*.468f,q+a*.468f,Polar(angle)*.033f,
                    j%3==0?SteelHi:Titanium,Black);
                g.Quad(p+a*.56f,p+b*.56f,p+b*.534f+rear*.108f,p+a*.534f+rear*.108f,j%3==0?paint:Carbon);
                var d=Polar(angle);
                g.Beam(p+d*.561f,q+d*.467f,.029f,.026f,Black);
                g.Arc(origin+rear*.733f,.453f,.026f,.014f,(angle-6)*Deg2Rad,(angle+6)*Deg2Rad,3,j%3==0?Core:Steel);
                if(j%3==0) Fastener(g,p+d*.568f,d,.027f);
            }
            for(int j=0;j<3;j++)
            {
                var p=origin+Polar(j*39+47)*.541f;
                g.Tube(p+Fwd*.087f,p+Fwd*.533f,.036f,.037f,Copper,8);
                g.Tube(p+Fwd*.18f,p+Fwd*.25f,.054f,.054f,SteelHi,8);
            }
        }

        /// <summary>Twisted blades meet a tapered spinner. Opposite engines have opposite blade pitch.</summary>
        public static Mesh Rotor(int side)
        {
            var g=new Geo();
            for(int i=0;i<12;i++)
            {
                var a=Polar(i*30); var b=Polar(i*30+side*18);
                var p=Polar(i*30+side*28); var q=Polar(i*30+side*39);
                g.Quad(a*.091f-Fwd*.069f,b*.119f,p*.316f+Fwd*.036f,q*.307f-Fwd*.011f,Titanium);
                g.Beam(a*.112f-Fwd*.071f,q*.307f-Fwd*.016f,.016f,.017f,i%3==0?Core:Black);
            }
            g.Tube(Fwd*.059f,Fwd*-.073f,.149f,.138f,Steel,20);
            g.Tube(Fwd*-.074f,Fwd*-.112f,.139f,.122f,Neon,20);
            g.Tube(Fwd*-.112f,Fwd*-.213f,.122f,.027f,Titanium,20);
            g.Arc(-Fwd*.188f,.052f,.036f,.009f,0,Tau,16,White);
            return g.Finish("Impeller "+side);
        }

        static void Diffuser(Geo g,Color32 paint,Color32 trim,Color32 stripe,bool detail)
        {
            g.Box(V(0,.114f,-3.193f),V(1.52f,.574f,.161f),Black);
            g.Box(V(0,.267f,-3.286f),V(1.384f,.12f,.079f),Rubber);
            for(int j=-6;j<=6;j++)
                g.Box(V(j*.102f,.281f,-3.331f),V(.084f,.057f,.031f),Abs(j)==6?White:Heat);
            for(int j=-4;j<=4;j++)
            {
                float x=j*.155f;
                var u=V(x,.063f,-3.319f);
                Plate(g,u+V(0,.112f,.194f),u+V(0,.116f,-.039f),u+V(0,-.25f,-.253f),
                    u+V(0,-.37f,.324f),Right*.05f,j%2==0?Steel:Carbon,Black);
                if(detail) g.Beam(u+V(0,.116f,-.039f),u+V(0,-.25f,-.253f),.048f,.021f,Titanium);
            }
            for(int k=-1;k<=1;k+=2)
            {
                var p=V(k*.755f,.62f,-2.682f);
                g.Beam(p-Up*.32f,p+V(k*.221f,.694f,-.718f),.164f,.148f,Carbon);
                g.Beam(p+V(k*.062f,-.061f,-.314f),p+V(k*.218f,.623f,-.776f),.086f,.097f,trim);
                g.Tube(p+V(0,-.144f,-.356f),p+V(k*.191f,.631f,-.842f),.044f,.036f,Copper,8);
                if(detail)
                {
                    g.Box(p+V(0,-.125f,-.332f),V(.193f,.262f,.177f),Steel);
                    Fastener(g,p+V(0,-.097f,-.419f),-Fwd,.044f);
                    for(int j=0;j<4;j++)
                        g.Box(V(k*(.962f+.073f*j),.26f,-2.737f),V(.054f,.097f,.35f),stripe);
                }
            }
            Plate(g,V(-1.776f,1.352f,-3.225f),V(1.776f,1.352f,-3.225f),
                V(1.91f,1.341f,-3.559f),V(-1.91f,1.341f,-3.559f),Up*.112f,paint,Carbon);
            g.Box(V(0,1.343f,-3.29f),V(3.64f,.052f,.064f),stripe);
            g.Box(V(0,1.254f,-3.561f),V(1.2f,.045f,.057f),White);
            if(detail)
            {
                var rear=V(0,.553f,-3.212f);
                g.Box(rear,V(.93f,.225f,.041f),Carbon);
                Insignia(g,rear+V(-.112f,-.078f,-.023f),Right*.174f,Up*.161f,Enamel);
                for(int k=-1;k<=1;k+=2)
                {
                    for(int j=0;j<3;j++)
                    {
                        var p=rear+V(k*(.197f+j*.08f),-.048f,-.026f);
                        g.Beam(p,p+V(.044f,.096f,0),.018f,.028f,j==1?trim:stripe);
                    }
                    Fastener(g,rear+V(k*.414f,0,-.024f),-Fwd,.026f);
                }
            }
        }

        /// <summary>Split trim tabs pivot at the hinge on the rear wing, independently of the fairings.</summary>
        static void Flaps(Geo g,int side)
        {
            for(int k=-1;k<=1;k+=2)
            {
                if(side!=0 && k!=side) continue;
                var origin=side==0?V(0,1.34f,-3.56f):Vector3.zero;
                Plate(g,origin+V(k*.05f,0,0),origin+V(k*1.86f,0,0),origin+V(k*1.937f,.112f,-.399f),
                    origin+V(k*.084f,.112f,-.352f),Up*.05f,Carbon,Steel);
                g.Beam(origin+V(k*.083f,.109f,-.354f),origin+V(k*1.93f,.112f,-.402f),.037f,.046f,Heat);
                for(int j=0;j<4;j++)
                {
                    var p=origin+V(k*(.324f+j*.429f),0,0);
                    g.Tube(p-Right*.065f,p+Right*.066f,.04f,.04f,Titanium,8);
                }
            }
        }

        public static Mesh TrimTab(int side)
        {
            var g=new Geo();
            Flaps(g,side);
            return g.Finish("Servo tab "+side);
        }
    }
}
