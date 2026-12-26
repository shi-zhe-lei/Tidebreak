using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    internal sealed partial class Coast
    {
        readonly Color32 barrel=Ink(0xfc4a26,Glow), salt=Ink(0xfffff6,Glow);
        readonly Color32 darkSea=Ink(0x113145,Alloy),mint=Ink(0x19ffcb,Glow);
        readonly Color32 amber=Ink(0xffac18,Glow);

        /// <summary>Every solid decorative footprint is checked against the whole route, including switchbacks.</summary>
        bool Clear(Vector3 pos,float radius)
        {
            float limit=course.Width+radius+5;
            for(int i=0;i<course.Length;i+=7) if((course.Path[i]-pos).sqrMagnitude<limit*limit) return false;
            return true;
        }

        void Raceway()
        {
            var mid=Vector3.zero;
            foreach(var v in course.Path) mid+=v;
            mid/=course.Length;
            float far=0;
            foreach(var v in course.Path) far=Max(far,(v-mid).magnitude);
            for(int j=0;j<36;j++)
            {
                var world=mid+Compass(j*Tau/36)*(far+R(280,510));
                Ridge(world,R(127,314),R(97,328));
                if(j%6==5) Flush("Outer islands");
            }
            if(id<3) ClassicCoast();
            else LongCoast();
            Landmarks();
            Flush("Crossings");
            CourseFurniture();
        }

        void ClassicCoast()
        {
            for(int i=0;i<course.Length;i+=136)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    float r=R(24,82);
                    var farStack=course.Frame(i+R(-42,42),k*(r+R(71,195))).Pos;
                    if(Clear(farStack,r*1.21f))
                    {
                        if(id==1 && i%3==0) City(farStack,r);
                        else Island(farStack,r,r*R(.46f,1.36f),11,false,R(.29f,.66f));
                    }
                    if(R()<.20f) continue;
                    int role=(i/136+(k>0?0:4))%10;
                    float radius=role==6?26:R(11,29);
                    var side=course.Frame(i+R(27,91),k*(course.Width+radius*1.2f+R(6,28))).Pos;
                    if(!Clear(side,radius*1.19f)) continue;
                    float h=radius*R(.34f,1.23f);
                    if(role<=1)
                    {
                        Turbine(side,R(.66f,1.23f),R(-40,40));
                        if(role==0) Birds(side+Up*13,1.1f,4);
                    }
                    else if(role==2) Yacht(side,1.3f,R(-90,90),id==2?0x4cfac9:0xff4125);
                    else
                    {
                        if(role==6||role==3) h*=.53f;
                        Island(side,radius,h,14,role!=3,.58f);
                        if(role==3) Lighthouse(side+Up*(h-.55f),R(.78f,1.2f));
                        if(role==6) Village(side+Up*(h-.56f),1.2f,4);
                    }
                }
                if(i%408==0) Flush("Coast "+i);
            }
            for(int j=0;j<course.Spec.Bridges.Length;j++)
            {
                var p=course.Frame(course.Spec.Bridges[j]*course.Length);
                g.At(p.Pos,p.Rotation);
                Bridge(course.Width,j);
            }
            Flush("Bridges");
        }

        void CourseFurniture()
        {
            g.Passage=true;
            for(int i=0;i<course.Lines.Length;i++)
            {
                var line=course.Lines[i];
                if(story && line.Kind!=Feature.Gate) continue;
                var f=course.Frame(line.S,line.X);
                g.At(f.Pos,f.Rotation);
                if(line.Kind==Feature.Boom) Barrier(line.Radius);
                else if(line.Kind==Feature.Ramp) Ramp(line.Radius);
                else Gate(line.Kind==Feature.Air);
                if(i%4==3) Flush("Timing buoys "+i);
            }
            Flush("Timing buoys");
            g.Passage=false;
            int marks=CeilToInt(course.Length/13f);
            for(int i=0;i<marks;i++)
            {
                float s=i*course.Length/(float)marks;
                var f=course.Frame(s);
                for(int k=-1;k<=1;k+=2)
                {
                    var p=course.Frame(s,k*(course.Width+.37f));
                    var q=course.Frame((i+1)*course.Length/(float)marks,k*(course.Width+.37f));
                    g.Matrix=Matrix4x4.identity;
                    g.Beam(p.Pos+Up*.46f,q.Pos+Up*.46f,.185f,.215f,i%2==0?cream:scarlet);
                    g.Beam(p.Pos+Up*.63f,q.Pos+Up*.63f,.08f,.065f,id==2?aqua:salt);
                    g.At(p.Pos,p.Rotation);
                    g.Tube(Up*-.78f,Up*.93f,.56f,.37f,darkSea,7);
                    g.Tube(Up*.89f,Up*1.2f,.39f,.31f,i%2==0?barrel:salt,7);
                    if(i%5==0)
                    {
                        g.Beam(Up*.99f,Up*4.75f,.096f,.096f,slate);
                        g.Quad(V(0,2.01f,0),V(k*.87f,2.26f,.11f),V(k*1.33f,4.79f,.23f),V(0,4.75f,0),i%10==0?barrel:darkSea);
                        g.Beam(Up*4.8f,V(k*1.33f,4.84f,.23f),.09f,.11f,gold);
                    }
                    if(i%2==0 && f.Bend*k<-.0043f)
                    {
                        g.Box(V(k*1.65f,2.12f,0),V(3.32f,1.72f,.28f),darkSea);
                        for(int u=0;u<2;u++) Chevron(V(k*(1.26f+u*1.25f),2.1f,-.16f),-k,.82f,gold);
                    }
                }
                if(i%22==21) Flush("Buoys "+i);
            }
            if(story)
            {
                var passage=new Story(course);
                for(int i=0;i<=10;i++)
                {
                    for(int k=-1;k<=1;k+=2)
                    {
                        var post=course.Frame(Lerp(passage.Start,passage.End,i*.1f),k*(course.Width-1.15f));
                        g.At(post.Pos,post.Rotation);
                        float height=i==0||i==10?9:5;
                        g.Tube(-Up,Up*height,.14f,.095f,slate,7);
                        g.Tube(-Up,Up*1.53f,.892f,.4f,gold,8);
                        g.Tri(Up*height,Up*(height*.39f),V(3*k,height*.48f,.42f),gold);
                        g.Tri(Up*height,V(3*k,height*.48f,.42f),V(3*k,height*.71f,.42f),cream);
                        g.Arc(Up*(height+.4f),.75f,.22f,.28f,0,Tau,12,gold);
                    }
                }
                Flush("Listening posts");
            }
            var start=course.Frame(0);
            g.At(start.Pos,start.Rotation);
            g.Passage=true;
            FinishBridge();
            g.Passage=false;
            Flush("Arrival");
        }

        void Chevron(Vector3 p,float sign,float scale,Color32 color)
        {
            var a=Right*sign*scale*.82f;
            for(int j=-1;j<=1;j+=2)
                g.Quad(p+a*.45f,p-a*.26f,p-a*.93f+Up*j*scale*.82f,p-a*.25f+Up*j*scale*.82f,color);
        }

        void Gate(bool air)
        {
            var color=air?gold:mint;
            var hub=Up*(air?3.65f:.66f);
            var edge=air?Ink(0xff7623,Glow):Ink(0x00aab7,Glow);
            for(int k=-1;k<=1;k+=2)
            {
                var basePos=Right*k*5.82f;
                g.Tube(basePos-Up*.94f,basePos+Up*1.05f,.84f,.59f,darkSea);
                g.Tube(basePos+Up*.97f,basePos+Up*1.34f,.61f,.56f,color);
                if(air) g.Beam(basePos+Up*1.28f,basePos+Up*3.74f,.54f,.56f,slate);
                for(int i=0;i<3;i++)
                {
                    float a=(i*.34f+.007f)*PI*.5f;
                    float b=(i*.34f+.303f)*PI*.5f;
                    if(k==-1) (a,b)=(PI-b,PI-a);
                    g.Arc(hub,6.18f,.78f,.79f,a,b,10,darkSea);
                    g.Arc(hub,6.24f,.12f,.83f,a,b,10,edge);
                    g.Arc(hub,5.974f,.331f,.85f,a,b,10,color);
                    g.Arc(hub,5.517f,.121f,.88f,a,b,10,salt);
                }
                Chevron(hub+V(k*4.49f,1.25f,0),-k,.84f,color);
            }
            if(air)
            {
                for(int j=0;j<2;j++)
                {
                    float y=1.65f+j*1.28f;
                    g.Beam(V(-1.29f,y,0),V(0,y+.79f,0),.38f,.29f,color);
                    g.Beam(V(1.29f,y,0),V(0,y+.79f,0),.38f,.29f,color);
                }
            }
        }

        void Barrier(float width)
        {
            g.Box(Up*.77f,V(2*width,1.82f,1.06f),slate);
            g.Box(Up*1.32f,V(2*width,1.06f,1.16f),barrel);
            for(int i=-5;i<=4;i++)
                g.Quad(V(i*1.11f,.83f,-.594f),V(i*1.11f+.55f,.83f,-.594f),
                    V(i*1.11f+1.08f,1.79f,-.594f),V(i*1.11f+.53f,1.79f,-.594f),cream);
            for(int k=-1;k<=1;k+=2)
            {
                g.Tube(Right*k*(width-.44f)-Up*.5f,Right*k*(width-.44f)+Up*2.27f,.65f,.37f,scarlet);
                g.Beam(V(k*width,1.97f,0),V(k*width,2.53f,0),.51f,.5f,barrel);
            }
            g.Box(Up*3.86f,V(2.35f,2.35f,.15f),Ink(0xff321d,Glow),Quaternion.Euler(0,0,45));
            g.Box(V(0,4.16f,-.141f),V(.37f,1.14f,.16f),cream);
            g.Box(V(0,3.13f,-.141f),V(.38f,.38f,.16f),cream);
        }

        void Ramp(float width)
        {
            Vector3 P(float x,float z,float dy=0)=>V(x,1.59f+z*.155f+dy,z);
            g.Quad(P(-width,-13),P(-width,0),P(width,0),P(width,-13),slate);
            for(int k=-1;k<=1;k+=2)
            {
                g.Tri(P(k*width,-13),P(k*width,0),P(k*width,0,-2),scarlet);
                g.Beam(P(k*width,-12),P(k*width,0),.36f,.28f,amber);
                for(int j=0;j<3;j++)
                {
                    float z=-3.1f*j;
                    g.Quad(P(0,z,.034f),P(k*4,z-1.9f,.034f),P(k*4,z-3.18f,.034f),P(0,z-1.27f,.034f),gold);
                }
            }
        }


        void City(Vector3 center,float r)
        {
            var old=g.Matrix;
            for(int i=0;i<20;i++)
            {
                float h=R(.4f,1.84f)*r, w=R(6,15);
                var p=center+Compass(i*2.4f)*r*R(.11f,.89f);
                g.At(p,Quaternion.Euler(0,17,0));
                g.Box(Up*(h*.5f-1),V(w,h+3,w),Fade(slate,R(.8f,1.8f)));
                for(int k=0;k<4;k++)
                {
                    var n=Compass(k*PI/2);
                    g.Beam(n*w*.53f+Up*3,n*w*.53f+Up*h,.24f,.24f,k%2==0?gold:barrel);
                    for(int j=2;j<h;j+=5)
                        if(R()>.29f) g.Box(n*w*.501f+Up*j,V(k%2==0?.16f:w*.75f,.6f,k%2==0?w*.75f:.16f),gold);
                }
                g.Tube(Up*h,Up*(h+R(3,12)),.22f,.14f,salt,5);
            }
            g.Matrix=old;
        }

        void Bridge(float half,int number)
        {
            float h=number%2==0?19:15;
            for(int k=-1;k<=1;k+=2)
            {
                float x=k*(half+8);
                g.Box(V(x,1,0),V(7,6,12),slate);
                g.Box(V(x,h*.55f,0),V(5,h,9),cream);
                g.Box(V(x,h-.91f,0),V(6,2,11),scarlet);
                g.Beam(V(x,h-2,0),V(k*(half-5),h,0),1.84f,2.28f,slate);
                g.Beam(V(x,h*.9f,-3.8f),V(x,h+R(18,26),-3.8f),1.6f,1.67f,scarlet);
                for(int j=0;j<12;j++)
                    g.Beam(V(x,h+16,-3.91f),V(x-k*3.67f*j,h+.92f,-3.91f),.121f,.121f,cream);
                g.Box(V(x,h*.47f,-4.7f),V(.75f,h*.71f,.156f),gold);
                for(int n=1;n<=5;n++)
                    g.Beam(V(x,h+17,-3.8f),V(x+k*10*n,h+1,-3.8f),.142f,.146f,cream);
                // Terminate the approaches on pylons where the shoreline bends away from the bridge.
                for(int n=0;n<2;n++)
                {
                    float u=k*(56+n*30);
                    if(!Clear(g.Matrix.MultiplyPoint3x4(Right*u),7)) continue;
                    g.Tube(V(u,-2,0),V(u,h-1,0),4.7f,2.51f,slate,10);
                    g.Box(V(u,h-1.43f,0),V(9,2,9),cream);
                    g.Tube(V(u,.24f,0),V(u,1.54f,0),5,5,scarlet,10,false);
                    if(n==0) continue;
                    g.Box(V(u,h+3,0),V(5.33f,5.73f,9),slate);
                    g.Box(V(u,h+4,0),V(5.56f,1.42f,9.16f),glass);
                    g.Box(V(u,h+6,0),V(6.1f,.66f,9.53f),cream);
                    g.Box(V(u,h+6.8f,0),V(.54f,.88f,.52f),barrel);
                }
            }
            g.Box(Up*h,V(180,1.42f,8),slate);
            g.Box(Up*(h+.91f),V(180,.58f,8.34f),cream);
            g.Box(V(0,h-.45f,-4.03f),V(180,.25f,.15f),barrel);
            for(int i=-4;i<=4;i++) g.Box(V(i*4,h-.84f,0),V(.49f,.3f,6.8f),aqua);
        }

        void FinishBridge()
        {
            float w=course.Width+1.53f;
            for(int k=-1;k<=1;k+=2)
            {
                g.Tube(V(w*k,-2,0),V(w*k,14,0),2.03f,1.12f,darkSea,8);
                g.Box(V(w*k,7,0),V(1.82f,15,2.15f),cream);
                g.Box(V(w*k,14,0),V(2.55f,3.75f,2.58f),scarlet);
                g.Box(V((w-1.19f)*k,7,-1.04f),V(.21f,12,.56f),mint);
            }
            g.Box(Up*13.16f,V(2*w,2.58f,1.66f),darkSea);
            for(int i=-22;i<22;i++) for(int j=0;j<3;j++)
                g.Box(V((i+.5f)*w/22,12.47f+j*.716f,-.887f),V(w/22,.716f,.152f),(i+j)%2==0?salt:slate);
            g.Box(Up*11.82f,V(2*w,.21f,1.88f),mint);
        }
    }
}
