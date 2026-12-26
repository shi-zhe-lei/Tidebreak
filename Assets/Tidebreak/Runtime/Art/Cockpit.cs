using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Geo;

namespace Tidebreak
{
    internal static partial class Foil
    {
        static readonly Station[] Bubble={
            new(-1.16f,0,.837f,.615f,.61f),new(-.842f,0,.84f,.734f,.809f),
            new(-.422f,0,.818f,.776f,.892f),new(.04f,0,.774f,.738f,.89f),
            new(.536f,0,.697f,.626f,.728f),new(1.034f,0,.625f,.443f,.415f),
            new(1.391f,0,.598f,.24f,.135f),new(1.492f,0,.594f,.11f,.045f)
        };
        static Station CanopyStation(float u)
        {
            int i=Min(FloorToInt(u),Bubble.Length-2);
            return Between(Bubble,i,u-i);
        }

        static Vector3 Crown(float along,float across)
        {
            var s=CanopyStation(along);
            float a=across*PI*.5f;
            return V(s.W*Sin(a),s.Y+s.H*Cos(a),s.Z);
        }

        /// <summary>Indexed, smooth canopy with a real gap between the tinted glazing and the helmet.</summary>
        static void Glazing(Geo g,bool close)
        {
            int width=close?40:14,length=(Bubble.Length-1)*(close?4:1);
            var color=Ink(0x0b3857,Glass);
            for(int row=0;row<=length;row++)
            {
                for(int j=0;j<=width;j++)
                {
                    int v=g.Points.Count;
                    float a=row/(float)length,b=j/(float)width;
                    g.Vertex(Crown(a*(Bubble.Length-1),2*b-1),color,b,a);
                    if(row==0 || j==0) continue;
                    int back=v-width-1;
                    g.Triangle(back-1,v-1,back);
                    g.Triangle(back,v-1,v);
                }
            }
        }

        public static Mesh Windscreen()
        {
            var g=new Geo();
            Glazing(g,true);
            return g.Finish("Laminated canopy");
        }

        static void Cabin(Geo g,Color32 paint,Color32 trim,Color32 stripe,bool detail)
        {
            // The spine and boot form a single protected headrest.
            Loft(g,paint,trim,Carbon,new(-3.19f,0,.37f,.57f,.285f),new(-2.67f,0,.64f,.68f,.38f),
                new(-1.904f,0,.931f,.687f,.423f),new(-1.29f,0,1.085f,.659f,.459f),
                new(-.982f,0,1.147f,.658f,.458f),new(-.858f,0,1.211f,.494f,.394f));
            Loft(g,Carbon,Black,Rubber,new(-1.4f,0,.696f,.724f,.19f),new(-.5f,0,.734f,.825f,.15f),
                new(.68f,0,.608f,.698f,.172f),new(1.27f,0,.527f,.447f,.114f),
                new(1.56f,0,.545f,.143f,.091f));
            Loft(g,Black,Steel,Mask,new(-2.34f,0,1.074f,.36f,.115f),new(-1.77f,0,1.308f,.48f,.16f),
                new(-1.16f,0,1.485f,.44f,.157f),new(-1,0,1.538f,.37f,.141f));
            // Mould the plenum above the rear spine. The vent comb rests on its top surface.
            Loft(g,Carbon,Black,Rubber,new(-3.015f,0,.662f,.281f,.099f),new(-2.392f,0,1.013f,.386f,.193f),
                new(-1.89f,0,1.215f,.451f,.238f),new(-1.21f,0,1.441f,.447f,.181f),
                new(-1,0,1.501f,.333f,.162f));
            for(int i=0;i<(detail?7:4);i++)
            {
                float j=i*(detail?1:2);
                float y=1.469f-j*.09f-Max(0,j-3)*.031f;
                g.Box(V(0,y,-1.905f-j*.179f),V(.812f-j*.058f,.067f,.124f),
                    Black,Quaternion.Euler(-23,0,0));
                if(detail) g.Box(V(0,y+.038f,-1.927f-j*.179f),V(.773f-j*.056f,.024f,.032f),
                    Titanium,Quaternion.Euler(-23,0,0));
            }
            if(!detail) { Glazing(g,false);return; }
            for(int k=-1;k<=1;k+=2)
            {
                for(int n=0;n<21;n++)
                {
                    float s=n/3f;
                    var p=Crown(s,k); var q=Crown(s+1/3f,k);
                    g.Beam(p,q,.083f,.12f,Black);
                    var up=V(.026f*k,.054f,0);
                    g.Beam(p+up,q+up,.035f,.024f,SteelHi);
                    if(n%4==1) Fastener(g,p+Right*(k*.043f),Right*k,.032f);
                    if(n<=16 && n>1)
                    {
                        var d=V(.022f*k,-.075f,0);
                        g.Beam(p+d,q+d,.046f,.059f,paint);
                    }
                }
                // Antiglare rails continue around the shoulders into the carbon tail fairing.
                g.Beam(V(k*.62f,1.192f,-1.455f),V(k*.658f,1.233f,-.95f),.046f,.052f,stripe);
                g.Beam(V(k*.619f,1.19f,-1.455f),V(k*.631f,.883f,-2.406f),.046f,.052f,stripe);
                g.Tube(V(k*.643f,.829f,-.965f),V(k*.693f,.516f,-2.684f),.047f,.043f,Titanium,8);
            }
            for(int j=0;j<2;j++)
            {
                float s=j==0?1.11f:5.24f;
                for(int i=-16;i<16;i++)
                {
                    var p=Crown(s,i/16f);var q=Crown(s,(i+1)/16f);
                    g.Beam(p,q,j==0?.091f:.031f,j==0?.079f:.026f,Black);
                    if(j==0) g.Beam(p+Up*.034f,q+Up*.034f,.058f,.045f,trim);
                }
            }
            g.Quad(V(-.418f,.804f,.65f),V(.418f,.804f,.65f),V(.142f,.647f,1.469f),V(-.142f,.647f,1.469f),Carbon);
            g.Beam(Crown(6.9f,-1),Crown(6.9f,1),.071f,.11f,Steel);
            PilotCell(g,paint,stripe);
        }

        /// <summary>Seat tub, four-point webbing, rubberised knee pads and instrument binnacle.</summary>
        static void PilotCell(Geo g,Color32 paint,Color32 stripe)
        {
            g.Box(V(0,.843f,-.044f),V(1.12f,.079f,1.39f),Mask);
            g.Box(V(0,1.073f,-.687f),V(.689f,.718f,.197f),Rubber,Quaternion.Euler(-12,0,0));
            g.Box(V(0,1.38f,-.739f),V(.398f,.285f,.21f),Steel);
            g.Oval(V(0,.989f,-.32f),V(.324f,.327f,.241f),Carbon,16,8);
            g.Tube(V(0,1.061f,-.34f),V(0,1.172f,-.34f),.162f,.144f,Black,16);
            for(int k=-1;k<=1;k+=2)
            {
                g.Beam(V(k*.21f,1.207f,-.409f),V(k*.084f,.902f,-.072f),.066f,.07f,paint);
                g.Beam(V(k*.15f,1.116f,-.245f),V(k*.139f,1.083f,-.198f),.089f,.043f,Titanium);
                g.Tube(V(k*.265f,1.083f,-.33f),V(k*.383f,.974f,-.034f),.111f,.076f,Steel,12);
                g.Oval(V(k*.273f,1.084f,-.313f),V(.114f,.116f,.125f),paint,12,6);
                g.Oval(V(k*.383f,.974f,-.034f),V(.081f,.077f,.085f),Carbon,10,6);
                g.Beam(V(k*.37f,.918f,.53f),V(k*.468f,.897f,.006f),.148f,.084f,Black);
                for(int i=0;i<5;i++)
                    g.Box(V(k*(.382f+i*.014f),.961f,.452f-i*.076f),V(.068f,.021f,.035f),i==3?Heat:Steel);
            }
            var center=V(0,1.003f,.551f);
            Loft(g,Carbon,Black,Mask,new(.442f,0,.981f,.427f,.111f),new(.526f,0,.93f,.442f,.143f),
                new(.823f,0,.856f,.34f,.112f),new(1.062f,0,.745f,.195f,.085f));
            Plate(g,V(-.365f,1.109f,.386f),V(.365f,1.109f,.386f),V(.268f,.953f,.913f),
                V(-.268f,.953f,.913f),Up*.021f,Carbon,Black);
            g.Box(center+V(0,.079f,-.134f),V(.729f,.019f,.022f),Titanium);
            g.Box(center+V(0,-.012f,-.126f),V(.757f,.166f,.028f),Black);
            g.Box(center+V(0,.004f,-.141f),V(.369f,.126f,.011f),Mask);
            for(int i=-5;i<=5;i++)
                g.Beam(V(i*.039f,1.071f,.523f),V(i*.036f,1.031f,.66f),.012f,.005f,Rubber);
            for(int j=-1;j<=1;j+=2)
            {
                var p=center+V(j*.261f,.002f,-.153f);
                g.Tube(p+Fwd*.013f,p,.072f,.072f,Rubber,24);
                g.Box(V(j*.345f,1.032f,.401f),V(.033f,.017f,.036f),j>0?Core:Heat);
                g.Box(V(j*.345f,.989f,.401f),V(.033f,.017f,.036f),Steel);
                g.Beam(V(j*.291f,1.117f,.4f),V(j*.198f,.974f,.884f),.016f,.012f,Steel);
                Fastener(g,V(j*.337f,1.113f,.411f),Up,.011f);
                g.Arc(p,.066f,.011f,.018f,-.62f,3.76f,22,Titanium);
                g.Arc(p-Fwd*.011f,.053f,.007f,.009f,j<0?.19f:1.1f,3.63f,17,j<0?Neon:stripe);
                for(int i=0;i<6;i++)
                {
                    var v=Polar(-26+44*i);
                    g.Beam(p+v*.046f,p+v*.034f,.004f,.005f,White);
                }
                g.Tube(p,p-Fwd*.023f,.018f,.014f,Bolt,8);
            }
            for(int j=0;j<14;j++)
                g.Box(center+V(-.13f+j*.02f,-.046f,-.154f),V(.016f,.005f,.009f),j>11?Heat:SteelHi);
        }

        /// <summary>Curved visor and chin guard kept separate so the eye camera can sit inside the helmet.</summary>
        public static Mesh Helmet(int skin)
        {
            var g=new Geo();
            var paint=Ink(Livery.All[skin].Body,Coat); var stripe=Ink(Livery.All[skin].Stripe,Ceramic);
            g.Oval(Vector3.zero,V(.218f,.234f,.237f),Enamel,36,22);
            g.Tube(-Up*.214f,-Up*.169f,.153f,.171f,Carbon,22);
            g.Oval(V(0,.022f,.063f),V(.228f,.132f,.228f),Black,32,14);
            g.Oval(V(0,.031f,.071f),V(.227f,.111f,.226f),Ink(0x663c17,Petrol),36,15);
            g.Oval(V(0,-.116f,.118f),V(.194f,.092f,.151f),paint,25,10);
            g.Box(V(0,-.121f,.264f),V(.127f,.051f,.025f),Carbon);
            for(int i=-2;i<=2;i++)
                g.Box(V(i*.024f,-.121f,.279f),V(.009f,.036f,.004f),Steel);
            for(int j=0;j<24;j++)
            {
                Vector3 Ribbon(int i)=>V(0,.238f*Sin(i*PI/24),.242f*Cos(i*PI/24));
                var a=Ribbon(j);var b=Ribbon(j+1); var side=Right*.034f;
                g.Quad(a-side,a+side,b+side,b-side,paint);
            }
            for(int k=-1;k<=1;k+=2)
            {
                g.Tube(Right*(k*.189f),Right*(k*.235f),.095f,.077f,Carbon,16);
                g.Tube(Right*(k*.235f),Right*(k*.243f),.061f,.055f,Titanium,16);
                g.Tube(Right*(k*.243f),Right*(k*.247f),.039f,.039f,stripe,12);
                Fastener(g,Right*(k*.247f),Right*k,.017f);
                g.Beam(V(k*.171f,-.124f,.138f),V(k*.203f,-.069f,.053f),.034f,.027f,Enamel);
                g.Beam(V(k*.066f,.2f,.12f),V(k*.058f,.207f,.101f),.052f,.029f,Black);
            }
            return g.Finish("Pilot / "+Livery.All[skin].English);
        }

        public static Mesh Sleeve()
        {
            var g=new Geo();
            g.Tube(Vector3.zero,Fwd*.74f,.078f,.058f,Carbon,12);
            g.Tube(Fwd*.68f,Fwd*.741f,.072f,.068f,Heat,16);
            g.Tube(Fwd*.741f,Fwd*.784f,.069f,.068f,Black,16);
            g.Tube(Fwd*.76f,Fwd,.062f,.051f,Enamel,12);
            return g.Finish("Flight suit");
        }

        /// <summary>Two grips, switchgear, thumb rests and jointed gloves rotate about the steering column.</summary>
        public static Mesh Yoke()
        {
            var g=new Geo();
            g.Box(Vector3.zero,V(.421f,.068f,.061f),Carbon);
            g.Box(-Fwd*.035f,V(.173f,.084f,.033f),Black);
            g.Box(-Fwd*.055f,V(.139f,.047f,.014f),Ink(0x102848,Glass));
            for(int k=-1;k<=1;k+=2)
            {
                var p=V(k*.232f,0,0);
                g.Beam(p+Up*.072f,p-Up*.126f,.061f,.069f,Rubber);
                g.Beam(p-Up*.114f,V(k*.079f,-.046f,0),.041f,.041f,Steel);
                g.Box(p+V(k*-.073f,0,-.028f),V(.066f,.093f,.033f),Steel);
                g.Tube(p+V(-k*.079f,.018f,-.045f),p+V(-k*.079f,.018f,-.056f),.018f,.018f,k<0?Heat:Neon,9);
                g.Oval(p+V(k*.019f,0,-.027f),V(.061f,.079f,.065f),Rubber,18,10);
                g.Oval(p+V(k*.016f,.003f,-.054f),V(.059f,.069f,.045f),SteelHi,18,9);
                g.Oval(p+V(k*.012f,.003f,-.072f),V(.047f,.062f,.036f),Carbon,18,8);
                for(int j=0;j<4;j++)
                {
                    float y=.053f-j*.032f;
                    g.Oval(p+V(-k*.009f,y,.035f),V(.046f,.016f,.035f),j<2?Enamel:SteelHi,12,6);
                    g.Oval(p+V(k*.012f,y*.78f,-.088f),V(.035f,.011f,.023f),j==3?Heat:Enamel,10,6);
                }
                g.Oval(p+V(-k*.035f,.028f,-.053f),V(.027f,.038f,.039f),Enamel,16,8,Quaternion.Euler(0,0,-k*32));
                g.Oval(p+V(-k*.052f,.046f,-.049f),V(.019f,.023f,.027f),Carbon,10,6);
                g.Tube(p+V(-k*.077f,-.022f,-.042f),p+V(-k*.077f,-.022f,-.054f),.014f,.014f,SteelHi,10);
            }
            for(int j=-3;j<=3;j++)
                g.Box(V(.014f*j,0,-.067f),V(.008f,.016f,.005f),j>1?Heat:Core);
            return g.Finish("Steering yoke");
        }

        public static Mesh MeterNeedle()
        {
            var g=new Geo();
            g.Tri(V(.051f,0,0),V(-.009f,.005f,0),V(-.009f,-.005f,0),Heat);
            g.Tube(Vector3.zero,-Fwd*.005f,.01f,.009f,SteelHi,9);
            return g.Finish("Gauge needle");
        }

        /// <summary>Three small numerical meshes report actual speed even when the overlay is hidden.</summary>
        public static Mesh Readout(int digit)
        {
            var g=new Geo();
            var paint=Core;
            var right=Right*.064f; var up=Up*.065f;
            void Segment(int bit,float x,float y,float w,float h)
            {
                if((DigitMask[digit]&(1<<bit))==0) return;
                var p=right*(x+.145f*y)+up*y;
                g.Quad(p,p+right*w,p+right*w+up*h,p+up*h,paint);
            }
            Segment(0,0,.855f,.61f,.145f);Segment(1,.465f,.5f,.145f,.46f);Segment(2,.465f,.06f,.145f,.47f);
            Segment(3,0,0,.61f,.145f);Segment(4,0,.06f,.145f,.44f);Segment(5,0,.5f,.145f,.46f);
            Segment(6,0,.426f,.61f,.148f);
            return g.Finish("Speed "+digit);
        }

        public static Mesh Charge()
        {
            var g=new Geo();
            g.Box(Right*.25f,V(.5f,.022f,.012f),Neon);
            return g.Finish("Energy indicator");
        }
    }
}
