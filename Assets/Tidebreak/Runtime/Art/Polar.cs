using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    internal sealed partial class Coast
    {
        /// <summary>Keep the research station, calving front and pack ice in separate culling sectors.</summary>
        void PolarCoast()
        {
            void Site(float fraction,int side,float radius,System.Action<Vector3,Quaternion> build)
            {
                for(int i=0;i<4;i++)
                {
                    var f=course.Frame(course.Length*fraction,side*(course.Width+radius+8+i*14));
                    if(!Reserve(f.Pos,radius)) continue;
                    build(f.Pos,f.Rotation);
                    return;
                }
            }

            Site(.016f,-1,35,WinterLab);
            Site(.021f,1,39,Icebreaker);
            Site(.988f,1,23,Observatory);
            Flush("Winter harbour");
            Site(.141f,1,28,(p,q)=>SkyEye(p,q*Quaternion.Euler(0,-138,0)));
            Site(.152f,1,23,Observatory);
            Site(.164f,1,23,Observatory);
            Flush("Polar observatories");
            Site(.809f,-1,39,(p,q)=>Icebreaker(p,q*Quaternion.Euler(0,180,0)));
            Flush("Survey vessel");
            Site(.953f,-1,28,(p,q)=>SkyEye(p,q*Quaternion.Euler(0,119,0)));
            Site(.965f,1,35,(p,q)=>WinterLab(p,q*Quaternion.Euler(0,180,0)));
            Flush("Night watch");
            IceCavern();
            int habitat=0;
            foreach(float t in new[]{.085f,.198f,.285f,.364f,.571f,.657f,.73f,.846f,.896f})
            {
                int k=habitat++%2==0?1:-1;
                Site(t,k,11,(p,q)=>SealColony(p,q*Quaternion.Euler(0,k*52,0)));
                Flush("Seal bank "+habitat);
            }

            for(int i=0;i<84;i++)
            {
                float t=i/84f;
                bool calving=t>.59f && t<.76f;
                bool open=t>.765f && t<.935f;
                for(int k=-1;k<=1;k+=2)
                {
                    if(!open && (i%3!=0 || calving))
                    {
                        float r=R(39,95);
                        var peak=course.Frame(t*course.Length,k*(r+R(76,142))).Pos;
                        if(Reserve(peak,r))
                            Serac(peak,r,r*R(.69f,1.96f),true);
                    }
                    if(t>course.Spec.Bridges[0]-.017f && t<course.Spec.Bridges[2]+.036f) continue;
                    if(calving || (!open && R()<.47f))
                    {
                        float r=calving?R(24,39):R(11,32);
                        var wall=course.Frame(t*course.Length,k*(course.Width+r+R(10,23))).Pos;
                        if(Reserve(wall,r))
                            Serac(wall,r,r*(calving?R(1.1f,2.56f):R(.35f,1.1f)),calving);
                    }
                    for(int j=0;j<3;j++)
                    {
                        float r=R(3,13);
                        var floe=course.Frame(t*course.Length+R(-32,32),k*(course.Width+r+R(11,open?128:55))).Pos;
                        if(Reserve(floe,r)) Serac(floe,r,R(1.1f,3.6f),false);
                    }
                }
                if(i%4==3) Flush(calving?"Calving front "+i:"Ice field "+i);
            }
        }

        /// <summary>Use the same instruments and vessel as the race for the menu horizon.</summary>
        void PolarShowcase()
        {
            for(int i=-5;i<=5;i++)
                Ridge(V(i*92,0,R(340,518)),R(68,162),R(57,218));
            SkyEye(V(42,0,131),Quaternion.Euler(0,-156,0));
            WinterLab(V(-62,0,145),Quaternion.Euler(0,-60,0));
            Icebreaker(V(11,0,87),Quaternion.Euler(0,115,0));
            SealColony(V(22,0,54),Quaternion.Euler(0,22,0));
            for(int k=-1;k<=1;k+=2)
            {
                Serac(V(112*k,0,97),42,65,true);
                for(int i=0;i<8;i++)
                    Serac(V(k*R(27,83),0,R(30,45)),R(3,8),R(1,3),false);
            }
        }

        /// <summary>A haul-out site on low pack ice, away from the beacons used for the timing challenge.</summary>
        void SealColony(Vector3 point,Quaternion rotation)
        {
            Serac(point,10,1.28f,false);
            g.At(point,rotation);
            void Seal(float x,float z,float yaw,float size,bool pup)
            {
                var q=Quaternion.Euler(0,yaw,0);
                var body=Ink(pup?0xe6eeec:0x456082,Coat);
                Vector3 P(float u,float v,float w)=>V(x,1.27f,z)+q*V(u,v,w)*size;
                g.Oval(P(0,.38f,0),V(.68f,.64f,1.48f)*size,body,8,4,q);
                g.Tube(P(0,.44f,.76f),P(0,1.42f,1.22f),.62f*size,.4f*size,body,8,false);
                g.Oval(P(0,1.49f,1.22f),Vector3.one*.5f*size,body,8,5);
                g.Oval(P(0,1.39f,1.61f),V(.35f,.26f,.27f)*size,rock,6,4,q);
                g.Oval(P(0,1.48f,1.83f),Vector3.one*.12f*size,ink,5,3);
                for(int k=-1;k<=1;k+=2)
                {
                    g.Oval(P(k*.28f,1.59f,1.61f),Vector3.one*.089f*size,ink,5,3);
                    g.Oval(P(k*.75f,.16f,.1f),V(.28f,.12f,.72f)*size,body,6,3,q*Quaternion.Euler(0,-k*34,0));
                    g.Oval(P(k*.28f,.22f,-1.47f),V(.25f,.17f,.62f)*size,body,6,3,q*Quaternion.Euler(0,-k*21,0));
                }
            }
            Seal(-2,-.7f,143,1.56f,false);
            Seal(2,-.9f,-128,1.4f,false);
            Seal(.3f,-2.9f,-45,.86f,true);
        }

        /// <summary>Split blue ice prisms rooted in the wall, with a dim inner face and a narrow luminous seam.</summary>
        void CrystalShelf(Vector3 foot,Vector3 axis,Vector3 along,float level)
        {
            var shelf=foot+axis*.8f;
            g.Oval(shelf,V(3.3f,2.6f,4.5f),Ink(0x487ab0,Glacier),8,4,Quaternion.LookRotation(along));
            for(int j=-3;j<=3;j++)
            {
                float h=level*(1+.31f*Sin(j*13.73f+foot.x)-.17f*Abs(j));
                var root=shelf+along*j*1.1f;
                var ridge=root+Up*h*.69f+along*(j*.88f)-axis*(1.09f+.67f*Cos(j*2));
                var tip=ridge+(ridge-root)*.42f;
                float radius=.52f+h*.084f;
                for(int i=0;i<5;i++)
                {
                    Vector3 Facet(int m)=>Compass(m*Tau/5)*radius;
                    var a=Facet(i);var b=Facet(i+1);
                    var p=ridge+a*.77f;var q=ridge+b*.77f;
                    g.Quad(root+a,root+b,q,p,Ink(i%2==0?0x4586e7:0x6ad4ff,Glacier));
                    g.Tri(p,q,tip,i==1?Ink(0x4eabff,Glow):cliff);
                    if(i==3) g.Tri(root+a-axis*.04f,p-axis*.04f,Vector3.Lerp(p,q,.16f)-axis*.04f,aqua);
                }
            }
        }

        /// <summary>Snow-covered stairway to the sampling pier, with fenders and an articulated launch crane.</summary>
        void LaunchPier()
        {
            g.Box(V(19,1.2f,0),V(11,2,42),slate);
            g.Box(V(19,2.23f,0),V(11,.19f,42),rock);
            for(int j=-3;j<=3;j++)
            {
                g.Box(V(24.6f,.91f,6*j),V(.65f,3.6f,1.4f),ink);
                g.Box(V(24.6f,1.71f,6*j),V(.69f,.37f,1.44f),amber);
                g.Tube(V(22,-2,6*j),V(22,3.1f,6*j),.48f,.48f,marine,7);
            }
            for(int j=0;j<11;j++) g.Box(V(14.39f+.66f*j,6.08f-j*.36f,-14),V(.75f,.4f,3.38f),cream);
            for(int k=-1;k<=1;k+=2)
            {
                g.Beam(V(14,7.4f,-14+k*1.6f),V(21.4f,3.57f,-14+k*1.6f),.12f,.12f,amber);
                for(int j=0;j<=2;j++)
                    g.Box(V(14+j*3.6f,5.87f-j*1.43f,-14+k*1.6f),V(.14f,3.32f,.14f),marine);
            }
            g.Tube(V(19,2,13),V(19,8,13),1.47f,1.18f,signal,9);
            g.Tube(V(19,7,13),V(19,8,13),1.64f,1.64f,ink,9);
            var joint=V(23,14,10);var hook=V(30,11,7);
            g.Beam(V(19,8,13),joint,1.34f,1.36f,signal);
            g.Beam(joint,hook,1,1.06f,signal);
            g.Beam(V(19,6,13),V(26,12.6f,8.6f),.41f,.55f,slate);
            g.Tube(hook,hook-Up*7,.097f,.097f,ink,5,false);
            g.Oval(hook-Up*7,V(1.35f,1.35f,1.35f),amber,9,5);
            g.Tube(hook-Up*7.2f,hook-Up*6.7f,1.42f,1.42f,marine,10);
            for(int j=0;j<3;j++)
                g.Box(V(16.6f,3.45f+j%2*2.27f,-6+j/2*7),V(4,2.23f,6),j==2?signal:Ink(0x4586a8,Corrugated));
        }

        /// <summary>Bridge wings, deck lifelines, hull livery and a stern oceanographic winch.</summary>
        void SurveyDeck()
        {
            for(int k=-1;k<=1;k+=2)
            {
                for(int i=-4;i<=2;i++)
                {
                    float z=i*5;
                    g.Box(V(8.74f*k,7.69f,z),V(.14f,1.56f,.14f),cream);
                    for(int j=0;j<2;j++) g.Box(V(8.74f*k,7.74f+j*.64f,z-2.5f),V(.12f,.12f,5),j==0?cream:amber);
                    if(i<=-1 || i==2)
                    {
                        g.Tube(V(8.48f*k,5,z),V(9.1f*k,5,z),.54f,.54f,cream,8);
                        g.Tube(V(9.1f*k,5,z),V(9.2f*k,5,z),.4f,.4f,ink,8);
                    }
                }
                for(int i=0;i<3;i++)
                {
                    float z=-4+i*1.9f;
                    g.Quad(V(7.9f*k,1,z),V(7.9f*k,1,z+1.18f),
                           V(9.01f*k,6.8f,z+4.52f),V(9.01f*k,6.8f,z+3.34f),i==1?aqua:cream);
                }
                for(int i=-2;i<=2;i++)
                    g.Box(V(k*8.58f,20.61f,8+i*2.19f),V(.24f,1.83f,1.77f),i==0?gold:ink);
                for(int i=-1;i<=1;i+=2)
                {
                    g.Beam(V(k*6,15,-6+i*3),V(k*9.8f,14.5f,-6+i*3),.42f,.42f,slate);
                    g.Beam(V(k*9.1f,14.5f,-6+i*3),V(k*8,10,-6+i*3),.13f,.12f,ink);
                    g.Beam(V(7*k,7,-27+i*3),V(7*k,12,-27),.43f,.43f,cream);
                }
                g.Tube(V(3.5f*k,9,-24),V(3.9f*k,9,-24),2,2,cream,12);
            }
            g.Tube(V(-3.5f,9,-24),V(3.5f,9,-24),1.64f,1.64f,ink,10);
            for(int i=-3;i<=3;i++)
                g.Tube(V(i-.09f,9,-24),V(i+.09f,9,-24),1.73f,1.73f,amber,10,false);
            g.Tube(V(0,10,-24),V(0,15.77f,-29),.12f,.12f,cream,5,false);
            g.Tube(V(0,15.77f,-29),V(0,2,-35),.12f,.12f,cream,5,false);
            g.Oval(V(0,2,-35),V(1.39f,1.56f,1.39f),signal,8,5);
            g.Tube(V(0,1.6f,-35),V(0,2.11f,-35),1.45f,1.45f,amber,9);
        }

        /// <summary>Asymmetric fracture faces, compressed blue layers and a windswept cap inside a reserved circle.</summary>
        void Serac(Vector3 point,float radius,float height,bool high)
        {
            g.At(point,Quaternion.Euler(0,R(0,360),0));
            int n=high?10:7;
            var a=new Vector3[n];
            var b=new Vector3[n];
            var edge=new Vector3[n];
            for(int i=0;i<n;i++)
            {
                edge[i]=Compass(Tau*i/n)*radius*R(.78f,.99f);
                a[i]=edge[i]-Up*2;
            }
            int layers=high?5:2;
            for(int l=1;l<=layers;l++)
            {
                float h=high?l switch {1=>.14f,2=>.45f,3=>.51f,4=>.9f,_=>1}:l==1?.69f:1;
                float taper=high?1-h*.44f:1-h*.15f;
                for(int i=0;i<n;i++)
                {
                    float y=h*height*(1+.13f*edge[i].x/radius+R(-.04f,.04f));
                    b[i]=edge[i]*taper+V(-radius*h*.13f,y,0);
                }
                for(int i=0;i<n;i++)
                {
                    int j=(i+1)%n;
                    var c=Fade(l==layers?grass:l==3?Ink(0x3682b5):Blend(Ink(0x327cab),cliff,h),R(.77f,1.17f));
                    c.a=Glacier;
                    g.Tri(a[i],b[i],b[j],c);
                    g.Tri(a[i],b[j],a[j],Fade(c,R(.71f,1.1f)));
                }
                (a,b)=(b,a);
            }
            for(int i=0;i<n;i++) g.Tri(a[i],Up*height,a[(i+1)%n],Fade(grass,R(.91f,1.05f)));
            if(!high) return;
            for(int i=0;i<5;i++)
            {
                var basePoint=edge[i*2]*.81f;
                var tip=basePoint*.85f+Up*height*R(.52f,1.23f);
                g.Tube(basePoint-Up*2,tip,radius*.16f,.12f*radius,i%2==0?cliff:sand,5,false);
                g.Tube(tip,tip+V(radius*.065f,height*.15f,0),radius*.12f,0,grass,5,false);
            }
        }

        /// <summary>Loft a faceted shell along the course, with daylight through two high roof fractures.</summary>
        void IceCavern()
        {
            const int steps=68, crown=7, count=crown*2+1;
            var inside=new Vector3[count];
            var outside=new Vector3[count];
            var prior=new Vector3[count];
            var shell=new Vector3[count];
            var vein=Ink(0x34ceff,Glow);
            var blueIce=Ink(0x0c467e,Coat);
            // The first and last natural bridges sit inside the portals. Two openings frame the middle arch.
            var arches=course.Spec.Bridges;
            float start=arches[0]-.004f, end=arches[2]+.020f;
            float first=arches[1]-.018f, second=arches[1]+.023f;
            bool lastRoof=false;
            for(int i=0;i<=steps;i++)
            {
                float t=Lerp(start,end,(float)i/steps);
                var f=course.Frame(t*course.Length);
                float vault=30+Sin(i*.29f)*6+R(-2,4);
                inside[crown]=f.Pos+V(0,vault,0)+f.Right*R(-4,4);
                outside[crown]=inside[crown]+Up*R(8,19);
                for(int k=-1;k<=1;k+=2)
                {
                    // A reserved disk also protects later scenery placement around the cave.
                    float x=course.Width+R(12,18);
                    var axis=f.Right*k;
                    float depth=R(12,22);
                    while(depth>3 && !Clear(f.Pos+axis*(x+depth*.5f),depth*.5f+3)) depth-=2;
                    footprints.Add((f.Pos+axis*(x+depth*.5f),depth*.5f+6));
                    int j=k==-1?0:count-1;
                    inside[j]=f.Pos+axis*x-Up*3;
                    inside[j-k]=f.Pos+axis*(x-1)+Up*R(2,4);
                    inside[j-2*k]=f.Pos+axis*(x-3)+Up*R(5,7);
                    inside[j-3*k]=f.Pos+axis*(x+2)+Up*R(10,14);
                    inside[j-4*k]=f.Pos+axis*(x-4)+Up*R(15,18);
                    inside[j-5*k]=f.Pos+axis*R(11,19)+Up*(vault*.63f+5);
                    inside[j-6*k]=f.Pos+axis*R(7,11)+Up*(vault*.87f+2);
                    outside[j]=f.Pos+axis*(x+depth)-Up*3;
                    for(int l=1;l<=6;l++)
                    {
                        float sweep=l/6f;
                        outside[j-l*k]=f.Pos+axis*(x+depth-sweep*sweep*(x+depth-12))
                                      +Up*Lerp(6,vault+R(5,16),sweep);
                    }
                    if((i+(k>0?2:0))%5==1)
                    {
                        // Leave visual space around the ice challenge, even with its markers turned off.
                        bool free=true;
                        foreach(var site in course.Challenges)
                            if(Abs(t*course.Length-site.Start)<16 || Abs(t*course.Length-site.End)<16) free=false;
                        if(free) CrystalShelf(f.Pos+axis*(x-2),axis,f.Forward,8+3*Sin(i*1.6f));
                    }
                    // Anchor each icicle on the actual swept edge, never in an open skylight.
                    if(lastRoof && i%3!=1)
                    {
                        int seam=j-k*5;
                        for(int n=0;n<4;n++)
                        {
                            var p=Vector3.Lerp(prior[seam],inside[seam],R(.06f,.18f)+n*.19f)+Up*.52f;
                            float drop=Min(p.y-14,R(3,10));
                            g.Tube(p,p-Up*drop+axis*.39f,R(.6f,1.7f),0,n==0?vein:cliff,5,false);
                        }
                    }
                }

                bool roof=i<steps && Abs(t-first)>.005f && Abs(t-second)>.005f;
                for(int j=0;j<count-1;j++)
                {
                    bool centre=j>=4 && j<10;
                    if(i==0 || i==steps || centre && roof!=lastRoof)
                        g.Quad(inside[j],inside[j+1],outside[j+1],outside[j],Fade(cliff,R(.62f,1.14f)));
                    if(i==0 || centre && !lastRoof) continue;
                    int edge=Min(j,count-2-j);
                    var hue=edge switch
                    {
                        0=>Ink(0x1589af), 1=>Ink(0x34dacf), 2=>blueIce,
                        3=>Ink(0x177ecc), 4=>Ink(0x2aa1dc), _=>blueIce
                    };
                    hue.a=Glacier;
                    var a=prior[j]; var b=inside[j]; var c=inside[j+1]; var d=prior[j+1];
                    g.Tri(a,b,c,Fade(hue,R(.69f,1.28f)));
                    g.Tri(c,d,a,Fade(hue,R(.74f,1.17f)));
                    g.Quad(shell[j],shell[j+1],outside[j+1],outside[j],Fade(centre?grass:cliff,R(.63f,1.04f)));
                    if(edge>=2 && R()<.24f)
                    {
                        // Keep branching fissures coplanar with each facet, just above its surface.
                        var offset=Vector3.Cross(b-a,c-a).normalized*.055f;
                        if(Vector3.Dot(offset,f.Pos-a)<0) offset=-offset;
                        var fork=Vector3.Lerp(a,c,R(.29f,.67f))+offset;
                        var chip=Vector3.Lerp(fork,b+offset,R(.24f,.55f));
                        var width=(b-a).normalized*R(.1f,.26f);
                        g.Tri(a+offset,fork-width,fork+width,vein);
                        g.Tri(fork-width,fork+width,c+offset,vein);
                        g.Tri(fork,chip,chip+(c-a)*.022f,mint);
                        g.Tri(chip,chip+(c-a)*.022f,Vector3.Lerp(b,c,.37f)+offset,vein);
                    }
                }
                if(i>0 && !lastRoof)
                {
                    g.Quad(inside[4],outside[4],shell[4],prior[4],rock);
                    g.Quad(inside[10],outside[10],shell[10],prior[10],rock);
                }
                (prior,inside)=(inside,prior);
                (shell,outside)=(outside,shell);
                lastRoof=roof;
                if(i%17==0 && i>0) Flush("Blue ice vault "+i);
            }
        }

        /// <summary>Modular field laboratory on pilings, with a radome and a lit, enclosed service gallery.</summary>
        void WinterLab(Vector3 point,Quaternion orientation)
        {
            g.At(point,orientation);
            LaunchPier();
            for(int z=-24;z<=24;z+=8)
                for(int k=-1;k<=1;k+=2)
                {
                    var p=V(k*10,0,z);
                    g.Tube(p-Up*3,p+Up*5,1.64f,1.44f,ink,8,false);
                    g.Tube(p+Up*2,p+Up*2.68f,1.7f,1.66f,amber,8,false);
                    if(z<24) g.Beam(p+Up,p+V(0,5,8),.65f,.65f,signal);
                }
            g.Box(Up*5,V(28,1.6f,60),slate);
            g.Box(Up*6,V(28,.54f,60),grass);
            g.Box(Up*9,V(7,5.6f,54),marine);
            for(int j=-1;j<=1;j++)
            {
                var p=V(0,10,j*19);
                g.Box(p,V(21,7.6f,14.4f),j==0?signal:cream);
                g.Box(p+Up,V(21.6f,2.7f,14.8f),ink);
                g.Box(p+Up*4,V(22,.79f,15),grass);
                for(int k=-1;k<=1;k+=2)
                {
                    for(int m=-2;m<=2;m++)
                        g.Box(p+V(k*10.85f,.83f,m*2.6f),V(.14f,1.65f,1.94f),m==j?glass:gold);
                    g.Box(p+V(k*13,5,0),V(.16f,.22f,19),aqua);
                    g.Beam(p+V(k*13,-4,0),p+V(k*13,5,0),.23f,.23f,marine);
                }
            }
            g.Tube(Up*14,Up*17,7.48f,6.76f,marine,15);
            g.Oval(Up*19,V(7,7,7),grass,14,7);
            var mast=V(0,14,19);
            g.Tube(mast,mast+Up*23,1.14f,.27f,scarlet,6);
            g.Oval(mast+Up*23,Vector3.one*.63f,barrel,6,4);
            for(int i=0;i<3;i++)
            {
                var p=mast+Up*(9+i*4);
                g.Beam(p-Right*3,p+Right*3,.4f,.5f,cream);
                g.Tube(p-Right*3,p-Right*3+Up*2,.19f,.19f,slate,5);
            }
        }

        /// <summary>Split hemispherical dome with an open shutter, twin rails and an elevated optical tube.</summary>
        void SkyEye(Vector3 point,Quaternion rotation)
        {
            g.At(point,rotation);
            g.Tube(-Up*3,Up*5,26,22,cliff,11);
            g.Tube(Up*5,Up*9,22,21,grass,11);
            g.Tube(Up*9,Up*17,18,16,signal,24);
            g.Tube(Up*17,Up*25,16,17,marine,24);
            g.Tube(Up*25,Up*27,19,19,cream,24);
            g.Tube(Up*27,Up*28,19.2f,19.2f,mint,24);
            g.Tube(Up*28,Up*30,19,18,slate,24);
            for(int i=0;i<24;i++)
            {
                var normal=Compass(i*Tau/24);
                var right=Vector3.Cross(Up,normal);
                g.Beam(Up*21+normal*16.8f-right*1.63f,Up*21+normal*16.8f+right*1.63f,1,3,i%4==0?glass:gold);
            }
            var hub=Up*30;
            Vector3 Dome(int j,int a,int k)
            {
                float phase=j*PI/21, angle=a*PI/16;
                return hub+V(k*Sin(phase),Cos(phase)*Sin(angle),Cos(phase)*Cos(angle))*18;
            }
            for(int k=-1;k<=1;k+=2)
                for(int a=0;a<16;a++)
                {
                    for(int j=2;j<10;j++)
                        g.Quad(Dome(j,a,k),Dome(j+1,a,k),Dome(j+1,a+1,k),Dome(j,a+1,k),j%3==0?rock:grass);
                    g.Tri(Dome(10,a,k),Dome(10,a+1,k),hub+Right*(18*k),rock);
                    g.Beam(Dome(2,a,k),Dome(2,a+1,k),1.1f,1.2f,marine);
                }
            var aim=V(0,.61f,.79f).normalized;
            g.Tube(hub,hub+aim*25,4.4f,4.1f,slate,16);
            g.Tube(hub+aim*15,hub+aim*22,4.71f,4.5f,cream,16);
            g.Tube(hub+aim*23,hub+aim*24,4.43f,4.43f,aqua,16);
            g.Tube(hub+aim*25,hub+aim*25.3f,3.6f,3.43f,glass,16);
        }

        /// <summary>Survey icebreaker with a raked bow, forward bridge, rescue launches and a stern A-frame.</summary>
        void Icebreaker(Vector3 point,Quaternion rotation)
        {
            g.At(point,rotation*Quaternion.Euler(0,180,0));
            SurveyDeck();
            float[] keel={-33,-25,-9,10,21,28,32,36};
            float[] beam={6,9,9,9,7.8f,5.6f,3,.16f};
            Vector3 Hull(int i,int j,int side)
            {
                float top=7+Max(0,i-3)*1.21f;
                float y=j switch {0=>-3,1=>1,2=>top-.82f,_=>top};
                float step=(top-y)/top;
                return V(beam[i]*side*(1-step*.15f),y,keel[i]-Max(0,i-3)*1.6f*step);
            }
            for(int i=0;i<keel.Length-1;i++)
            {
                for(int k=-1;k<=1;k+=2)
                    for(int j=0;j<3;j++)
                        g.Quad(Hull(i,j,k),Hull(i+1,j,k),Hull(i+1,j+1,k),Hull(i,j+1,k),
                               j==0?ink:j==1?signal:cream);
                g.Quad(Hull(i,3,1),Hull(i+1,3,1),Hull(i+1,3,-1),Hull(i,3,-1),slate);
            }
            foreach(int i in new[]{0,keel.Length-1})
                g.Quad(Hull(i,0,1),Hull(i,3,1),Hull(i,3,-1),Hull(i,0,-1),signal);

            g.Box(V(0,10.8f,4),V(13,8,24),cream);
            g.Box(V(0,15.1f,4),V(14,1,26),slate);
            g.Box(V(0,17,8),V(12,3,12),cream);
            g.Box(V(0,18.8f,8),V(19,.66f,14),signal);
            g.Box(V(0,20.6f,8),V(17,3.1f,12),glass);
            g.Box(V(0,22.4f,8),V(19,.69f,14),cream);
            for(int j=-3;j<=3;j++)
            {
                g.Box(V(j*2.35f,20.58f,14),V(1.81f,1.91f,.12f),j%3==0?gold:ink);
                g.Box(V(j*2.03f,13,16),V(1.23f,.96f,.16f),marine);
            }
            for(int k=-1;k<=1;k+=2)
            {
                for(int j=-1;j<=4;j++)
                {
                    g.Box(V(k*6.52f,10,j*3.2f),V(.12f,1.31f,1.51f),j%3==0?gold:marine);
                    g.Box(V(k*6.52f,13,j*3.2f),V(.12f,1.31f,1.51f),j%3==1?ink:gold);
                }
                var pipe=V(k*3.4f,15,-4);
                g.Tube(pipe,pipe+V(0,6,-2),1.72f,1.66f,signal,9);
                g.Tube(pipe+V(0,6,-2),pipe+V(0,7.6f,-2.5f),1.7f,1.82f,slate,9);
                g.Oval(V(k*7.63f,10,-6),V(1.48f,1.38f,4),signal,9,4);
                g.Oval(V(k*7.63f,11,-6),V(1.17f,.66f,2.89f),ink,9,4);
                for(int j=-1;j<=1;j+=2)
                    g.Beam(V(k*7,7,-26+j*5),V(k*6,16,-29),.81f,.91f,signal);
                g.Oval(V(k*8,22.95f,11),Vector3.one*.59f,k==1?mint:barrel,6,4);
            }
            g.Beam(V(-6.3f,16,-29),V(6.3f,16,-29),1,1.3f,signal);
            g.Box(V(0,9,-17),V(11,4,8),Ink(0x2386bb,Corrugated));
            var p=V(0,22,7);
            g.Tube(p,p+Up*12,.89f,.22f,slate,6);
            g.Beam(p+V(-3,9,0),p+V(3,9,0),.45f,.58f,cream);
            g.Oval(p+Up*12,Vector3.one*.45f,barrel,6,4);
            g.Oval(p+V(3,2,3),Vector3.one*1.67f,cream,9,6);
        }
    }
}