using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Geo;

namespace Tidebreak
{
    internal static partial class Foil
    {
        /// <summary>One removable layer on the local shell. All its parts share the shell's finish and pivots.</summary>
        internal static Mesh ServiceDetail(int skin)
        {
            var l=Livery.All[skin];
            var paint=Ink(l.Body,Coat);
            var accent=Ink(l.Stripe,Coat);
            var g=new Geo();
            for(int k=-1;k<=1;k+=2)
            {
                DuctFrame(g,k,paint,Ink(l.Trim,Ceramic),accent);
                WingJack(g,k,paint,accent);
                ExhaustBand(g,k,accent);
            }
            return g.Finish("TB "+l.Number.ToString("00")+" / service fittings");
        }

        // The rail follows both sloping ends of the six existing vanes on the outrigger.
        static void DuctFrame(Geo g,int k,Color32 paint,Color32 trim,Color32 accent)
        {
            Vector3 Rail(int edge,float vane)
            {
                float z=-.459f+vane*.222f;
                return edge==0?V(k*(1.625f+vane*.016f),.599f-vane*.024f,z):
                    V(k*2.196f,.558f-vane*.026f,z+.143f);
            }

            for(int edge=0;edge<2;edge++)
            {
                var a=Rail(edge,-.45f);
                var b=Rail(edge,5.45f);
                g.Beam(a,b,.088f,.066f,Carbon);
                g.Beam(a+Up*.036f,b+Up*.036f,.045f,.012f,edge==0?trim:paint);
                for(int j=0;j<2;j++)
                {
                    var p=Vector3.Lerp(a,b,j==0?.09f:.91f)+Up*.044f;
                    Fastener(g,p,Up,.027f);
                }
            }
            for(int j=0;j<2;j++)
            {
                float v=j==0?-.45f:5.45f;
                g.Beam(Rail(0,v),Rail(1,v),.062f,.056f,Steel);
                g.Beam(Rail(0,v)+Up*.026f,Rail(1,v)+Up*.026f,.033f,.018f,accent);
            }

            // Flanged lip around the forward-facing duct, clear of the luminous sill.
            var centre=V(k*1.844f,.642f,-.937f);
            var tilt=Quaternion.Euler(-18,0,0);
            Vector3 Lip(float x,float y)=>centre+tilt*V(x,y,.059f);
            g.Beam(Lip(-.375f,.091f),Lip(.375f,.091f),.052f,.029f,paint);
            for(int side=-1;side<=1;side+=2)
            {
                var a=Lip(side*.358f,.091f);
                var b=Lip(side*.33f,-.084f);
                g.Beam(a,b,.045f,.054f,Titanium);
                g.Beam(b,Lip(side*.112f,-.084f),.044f,.022f,Carbon);
            }
        }

        // A polished piston leaves the sleeved lower mount and meets a clevis under the fixed wing.
        static void WingJack(Geo g,int k,Color32 paint,Color32 accent)
        {
            var lower=V(k*.755f,.502f,-3.09f);
            var upper=V(k*.956f,1.222f,-3.534f);
            Vector3 At(float t)=>Vector3.LerpUnclamped(lower,upper,t);
            g.Tube(lower,At(.57f),.079f,.071f,Carbon,10);
            g.Tube(At(.08f),At(.49f),.083f,.076f,paint,10);
            g.Tube(At(.54f),At(.62f),.087f,.081f,Titanium,10);
            g.Tube(At(.61f),At(.642f),.059f,.057f,Rubber,10);
            g.Tube(At(.64f),upper,.043f,.043f,SteelHi,10);
            g.Tube(At(.13f),At(.18f),.087f,.086f,accent,10);
            var shaft=Right*k;
            for(int j=-1;j<=1;j+=2)
            {
                var lug=upper+shaft*(j*.066f);
                g.Box(lug+Up*.042f,V(.039f,.166f,.114f),Titanium);
            }
            g.Tube(upper-shaft*.105f,upper+shaft*.105f,.043f,.043f,Copper,8);
            Fastener(g,upper+shaft*.113f,shaft,.038f);

            // Flexible return hose follows the outside of the load-bearing spar.
            var hose=lower+shaft*.102f;
            for(int i=1;i<=6;i++)
            {
                float t=i/6f;
                var next=At(t)+shaft*(.105f+.075f*Sin(t*PI))+Fwd*(.016f+.053f*Sin(t*PI));
                g.Tube(hose,next,.018f,.018f,i==1 || i==6?Copper:Rubber,6,false);
                hose=next;
            }
        }

        // Split heat shield around the stationary shroud. The inner radius clears the moving impeller.
        static void ExhaustBand(Geo g,int k,Color32 accent)
        {
            var centre=V(k*1.64f,.113f,-3.755f);
            g.Tube(centre+Fwd*.049f,centre-Fwd*.049f,.563f,.546f,Carbon,36,false);
            g.Tube(centre+Fwd*.037f,centre+Fwd*.016f,.569f,.565f,Copper,36,false);
            for(int j=0;j<6;j++)
            {
                float angle=j*60+30;
                g.Arc(centre-Fwd*.037f,.563f,.032f,.053f,(angle-24)*Deg2Rad,(angle+24)*Deg2Rad,5,
                    j%3==1?accent:Titanium);
                var radial=Polar(angle+30);
                var lockPos=centre+radial*.565f;
                g.Box(lockPos,V(.061f,.074f,.169f),Steel,Quaternion.Euler(0,0,angle+30));
                g.Tube(lockPos+radial*.025f,lockPos+radial*.043f,.026f,.021f,SteelHi,6);
            }
        }
    }
}
