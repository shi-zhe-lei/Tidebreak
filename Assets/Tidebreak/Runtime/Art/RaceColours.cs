using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Geo;

namespace Tidebreak
{
    internal sealed partial class Coast
    {
        static readonly int[] PortColours={0x0472e3,0xe84919,0x1763bf,0xe9911d,0xbd3c19,0x9834ee};
        static readonly int[] NightLights={0x48ffea,0xffad26,0x77edff,0xffc137,0xb5ff93,0xff43ba};

        /// <summary>Reflective sails carry a venue stripe on the back as well as the approach side.</summary>
        void Pennant(int side,int index)
        {
            float x=side;
            var band=Ink(NightLights[id],Glow);
            var panel=index%2==0?Ink(PortColours[id],Coat):darkSea;
            g.Beam(Up*.99f,Up*4.83f,.096f,.096f,slate);
            g.Quad(V(0,2.01f,0),V(x*.87f,2.26f,.11f),V(x*1.33f,4.79f,.23f),V(0,4.75f,0),panel);
            for(int i=-1;i<=1;i+=2)
            {
                float z=.046f*i;
                g.Quad(V(.02f*x,2.72f,z),V(.96f*x,3.31f,z+.139f),
                    V(1.06f*x,3.84f,z+.163f),V(.02f*x,3.25f,z),index%2==0?salt:band);
            }
            g.Beam(Up*4.8f,V(x*1.33f,4.84f,.23f),.09f,.11f,band);
        }

        /// <summary>Keep all overhead trim above the existing timing beam, including on replay fly-throughs.</summary>
        void ArrivalCrown(float width)
        {
            var frame=Ink(PortColours[id],Coat);
            var light=Ink(NightLights[id],Glow);
            var baseLine=Up*14.55f;
            g.Box(baseLine,V(2*width,.38f,2.08f),frame);
            for(int side=-1;side<=1;side+=2)
            {
                var axis=Right*side;
                var tip=baseLine+axis*width;
                for(int i=0;i<3;i++)
                    g.Box(tip+V(.63f*side,1.62f+i*.52f,-.21f),V(1.24f,.34f,1.8f),i==2?light:frame);
                switch(id)
                {
                    case 0:
                        var mast=tip-axis*3;
                        g.Beam(mast,mast+Up*10,.21f,.21f,slate);
                        g.Tri(mast+Up*9.6f,mast+Up*.65f,mast-axis*10+Up*1.32f,cream);
                        g.Tri(mast+Up*8.3f,mast+Up*.92f,mast+axis*4+Up*1.3f,frame);
                        g.Tri(mast+Up*10,mast+Up*8.64f,mast+Up*9.48f+axis*3,barrel);
                        break;
                    case 1:
                        for(int i=0;i<3;i++)
                        {
                            var p=tip-axis*(i*1.5f);
                            g.Beam(p,p+Up*(7-i*1.6f)+axis*2,.77f,1.12f,i==1?light:frame);
                            g.Beam(p+Up*(7-i*1.6f)+axis*2,baseLine+axis*5,.21f,.27f,slate);
                        }
                        break;
                    case 2:
                        for(int i=0;i<6;i++)
                        {
                            var p=tip-axis*(2*i);
                            var top=p+Up*(9-i*1.23f)+axis*(i%2==0?1:-1);
                            g.Tri(p-axis*2.1f,p,top,i%2==0?cliff:cream);
                            g.Tri(p-axis*2.1f,p-axis-Up*.05f-Fwd,top,i%2==0?frame:light);
                        }
                        break;
                    case 3:
                        g.Box(tip+Up*2-axis*4,V(7,3.6f,3),frame);
                        g.Box(tip+Up*2.9f-axis*4,V(7.3f,1.49f,3.14f),glass);
                        g.Box(tip+Up*3.82f-axis*4,V(7.7f,.28f,3.6f),cream);
                        for(int j=0;j<=4;j++)
                            g.Box(tip+Up*2.9f-axis*(.6f+j*1.7f),V(.22f,1.61f,3.36f),darkSea);
                        for(int j=0;j<4;j++)
                            g.Beam(baseLine+axis*(j*2)+Up*(j%2*2),baseLine+axis*(j*2+2)+Up*(2-j%2*2),.29f,.37f,light);
                        break;
                    case 4:
                        for(int i=0;i<2;i++)
                        {
                            var eave=baseLine+Up*(1+i*2.2f);
                            var end=eave+axis*(width+1-i*4);
                            g.Beam(eave,end,.73f,4.5f,slate);
                            g.Beam(end,end+axis*2+Up*1.32f,.63f,4.48f,slate);
                            g.Beam(end-axis*4,end-axis*4-Up*1.45f,1.15f,1.66f,frame);
                            g.Beam(eave-Fwd*2.25f,end-Fwd*2.25f,.18f,.17f,light);
                        }
                        break;
                    case 5:
                        for(int j=0;j<11;j++)
                        {
                            float h=1+5.7f*Pow(Sin(j*.76f),2);
                            var p=baseLine+axis*(1.41f*j+.7f);
                            g.Beam(p,p+Up*h,.77f,1.25f,j%3==2?light:j%3==1?blue:violet);
                            g.Box(p+Up*(h+.58f),V(.77f,.29f,1.25f),aqua);
                        }
                        break;
                }
            }
            if(id==1)
            {
                g.Arc(baseLine,6.65f,.38f,.5f,0,PI,32,light);
                g.Arc(baseLine,5.92f,.74f,.7f,0,PI,32,frame);
            }
        }
    }
}
