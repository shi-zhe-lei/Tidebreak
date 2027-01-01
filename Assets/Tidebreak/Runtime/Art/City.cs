using System;
using System.Collections.Generic;
using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    internal sealed partial class Coast
    {
        Color32 LightBand(int i)=>(i%5) switch
        {
            0=>pink,1=>aqua,2=>blue,3=>violet,_=>gold
        };

        void NightCity()
        {
            foreach(int s in new[]{182,3_951,7_205,10_540})
            {
                int k=s%2==0?1:-1;
                var p=course.Frame(s,61*k);
                if(!Berth(p,36,36)) p=course.Frame(s,78*k);
                Wheel(p.Pos,p.Rotation*Quaternion.Euler(0,31*k,0),.91f);
                footprints.Add((p.Pos,54));
                Flush("Wheel "+s);
            }
            foreach(int s in new[]{583,2_286,4_826,6_318,8_986,11_160})
            {
                var p=course.Frame(s,s%3==1?79:-79);
                Beacon(p.Pos,p.Rotation,R(.81f,1.4f));
                footprints.Add((p.Pos,47));
            }
            Flush("Signal towers");
            // The south and west reaches carry gardens lit from beneath the elevated line.
            foreach(int s in new[]{1_897,3_176,5_759,6_894,8_583,9_581})
            {
                int k=s%2==0?1:-1;
                var frame=course.Frame(s,68*k);
                if(Berth(frame,32,37))
                {
                    Pavilion(frame.Pos,Quaternion.LookRotation(frame.Right*k));
                    footprints.Add((frame.Pos,44));
                }
            }
            Flush("Night gardens");
            Arcade(1_521,246,0);
            Arcade(5_052,272,1);
            Arcade(8_077,304,2);
            Arcade(9_956,200,3);
            for(int j=0;j<course.Length/68;j++)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    var p=course.Frame(j*68,k*36);
                    if(!Berth(p,13,32)) p=course.Frame(j*68,k*46);
                    if(!Berth(p,13,32)) continue;
                    bool room=true;
                    foreach(var b in footprints)
                        if((b.point-p.Pos).sqrMagnitude<44*44) {room=false;break;}
                    if(!room) continue;
                    if((j+2*k)%9==0)
                    {
                        Yacht(p.Pos,1.24f,R(0,180),0xf63a70);
                        continue;
                    }
                    // Stagger open parks, market fronts and music venues across the two banks.
                    int block=(j+(k<0?1:0))%9;
                    Promenade(p.Pos,p.Rotation*Quaternion.Euler(0,k<0?180:0,0),1,block);
                }
                if(j%5==4) Flush("Embankment "+j);
            }
            for(int j=0;j<course.Length/47;j++)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    for(int n=0;n<2;n++)
                    {
                        var p=course.Frame(j*47+R(-15,15),k*(n==0?R(80,113):R(138,310))).Pos;
                        float w=n==0?R(17,34):R(26,48);
                        if(!Reserve(p,w*.75f+4)) continue;
                        float h=n==0?R(25,99):R(55,187);
                        Tower(p,w,h,j*7+n+(k+1)*3);
                    }
                }
                if(j%8==7) Flush("City blocks "+j);
            }
        }

        /// <summary>Lantern pavilions on floating terraces mark the open water between dense districts.</summary>
        void Pavilion(Vector3 point,Quaternion turn)
        {
            g.At(point,turn);
            g.Tube(Up*-2,Up*2,32,32,ink,32);
            g.Tube(Up*2,Up*2.48f,32,31,pink,32);
            for(int i=0;i<18;i++)
            {
                var a=Compass(i*Tau/18); var b=Compass((i+1)*Tau/18);
                var stem=Up*3+(a+b)*6;
                var l=a*26+Up*(i%2==0?24:17);
                var r=b*26+Up*(i%2==0?17:24);
                var peak=(a+b)*15+Up*35;
                g.Tri(stem,l,r,i%2==0?Ink(0x4a2366,Glass):Ink(0x1e2655,Glass));
                g.Tri(peak,l,r,i%2==0?Ink(0x74355d,Coat):Ink(0x213863,Coat));
                g.Beam(stem,l,.45f,.54f,aqua);
                g.Beam(stem,r,.45f,.54f,violet);
                g.Beam(l,peak,.52f,.72f,pink);
                g.Beam(peak,r,.52f,.72f,pink);
                g.Oval(peak,Vector3.one*.82f,gold,7,4);
            }
            g.Tube(Up*2,Up*27,14,11,Ink(0x2f183e,Windows),18);
            g.Oval(Up*29,V(11,12,11),amber,14,8);
            for(int k=-1;k<=1;k+=2)
            {
                g.Beam(V(0,8,k*6),V(0,51,k*9),.59f,.7f,cream);
                for(int j=-2;j<=2;j++)
                {
                    float h=42+4*Cos(2.41f*j);
                    g.Beam(V(0,h-14,0),V(3.4f*j,h,k*8),.23f,.28f,slate);
                    g.Oval(V(3.4f*j,h,k*8),V(1.08f,3.77f,1.16f),j%2==0?gold:barrel,9,6);
                }
            }
        }

        /// <summary>Faceted glass as a continuous wrapped ribbon, with one pair of luminous spines.</summary>
        void RibbonSpire(float width,float height,Color32 band,Color32 facade)
        {
            const int sides=8;
            Vector3 Rim(int face,int level)
            {
                float t=level*.2f;
                return Compass(face*Tau/sides+t*1.27f)*(width*(.56f-.23f*t*t))+
                       Up*Lerp(5,height+9,t);
            }
            for(int side=0;side<sides;side++)
            {
                for(int level=0;level<5;level++)
                {
                    var a=Rim(side,level); var b=Rim(side+1,level);
                    var c=Rim(side+1,level+1); var d=Rim(side,level+1);
                    g.Quad(a,b,c,d,side%4==0?glass:facade);
                    if(side%4==0) g.Beam(a,d,.71f,.71f,band);
                }
                g.Tri(Rim(side,5),Rim(side+1,5),Up*(height+15),ink);
            }
            g.Tube(Up*(height+8),Up*(height+9.55f),width*.34f,width*.34f,band,sides,false);
            g.Tube(Up*(height+12),Up*(height+30),1.36f,.22f,slate,6);
            g.Box(Up*(height+30),Vector3.one*.82f,barrel);
        }

        /// <summary>Split towers frame the sky beneath a lit summit garden.</summary>
        void SkyGarden(float w,float h,float d,Color32 band,Color32 facade)
        {
            for(int k=-1;k<=1;k+=2)
            {
                float top=h*(k>0?1.11f:1);
                g.Box(V(k*w*.34f,top*.5f,0),V(w*.34f,top,d*.92f),facade);
                g.Box(V(k*w*.17f,top*.5f,0),V(.65f,top,d*.93f),band);
                g.Box(V(k*w*.34f,top,0),V(.36f*w,.86f,d*.96f),salt);
                g.Beam(V(.18f*w*k,h*.39f,0),V(-.18f*w*k,h*.68f,0),1.3f,2.1f,slate);
            }
            g.Box(Up*(h*.88f),V(w*1.12f,7,d*.68f),glass);
            g.Box(Up*(h*.88f+3.75f),V(w*1.14f,.76f,d*.71f),band);
            g.Box(Up*(h*.88f-3.75f),V(w*1.14f,.76f,d*.71f),band);
            g.Box(Up*(h*.25f),V(.38f*w,h*.5f,d*.67f),facade);
        }

        /// <summary>Modular hotel, office and apartment silhouettes with world-space emissive windows.</summary>
        void Tower(Vector3 pos,float w,float h,int seed)
        {
            g.At(pos,Quaternion.Euler(0,(seed%3)*23,0));
            var band=LightBand(seed);
            var facade=Ink(seed%3==0?0x141934:seed%3==1?0x1b2352:0x2f2356,Windows);
            float depth=w*(seed%2==0?.87f:1.13f);
            g.Box(Up*1.2f,V(w+4,9,depth+4),ink);
            g.Box(Up*4.76f,V(w+4.13f,.69f,depth+4.13f),band);
            int style=seed%8;
            if(style==0 && h>=52)
            {
                RibbonSpire(w,h,band,facade);
                return;
            }
            if(style==5 && h>=47)
            {
                SkyGarden(w,h,depth,band,facade);
                return;
            }
            if(style==6)
            {
                for(int row=0;row<4;row++)
                {
                    var center=V(0,h*(row+.5f)*.25f,0);
                    var rot=Quaternion.Euler(0,row*9,0);
                    float span=w*(1-.122f*row);
                    g.Box(center,V(span,h*.25f,.84f*span),facade,rot);
                    g.Box(center+Up*(h*.125f),V(span+1.3f,.93f,.84f*span+1.3f),row%2==0?band:blue,rot);
                }
                return;
            }
            g.Box(Up*(h*.5f+2),V(w,h-4,depth),facade);
            if(style==0 || style==2 || style==7)
            {
                for(int j=-1;j<=1;j+=2)
                    g.Box(V(j*(w*.5f-.73f),h*.5f+3,0),V(.75f,h-5,depth+.3f),band);
                g.Box(Up*(h+5),V(w*.81f,10,depth*.85f),facade);
                g.Box(Up*(h+10),V(w*.84f,1.1f,depth*.89f),band);
                g.Tube(Up*(h+9),Up*(h+21),.54f,.21f,slate,6);
                g.Box(Up*(h+21),Vector3.one*.67f,barrel);
            }
            else if(style==3 || style==5)
            {
                g.Box(V(w*.25f,h*.72f,0),V(.62f*w,.87f*h,depth*1.06f),facade);
                g.Box(V(w*.25f,h*1.16f,0),V(.63f*w,.68f,depth*1.07f),salt);
                g.Box(V(-w*.29f,h*.73f,0),V(1.86f,h*.55f,depth+.61f),band);
            }
            else
            {
                int levels=Min(7,RoundToInt(h/12));
                for(int j=1;j<levels;j++)
                    g.Box(Up*(j*h/levels),V(w+1,.56f,depth+1),j%3==1?band:slate);
                g.Box(Up*(h+.49f),V(w+1.2f,1.03f,depth+1.2f),band);
            }
        }

        /// <summary>Stalls sit back from the water, under strings of low, warm paper lanterns.</summary>
        void NightMarket(bool warm)
        {
            Color32 roof=warm?Ink(0xd2375b,Coat):Ink(0x174590,Coat);
            g.Box(V(7,8,0),V(9,8,60),Ink(0x261f42,Windows));
            g.Box(V(7,12,0),V(9.49f,.66f,60.3f),warm?pink:blue);
            for(int j=-2;j<=2;j++)
            {
                var p=Fwd*(j*11.84f);
                var stripe=(j%2==0)==warm?pink:amber;
                g.Box(p+V(.7f,6.41f,0),V(4,5,10.4f),ink);
                g.Box(p+V(-1.34f,7.32f,0),V(.13f,2.28f,8.92f),Ink(0xffac66,Glow));
                g.Box(p+V(-1.72f,6.03f,0),V(1.6f,.31f,10),cream);
                g.Box(p+V(-.44f,9,0),V(7.7f,.37f,11.47f),roof,Quaternion.Euler(0,0,12));
                g.Box(p+V(-4.16f,7.91f,0),V(.44f,.82f,11.48f),stripe);
                for(int k=-1;k<=1;k+=2)
                {
                    g.Box(p+V(-3.69f,6,k*4.57f),V(.21f,4.17f,.26f),slate);
                    g.Box(p+V(-1.47f,7.23f,k*2.23f),V(.22f,2.48f,.25f),ink);
                }
            }
            for(int j=-1;j<=1;j++) g.Box(V(-8,8,j*29),V(.23f,8,.27f),marine);
            for(int j=-8;j<8;j++)
            {
                Vector3 Cable(float i)=>V(-8,12-2.65f*Abs(Sin(i*PI/8)),i*3.625f);
                var a=Cable(j);var b=Cable(j+1);
                g.Quad(a,b,b-Up*.11f,a-Up*.11f,cream);
                var p=(a+b)*.5f;
                g.Tube(p-Up*1.84f,p,.52f,.53f,j%3==0?amber:Ink(0xff7049,Glow),6,false);
                g.Tube(p-Up*2,p-Up*1.83f,.39f,.45f,ink,6,false);
            }
        }

        /// <summary>Three rising sail roofs shelter a waterfront theatre. The long front edge faces the course.</summary>
        void SailTheatre(Color32 edge)
        {
            g.Box(Up*6,V(22,4,59),ink);
            g.Box(Up*8,V(22.3f,.41f,59.43f),edge);
            // Warm lobby light between thin piers below the cold roof.
            for(int i=-9;i<=9;i++)
            {
                var window=V(-11.07f,5.81f,i*3);
                g.Box(window,V(.21f,2.66f,2.49f),i%4==0?gold:Ink(0x7a51ab,Glow));
                g.Box(window+V(-.07f,.62f,0),V(.29f,.15f,2.56f),ink);
            }
            for(int j=-1;j<=1;j++)
            {
                float peak=j==0?31:23;
                Vector3 Shell(int i,bool front)
                {
                    float t=i*.2f;
                    return V(front?-10+4*t:10,8+(peak-8)*t*t+(front?0:6*(1-t)),j*19.62f-9.8f+17*t);
                }
                for(int i=0;i<5;i++)
                {
                    var a=Shell(i,true);var b=Shell(i+1,true);
                    var c=Shell(i+1,false);var d=Shell(i,false);
                    g.Quad(a,b,c,d,j==0?Ink(0x32839f,Glass):Ink(0x424088,Glass));
                    if(i==0) g.Tri(a,b,V(b.x,8,b.z),Ink(0x211e4f,Windows));
                    else g.Quad(a,b,V(b.x,8,b.z),V(a.x,8,a.z),Ink(0x211e4f,Windows));
                    g.Beam(a,b,.44f,.51f,edge);
                    g.Beam(b,c,.28f,.32f,i==4?salt:blue);
                    g.Beam(b,V(b.x,8,b.z),.31f,.42f,slate);
                }
                g.Quad(Shell(5,true),Shell(5,false),V(10,8,j*19.62f+7.2f),V(-6,8,j*19.62f+7.2f),glass);
                for(int i=1;i<6;i++)
                {
                    var top=Shell(5,true);
                    var a=Vector3.Lerp(top,Shell(5,false),i/6f);
                    g.Beam(a,V(a.x,8,a.z),.24f,.31f,i%2==1?blue:violet);
                }
            }
        }

        /// <summary>Stepped promenade and covered grandstand, all behind the course markers.</summary>
        void Promenade(Vector3 pos,Quaternion rot,float scale,int block)
        {
            g.At(pos,rot,scale);
            g.Box(Up*.18f,V(24,6,64),ink);
            g.Box(Up*3.16f,V(24.3f,.34f,64),LightBand(block+1));
            g.Box(Up*3.63f,V(24,.65f,64),slate);
            if(block==0 || block==5) { NightMarket(block==0);return; }
            if(block==2) { SailTheatre(aqua);return; }
            bool stands=block==3 || block==7;
            for(int j=-2;j<=2;j++)
            {
                var p=V(-10,4,j*14);
                g.Box(p+Up*2.89f,V(.32f,5.94f,.32f),slate);
                g.Beam(p+Up*5.78f,p+V(-2.24f,7,0),.32f,.31f,slate);
                g.Box(p+V(-2.43f,6.92f,0),V(1.18f,.26f,.51f),salt);
                if(!stands && j%2==0)
                {
                    g.Box(p+V(5,.43f,0),V(4,.97f,7),ink);
                    Palm(p+V(5,1,0),6.3f);
                }
            }
            if(stands)
            {
                for(int j=0;j<6;j++)
                {
                    float h=j*1.86f;
                    var v=V(-6+j*2.86f,4+h,0);
                    g.Box(v,V(3.1f,2.42f,59),j%2==0?marine:slate);
                    g.Box(v+V(-1.59f,1,0),V(.18f,.31f,58),j%3==0?pink:blue);
                    for(int a=0;a<25;a++)
                    {
                        var b=v+V(0,1.71f,-27+a*2.22f);
                        g.Quad(b+V(0,-.55f,-.57f),b+V(0,-.55f,.57f),b+V(0,.67f,.42f),b+V(0,.67f,-.42f),Freight[(a+j)%6]);
                    }
                }
                for(int i=-2;i<=2;i++)
                    g.Beam(V(11,7,i*14),V(9,21.3f,i*14),.72f,.72f,cream);
                g.Box(V(1,20.72f,0),V(22,1.1f,63),ink,Quaternion.Euler(0,0,5));
                g.Box(V(-10,19.78f,0),V(.62f,.81f,63),pink);
            }
            else
            {
                g.Box(V(8,6,0),V(7,7,61),Ink(0x203552,Windows));
                g.Box(V(8,9.64f,0),V(8,.27f,61),violet);
            }
        }

        /// <summary>A pair of tapering supports suspend an occupied observation deck and antenna.</summary>
        void Beacon(Vector3 point,Quaternion rotation,float scale)
        {
            g.At(point,rotation,scale);
            g.Tube(Up*-3,Up*9,25,24,ink,12);
            g.Tube(Up*9,Up*10,24,24,pink,12);
            for(int k=-1;k<=1;k+=2)
            {
                g.Beam(V(14*k,5,0),V(3*k,111,0),7.41f,6.71f,slate);
                g.Beam(V(14*k,5,-3.5f),V(3*k,111,-3.5f),.99f,1.11f,aqua);
                g.Beam(V(14*k,5,3.5f),V(3*k,111,3.5f),.99f,1.11f,pink);
            }
            g.Tube(Up*85,Up*96,6,19,cream,22);
            g.Tube(Up*96,Up*98,20,20,pink,22);
            g.Tube(Up*98,Up*109,19,18,Ink(0x261642,Windows),22);
            g.Tube(Up*109,Up*111,19,16,aqua,22);
            g.Tube(Up*111,Up*139,8,2,slate,16);
            g.Tube(Up*139,Up*172,1.44f,.48f,blue,8);
            for(int i=0;i<4;i++) g.Tube(Up*(142+i*8),Up*(145+i*8),1.59f,1.37f,barrel,8);
            g.Oval(Up*173,Vector3.one,barrel,8,5);
        }

        /// <summary>Light ribs follow both position and tangent along a bend. There is no straight chord across it.</summary>
        void Arcade(float start,int length,int district)
        {
            int n=CeilToInt(length/12f);
            for(int j=0;j<=n;j++)
            {
                var p=course.Frame(start+j*12);
                g.At(p.Pos,p.Rotation);
                var glow=district switch
                {
                    0=>j%6<3?pink:aqua,1=>j%4<2?violet:blue,
                    2=>j%4<2?pink:gold,_=>LightBand(j/2)
                };
                if(district==1 || district==3)
                {
                    // Leave a stripe of open sky down the tram district. The final gallery closes into a crest.
                    float rise=district==1?4*Cos(j*PI*.25f):2*Sin(j*PI*.2f);
                    for(int k=-1;k<=1;k+=2)
                    {
                        var knee=V(k*20,15,0);
                        var tip=V(k*(district==1?5:0),24+rise,0);
                        g.Beam(V(k*23,2,0),knee,2.42f,1.2f,ink);
                        g.Beam(knee,tip,2.42f,1.2f,ink);
                        g.Beam(V(k*23,2,-1.24f),knee-Fwd*1.24f,.17f,.51f,glow);
                        g.Beam(knee-Fwd*1.24f,tip-Fwd*1.24f,.17f,.51f,glow);
                        if(district==1) g.Box(tip,V(.78f,1.22f,2.43f),salt);
                    }
                }
                else
                {
                    int sides=district==2?8:16;
                    g.Arc(Up*2,24,1.7f,2.3f,0,PI,sides,ink);
                    g.Arc(V(0,2,-1.18f),23.76f,.58f,.15f,0,PI,sides,glow);
                    if(district==2)
                        for(int k=-1;k<=1;k+=2)
                            g.Tube(V(9*k,19,0),V(9*k,23,0),.86f,.86f,glow,6);
                }
                for(int k=-1;k<=1;k+=2)
                {
                    g.At(p.Pos,p.Rotation);
                    g.Box(V(22.65f*k,1,0),V(2.68f,5,3),slate);
                    if(j==n) continue;
                    var q=course.Frame(start+j*12+12);
                    g.Matrix=Matrix4x4.identity;
                    Vector3 Edge(RouteFrame f,float x,float y)=>f.Pos+f.Right*(x*k)+Up*y;
                    g.Quad(Edge(p,23,3),Edge(q,23,3),Edge(q,20,15),Edge(p,20,15),Ink(0x202249,Windows));
                    g.Beam(Edge(p,22.42f,3),Edge(q,22.42f,3),.42f,.62f,blue);
                    g.Beam(Edge(p,19.36f,14),Edge(q,19.36f,14),.62f,.36f,glow);
                }
            }
            Flush("Light arcade "+start);
        }
    }
}
