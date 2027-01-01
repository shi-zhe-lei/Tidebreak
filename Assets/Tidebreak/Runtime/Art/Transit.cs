using System;
using System.Collections.Generic;
using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    internal sealed partial class Coast
    {
        /// <summary>Hub, spokes and rim rotate together. Pivoting passenger pods stay level under gravity.</summary>
        void Wheel(Vector3 point,Quaternion turn,float scale)
        {
            const int count=18;
            g.At(point,turn,scale);
            g.Box(Up*1,V(66,7,27),ink);
            g.Box(Up*4.42f,V(66,.58f,27.2f),pink);
            for(int k=-1;k<=1;k+=2)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    g.Beam(V(20*k,4,j*11),V(0,43,j*4),2.08f,1.88f,cream);
                    g.Beam(V(20*k,4,j*12.15f),V(0,43,j*5.12f),.49f,.56f,aqua);
                }
                g.Box(V(k*16,6,0),V(13,4.2f,17),glass);
                g.Box(V(k*16,8,0),V(14,1,17.7f),gold);
                g.Box(V(0,6.14f,k*11.36f),V(40,3.42f,3.51f),Ink(0x251431,Windows));
                g.Box(V(0,7.81f,k*11.36f),V(42,.56f,4.12f),aqua);
                for(int j=-4;j<=4;j++)
                    g.Box(V(j*4.66f,6.14f,k*13.16f),V(.35f,3.38f,.35f),cream);
                g.Arc(V(0,43,k*4.62f),6.87f,.53f,.43f,0,Tau,32,pink);
                g.Arc(V(0,43,k*4.5f),8.46f,.23f,.32f,0,Tau,32,aqua);
                for(int j=0;j<4;j++)
                {
                    float angle=Tau*j/4;
                    var v=V(Cos(angle),Sin(angle),0);
                    g.Beam(V(0,43,k*4.6f)+v*2.8f,V(0,43,k*4.6f)+v*8.52f,.58f,.55f,slate);
                }
            }
            var hub=point+Up*43*scale;
            var m=new Geo();
            for(int k=-1;k<=1;k+=2)
            {
                m.Arc(Fwd*k*1.83f,35,1.14f,.61f,0,Tau,72,k<0?pink:aqua);
                m.Arc(Fwd*k*1.72f,31.72f,.61f,.51f,0,Tau,72,k<0?aqua:violet);
            }
            m.Tube(-Fwd*6,Fwd*6,3.31f,3.31f,blue,16);
            m.Tube(-Fwd*6.1f,Fwd*6.1f,2.2f,2.2f,pink,16);
            Vector3 Spoke(float j)=>V(Cos(j*Tau/count),Sin(j*Tau/count),0);
            for(int j=0;j<count;j++)
            {
                var v=Spoke(j);
                m.Beam(v*34-Fwd*2.4f,v*34+Fwd*2.4f,.61f,.61f,cream);
                for(int k=-1;k<=1;k+=2)
                {
                    m.Beam(v*34+Fwd*k*1.85f,Fwd*k*3,.22f,.22f,j%3==0?pink:blue);
                    m.Beam(v*34+Fwd*k*1.82f,Spoke(j+.5f*k)*31.51f+Fwd*k*1.82f,.31f,.31f,cream);
                }
            }
            var frame=Moving(m,"Observation wheel",hub,turn,scale);
            var cabins=new Transform[count];
            for(int j=0;j<count;j++)
            {
                m.Clear();
                m.Box(Up*-2.36f,V(4.46f,2.72f,3.1f),glass);
                m.Box(Up*-3.78f,V(4.57f,.94f,3.22f),LightBand(j));
                m.Box(Up*-1.23f,V(4.68f,.46f,3.34f),salt);
                for(int k=-1;k<=1;k+=2)
                {
                    m.Box(V(1.45f*k,-2.36f,0),V(.2f,2.35f,3.26f),cream);
                    m.Box(V(0,-2.53f,k*1.58f),V(2.54f,1.17f,.12f),j%3==0?amber:aqua);
                }
                m.Beam(Vector3.zero,-Up*1.46f,.44f,.48f,cream);
                var cabin=Moving(m,"Passenger pod",hub,Q);
                cabin.SetParent(frame,false);
                cabin.localPosition=Spoke(j)*34;
                cabins[j]=cabin;
            }
            motion.Add(t=>{
                var rot=Quaternion.Euler(0,0,t*6.4f);
                frame.rotation=turn*rot;
                var level=Quaternion.Inverse(rot);
                foreach(var c in cabins) c.localRotation=level;
            });
        }

        /// <summary>A reversible five-car train and two elevated stations. Car motion derives from the replay clock.</summary>
        void Metro(Vector3 point,Quaternion turn,float scale)
        {
            g.At(point,turn,scale);
            g.Box(Up*19,V(326,2.43f,8),slate);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(V(0,20.47f,2*k),V(326,.47f,.46f),cream);
                g.Box(V(0,18.59f,4.1f*k),V(326,.54f,.26f),aqua);
                g.Box(V(0,19.92f,4.1f*k),V(326,.53f,.26f),pink);
                for(int j=0;j<4;j++)
                {
                    var p=Right*(k*(34+j*40));
                    g.Tube(p-3*Up,p+Up*16,3.12f,2.36f,ink,8);
                    for(int n=-1;n<=1;n+=2)
                        g.Beam(p+Up*11,p+V(n*7,18,0),2,1.75f,slate);
                    g.Tube(p+Up*2,p+Up*2.7f,3.63f,3.49f,blue,8);
                }
                g.Box(V(119*k,19,0),V(84,3.32f,21),ink);
                // Leave both ends open for the train. The glazing stays outside the moving cars.
                for(int n=-1;n<=1;n+=2)
                {
                    g.Box(V(120*k,22.6f,8.3f*n),V(79,4.2f,2.58f),Ink(0x292454,Windows));
                    g.Box(V(120*k,24.53f,8.3f*n),V(79,.29f,2.83f),aqua);
                    g.Box(V(120*k,27,8.3f*n),V(79,4.47f,.61f),glass);
                    for(int j=-4;j<=4;j++)
                    {
                        var leg=V(k*120+j*9.56f,20,9*n);
                        g.Beam(leg,leg+V(0,9.53f,1.69f*n),.52f,.72f,cream);
                    }
                    g.Box(V(120*k,29.88f,n*5.5f),V(81,.82f,11.63f),slate,Quaternion.Euler(n*11,0,0));
                    g.Box(V(120*k,28.94f,n*11.18f),V(82,.68f,.61f),n==1?pink:blue);
                }
                g.Box(V(120*k,31,0),V(81,.74f,1),aqua);
            }
            var m=new Geo();
            for(int j=-2;j<=2;j++)
            {
                var p=Right*(15.53f*j);
                m.Box(p,V(15,3.78f,4.52f),cream);
                m.Box(p+Up*.33f,V(15.07f,1.85f,4.63f),glass);
                m.Box(p-Up*1.13f,V(15.17f,.66f,4.65f),signal);
                m.Box(p-Up*2.08f,V(12,.54f,3.41f),ink);
                m.Box(p+Up*2.22f,V(7,.71f,3.68f),slate);
                for(int n=-3;n<=3;n++)
                    m.Box(p+V(n*2.02f,.34f,0),V(1.63f,1.22f,4.72f),n%3==0?gold:Ink(0x7decff,Glow));
            }
            for(int k=-1;k<=1;k+=2)
            {
                var p=Right*(k*38.35f);
                m.Oval(p,V(3.91f,1.86f,2.25f),cream,10,6);
                m.Oval(p+V(1.62f*k,.65f,0),V(2.62f,1.05f,2.14f),glass,8,5);
                m.Box(p+V(3.38f*k,-.51f,0),V(1.28f,.49f,2.85f),salt);
            }
            var train=Moving(m,"Five-car express",point,turn,scale);
            motion.Add(t=>train.position=point+turn*V(Sin(.26f*t)*118,22.99f,0)*scale);
        }

        void Skywalk(RouteFrame f,int index)
        {
            g.At(f.Pos,f.Rotation);
            var color=LightBand(index+1);
            float level=26+6*(index%3);
            for(int k=-1;k<=1;k+=2)
            {
                var p=Right*36*k;
                g.Box(p+Up*(level*.8f),V(17,level*1.9f,18),Ink(0x222349,Windows));
                g.Box(p+Up*(level*1.72f),V(18,1.3f,19),color);
                for(int j=-1;j<=1;j+=2)
                    g.Box(p+V(-7*k,level,j*9.33f),V(1.33f,level*1.34f,.58f),aqua);
                g.Beam(p+Up*6,p+V(-k*17,level,0),1.86f,2.3f,ink);
                // The roof carries two cantilevered leaves, suspended from the hotel spires.
                if(index%2==0)
                {
                    var tip=p+Up*(level*1.95f);
                    g.Beam(p+Up*(level*1.65f),tip,.9f,.9f,slate);
                    g.Box(tip,Vector3.one*.91f,barrel);
                    for(int j=-1;j<=1;j+=2)
                    {
                        g.Beam(tip,V(7*k,level+3,j*4),.27f,.27f,color);
                        g.Beam(tip,V(19*k,level+3,j*4),.28f,.28f,cream);
                    }
                }
            }
            g.Box(Up*level,V(62,5,9),glass);
            for(int i=-7;i<=7;i++)
                g.Box(V(i*3.79f,level,0),V(.3f,5.25f,9.38f),color,Quaternion.Euler(0,0,i%2==0?29:-29));
            for(int k=-1;k<=1;k+=2)
                g.Box(Up*(level+2.59f*k),V(61,.53f,9.5f),k==1?color:salt);
            if(index%2!=0)
                for(int i=-9;i<=9;i++)
                {
                    float fall=3.5f+Sin(i*1.24f)*2;
                    var top=V(i*2.87f,level-2.56f,0);
                    g.Beam(top,top-Up*fall,.14f,.14f,slate);
                    g.Tube(top-Up*fall,top-Up*(fall+1.7f),.53f,.53f,i%2==0?pink:gold,6);
                }
        }
    }
}
