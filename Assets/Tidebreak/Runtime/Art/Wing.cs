using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Geo;

namespace Tidebreak
{
    internal static partial class Foil
    {
        /// <summary>Carry the same three-part sail insignia as the menu onto metal and carbon panels.</summary>
        static void Insignia(Geo g,Vector3 origin,Vector3 u,Vector3 v,Color32 color)
        {
            Vector3 P(float x,float y)=>origin+x*u+(1-y)*v;
            g.Tri(P(0,.79f),P(.79f,0),P(.53f,.78f),color);
            g.Quad(P(.63f,.79f),P(.85f,.11f),P(1.14f,.67f),P(.86f,.79f),color);
            g.Quad(P(.12f,.87f),P(.87f,.87f),P(1.31f,.68f),P(1.04f,1),color);
        }

        /// <summary>Outrigger service cowl, inlet mouth, deck louvres, navigation lamps and planing fins.</summary>
        static void Nacelle(Geo g,int k,int number,Color32 paint,Color32 trim,Color32 stripe,bool detail)
        {
            Loft(g,trim,paint,Carbon,
                new(-3.61f,k*1.65f,.407f,.392f,.257f),new(-3.13f,k*1.692f,.541f,.523f,.314f),
                new(-2.513f,k*1.735f,.607f,.597f,.39f),new(-1.522f,k*1.791f,.556f,.537f,.344f),
                new(-1.041f,k*1.842f,.481f,.447f,.264f),new(-.911f,k*1.852f,.512f,.407f,.122f));
            var cover=V(k*1.749f,.999f,-2.42f);
            var crown=V(0,-.097f,1);
            g.Quad(cover-Right*.34f,cover+Right*.34f,cover+Right*.34f+crown*.83f,cover-Right*.34f+crown*.83f,trim);
            Number(g,number,cover+V(-.303f,.009f,.061f),Right*.41f,crown*.621f,ColorForDigits(trim));
            var inlet=V(k*1.844f,.642f,-.937f);
            g.Box(inlet,V(.755f,.194f,.102f),Black,Quaternion.Euler(-18,0,0));
            g.Box(inlet+V(0,-.043f,.071f),V(.58f,.039f,.028f),Core);
            for(int j=-3;j<=3;j++)
                g.Box(inlet+V(j*.098f,.017f,.062f),V(.018f,.109f,.026f),Titanium,Quaternion.Euler(-18,0,0));
            // Side intake sweeps into the hull. The inner face is recessed behind the surround.
            Vector3 Side(float y,float z,float lift=0)=>V(k*(2.486f+z*.006f+lift),y,z);
            g.Quad(Side(.377f,-2.26f),Side(.296f,-.852f),Side(-.044f,-1.203f),Side(-.122f,-2.09f),Rubber);
            g.Beam(Side(.384f,-2.28f),Side(.293f,-.844f),.078f,.068f,paint);
            g.Beam(Side(-.125f,-2.097f),Side(-.057f,-1.184f),.071f,.049f,Titanium);
            for(int j=0;j<(detail?9:5);j++)
            {
                float t=j/(detail?8f:4f);
                var a=Side(.346f-.057f*t,-2.135f+1.18f*t,.019f);
                var b=Side(-.074f+.028f*t,-1.967f+.718f*t,.022f);
                g.Beam(a,b,.039f,.048f,j==0?stripe:Steel);
            }
            g.Beam(V(k*2.477f,.124f,-.766f),V(k*2.45f,.114f,.543f),.072f,.093f,Black);
            g.Beam(V(k*2.511f,.124f,-.694f),V(k*2.477f,.116f,.512f),.055f,.048f,k<0?Heat:Neon);
            // The headlight frame follows the outer chine instead of penetrating it.
            var lamp0=V(k*2.19f,.316f,2.264f);
            var lamp1=V(k*1.96f,.332f,3.19f);
            var lamp2=V(k*1.731f,.305f,3.815f);
            for(int j=0;j<2;j++)
            {
                var start=j==0?lamp0:lamp1;var end=j==0?lamp1:lamp2;
                g.Beam(start,end,.138f,.078f,Black);
                var lift=V(k*.026f,.039f,0);
                g.Beam(start+lift,end+lift,.084f,.045f,j==0?Core:White);
            }
            g.Beam(V(k*1.978f,.437f,1.02f),V(k*1.952f,.439f,1.907f),.043f,.033f,stripe);
            Plate(g,V(k*2.244f,.047f,.121f),V(k*2.837f,.28f,-.644f),V(k*2.779f,.32f,-1.485f),
                V(k*2.234f,.073f,-1.076f),Up*.081f,paint,Carbon);
            g.Beam(V(k*2.833f,.286f,-.643f),V(k*2.789f,.337f,-1.49f),.062f,.046f,stripe);
            if(!detail) return;
            for(int n=0;n<6;n++)
            {
                float z=-.459f+n*.222f;
                var a=V(k*(1.625f+n*.016f),.599f-n*.024f,z);
                var b=V(k*2.196f,.558f-n*.026f,z+.143f);
                g.Beam(a,b,.127f,.032f,Black);
                g.Beam(a+Up*.023f,b+Up*.023f,.044f,.021f,Titanium);
            }
            for(int j=-1;j<=1;j+=2)
            {
                var q=cover+Right*(j*.37f);
                g.Beam(q,q+crown*.81f,.029f,.021f,Carbon);
                Fastener(g,q+Up*.012f,Up,.031f);
                Fastener(g,q+crown*.79f,Up,.028f);
            }
            // Flush filler cap with bayonet lock and two recessed fasteners.
            var cap=V(k*1.663f,.48f,1.715f);
            g.Tube(cap-Up*.091f,cap,.132f,.128f,Carbon,16);
            g.Tube(cap,cap+Up*.008f,.101f,.103f,SteelHi,16);
            g.Tube(cap+Up*.008f,cap+Up*.015f,.085f,.085f,Steel,16);
            g.Box(cap+Up*.025f,V(.105f,.023f,.039f),stripe,Quaternion.Euler(0,29,0));
            for(int j=0;j<3;j++)
            {
                var marker=V(k*(1.771f+.026f*j),.445f,2.597f-.097f*j);
                g.Beam(marker,marker+V(.215f*k,-.021f,-.053f),.048f,.018f,j==2?stripe:Black);
            }
            Plate(g,V(k*1.658f,-.29f,-.92f),V(k*1.726f,-.233f,-2.739f),
                V(k*1.812f,-.663f,-3.136f),V(k*1.793f,-.684f,-1.628f),Right*.065f,Steel,Carbon);
            g.Beam(V(k*1.5f,-.659f,-1.726f),V(k*2.053f,-.646f,-2.116f),.303f,.054f,Carbon);
        }

        static Color32 ColorForDigits(Color32 color)=>color.r+color.g+color.b<330?Enamel:Black;

        /// <summary>Three tail profiles share root and hinge locations so inspection angles and clearance are stable.</summary>
        static void Stabiliser(Geo g,int k,int index,Color32 paint,Color32 trim,Color32 stripe,bool detail)
        {
            int form=index%3;
            var root=V(k*1.738f,.736f,-2.531f);
            var tip=V(k*(form==1?2.308f:2.122f),form==2?2.074f:1.968f,form==1?-3.134f:-3.372f);
            Vector3 Span(float s,float u)
            {
                var p=Vector3.Lerp(root,tip,s);
                return p+V(0,.081f*u,-Lerp(.948f,form==2?.428f:.642f,s)*u);
            }
            Plate(g,Span(0,0),Span(1,0),Span(1,1),Span(0,1),Right*k*.116f,paint,trim);
            var surface=Right*k*.009f;
            for(int j=0;j<3;j++)
            {
                float h=.26f+j*.158f;
                g.Quad(Span(h,.04f)+surface,Span(h+.123f,.04f)+surface,Span(h+.184f,.99f)+surface,
                    Span(h+.063f,.99f)+surface,j==0?stripe:j==1?trim:Carbon);
            }
            g.Beam(Span(.04f,0),Span(1,0),.076f,.088f,Black);
            g.Beam(Span(1,0),Span(1,1),.092f,.061f,stripe);
            g.Beam(Span(.03f,.989f),Span(.97f,1),.067f,.064f,Black);
            g.Beam(Span(.64f,1.04f),Span(.981f,1.04f),.044f,.042f,Heat);
            if(form==1)
            {
                var p=Span(.86f,.6f);
                Plate(g,p,p+V(k*.38f,.14f,-.17f),p+V(k*.46f,.161f,-.54f),p-Fwd*.36f,Up*.053f,Carbon,trim);
            }
            if(form==2)
            {
                var a=Span(.23f,.941f);var b=Span(.7f,.971f);
                Plate(g,a,b,b-Fwd*.385f,a-Fwd*.138f,Right*k*.087f,Carbon,trim);
            }
            var emblem=Span(.57f,.44f)-Right*(k*.121f);
            Insignia(g,emblem-Fwd*k*.247f,Fwd*k*.36f,(Span(.87f,.44f)-Span(.57f,.44f)),ColorForDigits(trim));
            var brake=V(k*1.71f,.676f,-3.536f);
            g.Box(brake,V(.644f,.109f,.139f),Black);
            for(int j=0;j<4;j++)
                g.Box(brake+V((j-1.5f)*.143f,0,-.073f),V(.114f,.064f,.037f),Heat);
            if(!detail) return;
            for(int j=0;j<3;j++)
            {
                var basePoint=Span(.06f,.17f+j*.29f);
                g.Beam(basePoint+V(k*.082f,-.01f,0),basePoint+V(0,.24f,-.211f),.078f,.096f,Carbon);
                Fastener(g,basePoint+Right*(k*.112f),Right*k,.036f);
            }
            g.Beam(Span(.868f,.03f),Span(.87f,.97f),.058f,.044f,trim);
            g.Box(Span(1,.86f),V(.117f,.083f,.123f),k<0?Heat:Core);
        }
    }
}
