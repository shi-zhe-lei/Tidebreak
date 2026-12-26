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
            Arcade(1_521,246);
            Arcade(5_052,272);
            Arcade(8_077,304);
            Arcade(9_956,200);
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
                    Promenade(p.Pos,p.Rotation*Quaternion.Euler(0,k<0?180:0,0),1,(j+k*2)%5==0);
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
                        Tower(p,w,h,j+n+(k+1)*3);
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

        /// <summary>Modular hotel, office and apartment silhouettes with world-space emissive windows.</summary>
        void Tower(Vector3 pos,float w,float h,int seed)
        {
            g.At(pos,Quaternion.Euler(0,(seed%3)*23,0));
            var band=LightBand(seed);
            var facade=Ink(seed%3==0?0x141934:seed%3==1?0x1b2352:0x2f2356,Windows);
            float depth=w*(seed%2==0?.87f:1.13f);
            g.Box(Up*1.2f,V(w+4,9,depth+4),ink);
            g.Box(Up*4.76f,V(w+4.13f,.69f,depth+4.13f),band);
            g.Box(Up*(h*.5f+2),V(w,h-4,depth),facade);
            int style=seed%5;
            if(style==0 || style==2)
            {
                for(int j=-1;j<=1;j+=2)
                    g.Box(V(j*(w*.5f-.73f),h*.5f+3,0),V(.75f,h-5,depth+.3f),band);
                g.Box(Up*(h+5),V(w*.81f,10,depth*.85f),facade);
                g.Box(Up*(h+10),V(w*.84f,1.1f,depth*.89f),band);
                g.Tube(Up*(h+9),Up*(h+21),.54f,.21f,slate,6);
                g.Box(Up*(h+21),Vector3.one*.67f,barrel);
            }
            else if(style==3)
            {
                g.Box(V(w*.25f,h*.72f,0),V(.62f*w,.87f*h,depth*1.06f),facade);
                g.Box(V(w*.25f,h*1.16f,0),V(.63f*w,.68f,depth*1.07f),salt);
                g.Box(V(-w*.29f,h*.73f,0),V(1.86f,h*.55f,depth+.61f),band);
            }
            else
            {
                int levels=RoundToInt(h/12);
                for(int j=1;j<levels;j++)
                    g.Box(Up*(j*h/levels),V(w+1,.56f,depth+1),j%3==1?band:slate);
                g.Box(Up*(h+.49f),V(w+1.2f,1.03f,depth+1.2f),band);
            }
        }

        /// <summary>Stepped promenade and covered grandstand, all behind the course markers.</summary>
        void Promenade(Vector3 pos,Quaternion rot,float scale,bool stands)
        {
            g.At(pos,rot,scale);
            g.Box(Up*.18f,V(24,6,64),ink);
            g.Box(Up*3.16f,V(24.3f,.34f,64),aqua);
            g.Box(Up*3.63f,V(24,.65f,64),slate);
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
        void Arcade(float start,int length)
        {
            int n=CeilToInt(length/12f);
            for(int j=0;j<=n;j++)
            {
                var p=course.Frame(start+j*12);
                g.At(p.Pos,p.Rotation);
                var glow=j%6<3?pink:aqua;
                g.Arc(Up*2,24,1.7f,2.3f,0,PI,16,ink);
                g.Arc(V(0,2,-1.18f),23.76f,.58f,.15f,0,PI,16,glow);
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
