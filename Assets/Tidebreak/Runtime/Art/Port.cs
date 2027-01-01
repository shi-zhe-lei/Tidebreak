using System;
using System.Collections.Generic;
using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    internal sealed partial class Coast
    {
        static readonly Color32[] Freight={
            Ink(0xe45429),Ink(0x197d92),Ink(0xf2a620),Ink(0x1a4677),Ink(0xb72f31),Ink(0xe4e3c6)
        };

        /// <summary>Slots run parallel to the shipping channel. Piers shift landward at the inside of a bend.</summary>
        void WorkingPort()
        {
            Plane(course.Frame(204).Pos+V(0,41,0),1.6f,77,-.65f);
            for(int i=0;i<course.Length/106;i++)
            {
                float s=64+i*106;
                for(int k=-1;k<=1;k+=2)
                {
                    bool docks=s<1_388 || s>2_142 && s<3_189 || s>4_245 && s<5_442 || s>5_940;
                    int layout=(i+(k>0?0:3))%8;
                    if(docks || layout==4)
                    {
                        bool ship=layout==0||layout==5;
                        var route=course.Frame(s,k*(ship?38:44));
                        if(!Berth(route,ship?11:19,51)) route=course.Frame(s,k*61);
                        if(!Berth(route,ship?11:19,51)) continue;
                        var turn=route.Rotation*Quaternion.Euler(0,k<0?180:0,0);
                        if(ship) Freighter(route.Pos,turn,.94f);
                        else if(layout==6 || layout==3 && i%2==1) RepairDock(route.Pos,turn,.96f);
                        else if((i==1 && k<0) || (layout==7 && i%3==0)) PilotStation(route.Pos,turn,.96f);
                        else Pier(route.Pos,turn,.97f,layout%3);
                        footprints.Add((route.Pos,46));
                    }
                    else if(layout==2 || layout==7)
                    {
                        var p=course.Frame(s,k*41);
                        if(Berth(p,7,20)) Tug(p.Pos,p.Rotation*Quaternion.Euler(0,k<0?13:165,0),1.13f);
                    }
                    else
                    {
                        float r=R(12,29);
                        var p=course.Frame(s,k*(r+33)).Pos;
                        if(!Reserve(p,r*1.22f)) continue;
                        Island(p,r,r*.45f,11,false);
                        if(layout==1) Lighthouse(p+Up*r*.42f,.9f);
                        else Turbine(p+Up*r*.37f,1.38f,R(-55,55));
                    }
                    if(i%12==1 && k>0) Birds(course.Frame(s,36).Pos+Up*18,.98f,5);
                }
                if(i%3==2) Flush("Dock basin "+i);
            }
            for(int s=50;s<course.Length;s+=116)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    var p=course.Frame(s,k*R(138,211)).Pos;
                    if(!Reserve(p,55)) continue;
                    if(s%3==0) { Island(p,45,33,9,false);continue; }
                    g.At(p,course.Frame(s).Rotation);
                    g.Box(Up*.37f,V(69,5,67),slate);
                    if((s-50)/116%4==1)
                    {
                        // Sawtooth skylights interrupt the tank farms at the inland fabrication yards.
                        g.Box(Up*13,V(62,22,59),Ink(0x568498,Corrugated));
                        for(int j=-2;j<=2;j++)
                        {
                            g.Box(V(0,26,j*11.8f),V(64,.8f,12.63f),cream,Quaternion.Euler(19,0,0));
                            g.Box(V(0,25.5f,j*11.8f-5.9f),V(62,4,.5f),glass);
                            g.Box(V(0,13,j*11.8f),V(62.6f,11,7),ink);
                        }
                        continue;
                    }
                    for(int j=0;j<3;j++)
                    {
                        var c=V((j-1)*20,2,0);
                        float h=R(12,29);
                        g.Tube(c,c+Up*h,9,9,cream,14);
                        g.Tube(c+Up*(h-4),c+Up*(h-2),9.08f,9.08f,signal,14,false);
                        g.Tube(c+Up*h,c+Up*(h+3),9,1,slate,14);
                    }
                    for(int j=-1;j<=1;j+=2)
                    {
                        float y=R(42,81);
                        g.Tube(V(j*24,2,24),V(j*24,y,24),3.86f,2.04f,cream,12);
                        for(int n=1;n<=3;n++)
                            g.Tube(V(j*24,y-n*6,24),V(j*24,y-n*6+3,24),2.7f,2.65f,signal,12,false);
                        g.Box(V(j*24,y+.15f,24),V(.52f,.52f,.52f),barrel);
                        g.Box(V(0,9+2*j,20),V(50,.9f,.9f),j<0?signal:cream);
                        g.Box(V(23*j,6,20),V(1.8f,9,1.8f),slate);
                    }
                }
                if((s-50)%464==0) Flush("Tank farm "+s);
            }
        }

        /// <summary>A flared, glazed traffic-control cab and turning radar mounted on the inner quay.</summary>
        void PilotStation(Vector3 point,Quaternion turn,float scale)
        {
            g.At(point,turn,scale);
            g.Box(Up*.65f,V(36,6,93),slate);
            g.Box(Up*3.72f,V(36.35f,.6f,93.5f),cream);
            g.Box(Up*6.52f,V(29,5.23f,45),marine);
            g.Box(Up*7.94f,V(29.55f,1.21f,45.49f),glass);
            g.Box(Up*9,V(30,.61f,46),cream);
            g.Tube(Up*9,Up*36,8.48f,4.52f,cream,10,false);
            g.Tube(Up*35,Up*41,4.63f,13.75f,signal,10,false);
            g.Tube(Up*41,Up*42,14.34f,14.34f,cream,10);
            g.Tube(Up*42,Up*48,10.4f,13.8f,glass,10,false);
            g.Tube(Up*48,Up*49,14.68f,14.68f,signal,10);
            g.Tube(Up*49,Up*50.67f,12.6f,8,cream,10);
            g.Tube(Up*50,Up*54,.85f,.65f,slate,6);
            for(int i=0;i<10;i++)
            {
                var dir=Compass(i*Tau/10);
                g.Beam(dir*10.4f+Up*42,dir*13.8f+Up*48,.46f,.49f,cream);
                g.Beam(dir*8.4f+Up*9,dir*4.75f+Up*35,.91f,.75f,marine);
                g.Box(dir*14.17f+Up*41.47f,V(.56f,.75f,.56f),gold);
            }
            for(int k=-1;k<=1;k+=2)
            {
                g.Beam(V(k*6,50,0),V(k*6,57,0),.16f,.16f,ink);
                g.Box(V(k*6,57,0),Vector3.one*.52f,barrel);
                g.Box(V(0,6,33*k),V(27,4,13),Ink(0x69849c,Corrugated));
                g.Box(V(0,8,33*k),V(28,.53f,14),marine);
                g.Box(V(-14.25f,8,41*k),V(.42f,8,.44f),cream);
                g.Box(V(-14.25f,12,41*k),Vector3.one*1.33f,k<0?mint:barrel);
            }
            for(int j=-5;j<=5;j++)
            {
                g.Box(V(-18,1.33f,j*8),V(1.38f,5,2.6f),ink);
                g.Box(V(-18,3.65f,j*8),V(1.49f,.59f,2.67f),amber);
            }
            for(int j=-1;j<=1;j+=2)
            {
                // Rescue ladders, a mast and two bands of inspection rail at the pilot landing.
                var a=V(-18.35f,0,20*j);
                for(int k=-1;k<=1;k+=2)
                    g.Box(a+V(0,2,.72f*k),V(.21f,6,.21f),amber);
                for(int i=0;i<7;i++)
                    g.Box(a+Up*(.45f+.62f*i),V(.16f,.18f,1.44f),amber);
                for(int i=0;i<2;i++)
                    g.Box(V(-17.19f,4.62f+.72f*i,10*j),V(.18f,.16f,18.6f),cream);
                for(int i=0;i<=6;i++)
                    g.Box(V(-17.19f,4.59f,j*(1+3*i)),V(.22f,1.64f,.22f),marine);
            }
            var m=new Geo();
            m.Box(Vector3.zero,V(8.8f,1.32f,.8f),cream);
            m.Box(Fwd*.5f,V(8.91f,.87f,.33f),signal);
            var scan=Moving(m,"Harbour radar",point+Up*(54*scale),turn,scale);
            motion.Add(t=>scan.rotation=turn*Quaternion.Euler(0,75*t,0));
        }

        /// <summary>Open-ended floating dry dock, with an exposed tug on keel blocks under a travelling lift.</summary>
        void RepairDock(Vector3 point,Quaternion turn,float scale)
        {
            g.At(point,turn,scale);
            g.Box(Up*.04f,V(35,3.9f,95),slate);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(Right*k*14+Up*2,V(7,7,94),marine);
                g.Box(Right*k*14+Up*5.5f,V(7.46f,.71f,94.7f),cream);
                g.Box(V(k*12,6,0),V(.48f,.6f,90),ink);
                for(int j=-4;j<=4;j++)
                {
                    float z=j*10;
                    g.Box(V(k*17.51f,2.15f,z),V(.82f,5.67f,1.15f),ink);
                    g.Box(V(k*17.51f,5.23f,z),V(.88f,.66f,1.23f),gold);
                }
                for(int j=-1;j<=1;j+=2)
                {
                    g.Beam(V(k*12,6,j*16),V(k*12,26,j*6),1.74f,2.4f,signal);
                    g.Box(V(k*12,6.81f,j*16),V(3.3f,1.75f,7),ink);
                    g.Box(V(k*12,7.83f,j*16),V(3,1.41f,7.56f),amber);
                    g.Beam(V(k*9,25,j*6),V(k*7,9,j*6),.33f,.41f,slate);
                }
                g.Box(V(0,26,k*6),V(29,3,3.2f),signal);
                g.Box(V(0,27.66f,k*6),V(29,.48f,3.42f),cream);
                g.Box(V(0,26,k*7.64f),V(12,.65f,.23f),cream);
                g.Box(V(12*k,26,0),V(3.1f,2.9f,15),signal);
                g.Box(V(12*k,28,0),Vector3.one*.78f,barrel);
            }
            g.Box(V(-14,22.91f,1),V(5.21f,4.13f,5),cream);
            g.Box(V(-14,23.46f,1),V(5.47f,1.82f,5.21f),glass);
            for(int j=-2;j<=2;j++) g.Box(V(0,3.6f,j*6),V(10,3.24f,1.47f),rock);
            Boxcar(V(0,3.92f,36),2,true);
            Boxcar(V(-5,3.92f,36),3,false);
            Tug(point+Up*6*scale,turn,1.45f*scale);
        }

        void Boxcar(Vector3 centre,int shade,bool ribs)
        {
            var c=Freight[shade%Freight.Length];
            g.Box(centre,V(3.84f,3.75f,11.41f),new Color32(c.r,c.g,c.b,Corrugated));
            if(!ribs) return;
            for(int k=-1;k<=1;k+=2)
            {
                var side=centre+Right*(1.94f*k);
                for(int j=-3;j<=3;j++)
                {
                    var p=side+Fwd*(j*1.67f);
                    g.Quad(p-Up*1.75f,p+Up*1.75f,p+Up*1.75f+Fwd*.15f,p-Up*1.75f+Fwd*.15f,Fade(c,.67f));
                }
                g.Box(side+V(0,.8f,-3.6f),V(.1f,.43f,2.4f),cream);
            }
        }

        /// <summary>Loft each hull from waterline sections, tapering the bulb and flaring the bow upwards.</summary>
        void ShipHull(float beam,float length,float height,Color32 paintColor)
        {
            float[] z={-1,-.87f,-.59f,.36f,.66f,.86f,1};
            float[] width={.66f,.92f,1,1,.84f,.49f,0};
            float[] y={-.39f,.24f,.39f,.91f,1};
            float[] radius={.76f,.94f,.97f,1,1.02f};
            var strip=new[]{signal,cream,paintColor,slate};
            Vector3 Point(int i,int j,int k)
            {
                float lift=i==6?.19f:i==5?.08f:0;
                return V(beam*width[i]*radius[j]*k,height*(y[j]+lift*Max(0,y[j])),
                    length*z[i]*(1-(i>=5?.116f:0)*(1-y[j])));
            }
            for(int i=1;i<z.Length;i++)
            {
                for(int j=0;j<4;j++)
                    for(int k=-1;k<=1;k+=2)
                        g.Quad(Point(i-1,j,k),Point(i,j,k),Point(i,j+1,k),Point(i-1,j+1,k),strip[j]);
                if(i<6) g.Quad(Point(i-1,4,-1),Point(i-1,4,1),Point(i,4,1),Point(i,4,-1),rock);
                else g.Tri(Point(i-1,4,-1),Point(i-1,4,1),Point(i,4,1),rock);
            }
            for(int j=0;j<4;j++) g.Quad(Point(0,j,-1),Point(0,j,1),Point(0,j+1,1),Point(0,j+1,-1),strip[j]);
        }

        void Freighter(Vector3 point,Quaternion rotation,float scale)
        {
            g.At(point,rotation,scale);
            ShipHull(10.1f,51,8.5f,marine);
            for(int row=0;row<5;row++)
            {
                int high=row==3?2:row==0?4:3;
                for(int x=-1;x<=1;x++)
                    for(int y=0;y<high;y++)
                        Boxcar(V(x*4.06f,10.41f+y*3.84f,-20+row*11.76f),(int)R(0,6),x!=0);
            }
            g.Box(V(0,15.67f,-33),V(14,14.9f,9),cream);
            g.Box(V(0,23.4f,-32),V(20,1.23f,10.5f),signal);
            g.Box(V(0,25,-31.7f),V(18.7f,2.21f,8),glass);
            g.Box(V(0,26.25f,-31.7f),V(19.63f,.52f,9.1f),cream);
            for(int i=0;i<6;i++)
                g.Box(V(0,11.11f+i*1.97f,-33),V(14.23f,.76f,8.3f),i==4?gold:glass);
            g.Box(V(0,15,-42),V(6.4f,15,5.1f),signal);
            g.Box(V(0,22.26f,-42),V(6.54f,2.01f,5.2f),ink);
            g.Tube(V(0,26,-32),V(0,35,-32),.32f,.13f,slate,7);
            g.Box(V(0,31,-32),V(8,.39f,.42f),cream);
            g.Oval(V(0,35,-32),Vector3.one*.45f,barrel,6,4);
            for(int k=-1;k<=1;k+=2)
            {
                for(int j=-4;j<=4;j++)
                    g.Box(V(j*2.1f,25,-31.7f+4*k),V(.26f,2.11f,.197f),cream);
                // Davits and enclosed rescue boats, with a continuous handrail on the main deck.
                var boat=V(k*8.52f,15.07f,-32.5f);
                for(int i=-1;i<=1;i+=2)
                    g.Beam(boat+V(-1.3f*k,3.1f,3*i),boat+Fwd*(2.7f*i),.25f,.3f,cream);
                g.Oval(boat,V(1.34f,1.03f,4.49f),signal,8,4);
                g.Box(boat+Up*.82f,V(1.66f,.69f,3.4f),glass);
                g.Box(boat+Up*1.22f,V(1.86f,.22f,3.7f),signal);
                g.Box(V(k*9.91f,9.49f,-5),V(.12f,.14f,46),cream);
                for(int j=-4;j<=4;j++) g.Box(V(k*9.91f,9,j*5.69f-5),V(.11f,1.1f,.12f),cream);
                // The rub strip follows the flare of the bow above the boot stripe.
                g.Beam(V(k*10.16f,4.27f,-30),V(k*10.16f,4.27f,18.32f),.22f,.28f,ink);
                g.Beam(V(k*10.16f,4.27f,18.32f),V(k*8.51f,4.27f,33.61f),.22f,.28f,ink);
                g.Beam(V(k*8.51f,4.27f,33.61f),V(k*4.91f,4.54f,41.3f),.22f,.28f,ink);
                var anchor=V(k*6.61f,6.85f,38.04f);
                var axis=V(k*.92f,0,.41f);
                g.Tube(anchor-axis*.5f,anchor+axis*.48f,.89f,.89f,cream,8);
                g.Tube(anchor+axis*.49f,anchor+axis*.64f,.64f,.64f,ink,8);
                g.Beam(anchor+axis*.67f,anchor+axis*.72f-Up*1.76f,.3f,.27f,slate);
                g.Beam(V(0,34,-32),V(8*k,26,-35),.076f,.076f,slate);
                g.Beam(V(k*8,26,-30),V(k*8,27,-30),.34f,.34f,k==1?mint:barrel);
                for(int i=-4;i<=5;i++)
                    g.Box(V(k*10.07f,6.38f,i*4.63f-7),V(.16f,.6f,1.07f),salt);
                g.Beam(V(k*8,8.94f,30),V(k*3,9.86f,45),.18f,.16f,cream);
                g.Beam(V(k*3,9.86f,45),V(0,10.59f,51),.18f,.16f,cream);
            }
            g.Tube(V(0,9.1f,42),V(0,17.4f,42),.21f,.16f,cream,8);
            g.Box(V(0,17.3f,42),V(.52f,.56f,.51f),gold);
        }

        void Tug(Vector3 point,Quaternion rotation,float scale)
        {
            g.At(point,rotation,scale);
            ShipHull(3.89f,11.8f,3.32f,Ink(0x16374d));
            g.Box(V(0,4.73f,1.66f),V(5.7f,3.12f,9.61f),cream);
            g.Box(V(0,7.41f,2),V(6.12f,2.27f,6.3f),glass);
            g.Box(V(0,8.78f,2),V(6.81f,.52f,6.86f),signal);
            g.Tube(V(0,8,2),V(0,13,2),.14f,.083f,slate,6);
            g.Box(V(0,11.41f,2),V(2.84f,.26f,.23f),cream);
            g.Box(V(0,13,2),V(.38f,.46f,.38f),gold);
            g.Tri(V(0,12.67f,2),V(.5f,12.37f,-.85f),V(0,11.85f,2),signal);
            g.Box(V(0,5.72f,1.69f),V(5.83f,.86f,8.43f),marine);
            g.Box(V(0,6.32f,1.68f),V(6.73f,.28f,10.21f),cream);
            g.Tube(V(0,9.31f,4.85f),V(0,9.31f,5.64f),.62f,.55f,slate,10);
            g.Tube(V(0,9.31f,5.62f),V(0,9.31f,5.69f),.46f,.46f,salt,10);
            for(int k=-1;k<=1;k+=2)
            {
                for(int j=-2;j<=2;j++)
                {
                    g.Box(V(j*1.34f,7.43f,2+k*3.18f),V(.158f,2.12f,.21f),cream);
                    g.Box(V(k*3.09f,7.43f,2+j*1.36f),V(.19f,2.23f,.12f),cream);
                }
                for(int j=-3;j<=2;j++)
                    g.Box(V(k*3.37f,4.08f,j*2.1f),V(.103f,1.68f,.123f),cream);
                g.Box(V(k*3.37f,4.86f,-1.08f),V(.112f,.121f,10.81f),cream);
                g.Beam(V(2*k,3,-4.6f),V(2*k,9.33f,-5.71f),1.3f,1.2f,marine);
                g.Box(V(2*k,9.16f,-5.73f),V(1.43f,.86f,1.32f),signal);
                g.Box(V(2.7f*k,9.42f,1.8f),V(.58f,.67f,.61f),k==1?mint:barrel);
                for(int j=-2;j<=1;j++)
                    g.Tube(V(k*3.47f,2.35f,j*3),V(k*4.31f,2.35f,j*3),1.07f,1.07f,ink,10);
            }
        }

        /// <summary>Lattice quay crane with a suspended articulated container spreader.</summary>
        void Pier(Vector3 point,Quaternion rotation,float scale,int style)
        {
            g.At(point,rotation,scale);
            var c=style==1?Ink(0xf39c17):signal;
            g.Box(Up*.65f,V(36,5.34f,99),slate);
            g.Box(Up*3.51f,V(36.8f,.67f,99.5f),rock);
            for(int j=-6;j<=6;j++)
            {
                g.Box(V(-18.17f,1.75f,j*7.6f),V(1.26f,4.43f,1.26f),ink);
                g.Box(V(-18.17f,4.26f,j*7.6f),V(1.11f,.49f,1.21f),j%2==0?amber:salt);
                if(j%3==0)
                {
                    var pylon=V(-17.04f,3.85f,j*7.6f+1.65f);
                    g.Tube(pylon,pylon+Up*.73f,.31f,.26f,ink,6,false);
                    g.Box(pylon+Up*.74f,V(.49f,.31f,1.55f),signal);
                    var ring=V(-18.31f,1.7f,j*7.6f+2);
                    g.Tube(ring,ring-Right*.58f,1.29f,1.21f,ink,10);
                    g.Tube(ring-Right*.59f,ring-Right*.62f,.73f,.67f,slate,10);
                }
                if(j%4!=1) continue;
                var p=V(-18.27f,.14f,j*7.6f-3.66f);
                for(int k=-1;k<=1;k+=2)
                    g.Beam(p+Fwd*k*.55f,p+V(0,4.76f,.55f*k),.16f,.14f,amber);
                for(int n=0;n<7;n++)
                    g.Box(p+Up*(.07f+n*.655f),V(.17f,.12f,1.12f),cream);
            }
            for(int j=-3;j<=3;j++)
            {
                int high=(int)R(1,4);
                for(int y=0;y<high;y++) Boxcar(V(-12,5.78f+y*3.93f,j*12.32f),(int)R(0,6),false);
            }
            if(style==2)
            {
                for(int j=-1;j<=1;j++)
                {
                    var p=Fwd*(j*30);
                    g.Box(p+V(4,8.5f,0),V(21,11,28),cream);
                    g.Box(p+V(4,12,0),V(21.18f,2,28.2f),glass);
                    g.Box(p+V(-6.67f,7.6f,0),V(.38f,7.8f,13),marine);
                    for(int k=-1;k<=1;k+=2)
                        g.Box(p+V(4,15.43f,k*7.12f),V(22,.46f,15.19f),slate,Quaternion.Euler(14*k,0,0));
                }
                return;
            }
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(V(0,5,10*k),V(24,2.91f,3.46f),c);
                for(int i=-1;i<=1;i+=2)
                    g.Beam(V(9*i,5,k*10),V(i*6,35,4.2f*k),2.24f,2.61f,c);
                g.Beam(V(-5,35,k*3),V(-2,58,k*2),1.22f,1.22f,c);
                g.Beam(V(7,35,k*3),V(-2,58,k*2),1.31f,1.5f,c);
                for(int j=-2;j<=1;j++)
                    g.Beam(V(-2,58,k*2),V(j*22,36,k*2.9f),.176f,.187f,slate);
                for(int j=-6;j<=3;j++)
                {
                    float x=j*7.4f;
                    g.Beam(V(x,34,k*3),V(x+3.7f,37.92f,k*3),.4f,.43f,cream);
                    g.Beam(V(x+3.7f,37.92f,k*3),V(x+7.4f,34,k*3),.4f,.43f,c);
                }
            }
            g.Box(V(-8,34,0),V(76,1.48f,7.1f),c);
            g.Box(V(-8,38.17f,0),V(76,.88f,6.92f),c);
            g.Box(V(21,36,0),V(11,7.54f,9),cream);
            g.Box(V(21,38,0),V(11.28f,1.56f,9.31f),glass);
            g.Box(V(21,39.9f,0),V(12,.47f,9.73f),c);
            g.Box(V(21,32,0),V(12,.67f,11.12f),slate);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(V(-1,15,k*8.2f),V(17,1.23f,1.87f),c);
                g.Box(V(1,34,k*3.61f),V(14,.58f,.18f),salt);
                g.Box(V(-45.28f,38.71f,k*2.8f),V(.72f,.93f,.72f),barrel);
                for(int i=-2;i<=2;i++)
                    g.Box(V(21+i*1.74f,35.02f,k*4.58f),V(.9f,2.08f,.29f),slate);
                for(int i=-1;i<=1;i+=2)
                {
                    g.Box(V(i*8.44f,7.81f,k*9.57f),V(2.61f,1.23f,3.16f),ink);
                    g.Box(V(i*8.44f,9.1f,k*9.39f),V(2.44f,.74f,3.15f),cream);
                }
            }
            g.Box(V(-2,58,0),V(3.5f,1.42f,6),c);
            g.Box(V(-2,59,0),V(.88f,1.35f,.88f),barrel);
            g.Box(V(-41,32.78f,0),V(5,2.45f,5.4f),glass);
            var m=new Geo();
            m.Box(Vector3.zero,V(4.46f,4.1f,11.59f),Ink(0x125782,Corrugated));
            m.Box(Up*2.24f,V(4.88f,.67f,11.61f),amber);
            m.Box(Up*11.4f,V(6.37f,1.47f,7.11f),slate);
            m.Box(Up*12.04f,V(6.72f,.74f,7.41f),c);
            for(int k=-1;k<=1;k+=2)
            {
                m.Box(V(k*2.21f,1.13f,-2.17f),V(.19f,.6f,4.68f),cream);
                for(int j=-1;j<=1;j+=2)
                    m.Beam(V(k*1.89f,2.46f,j*4.51f),V(k*1.89f,11.32f,j*2.71f),.106f,.106f,ink);
            }
            var load=Moving(m,"Container trolley",point,rotation,scale);
            float phase=R(0,Tau);
            motion.Add(t=>load.position=point+rotation*V(-14+13*Sin(t*.56f+phase),21.19f,0)*scale);
        }

        /// <summary>Stepped service gantry over the fairway, clear of the lofted gates.</summary>
        void CraneBridge(RouteFrame f,int index)
        {
            g.At(f.Pos,f.Rotation);
            for(int k=-1;k<=1;k+=2)
            {
                var v=Right*k*29;
                g.Box(v+Up*3,V(11,10,18),slate);
                g.Box(v+Up*13,V(7,26,12),index%2==0?signal:marine);
                g.Box(v+Up*18,V(8.4f,3.53f,13.42f),glass);
                g.Box(v+Up*20,V(9,1.16f,14),cream);
                g.Box(v+Up*13,V(8,1.12f,13),amber);
                for(int n=-1;n<=1;n+=2)
                {
                    var platform=v+V(0,17,n*7);
                    g.Box(platform,V(10.6f,.46f,2.4f),slate);
                    g.Box(platform+V(0,1.17f,n),V(10.6f,.21f,.19f),amber);
                    for(int i=-2;i<=2;i++)
                        g.Box(platform+V(i*2.54f,.62f,n),V(.14f,1.17f,.16f),cream);
                    g.Box(v+V(-4*k,8,n*4),V(1.7f,11,1.73f),ink);
                    g.Box(v+V(-4*k,13.88f,n*4),Vector3.one*1.37f,mint);
                }
                g.Beam(v+Up*9,Right*k*14+Up*24,2,2.28f,signal);
                for(int i=-6;i<6;i++)
                    g.Beam(V(i*5,i%2==0?24:30,k*4),V((i+1)*5,i%2==0?30:24,k*4),.92f,.92f,signal);
                g.Box(V(0,24,k*4.17f),V(68,.37f,.66f),gold);
            }
            g.Box(Up*24,V(70,1.79f,8),slate);
            g.Box(Up*30,V(70,1.14f,8.3f),cream);
        }
    }
}
