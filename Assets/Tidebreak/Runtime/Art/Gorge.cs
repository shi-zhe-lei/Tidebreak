using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    internal sealed partial class Coast
    {
        Material mistMaterial;
        readonly Color32 cedar=Ink(0x723b29),tile=Ink(0x133f43,Coat);
        readonly Color32 jade=Ink(0x00c1aa,Cascade),spray=Ink(0x81decf,Cascade);

        /// <summary>The canyon in miniature, keeping the foreground open around the livery preview.</summary>
        void JadeShowcase()
        {
            for(int j=0;j<11;j++) Karst(V(-319+j*64,0,R(228,365)),R(34,65),R(38,121),false);
            Fall(V(45,0,155),Quaternion.Euler(0,18,0),.86f,true);
            Fall(V(-55,0,146),Quaternion.Euler(0,-34,0),1.04f);
            Karst(V(84,0,77),24,42,true);
            Karst(V(-1,0,148),17,15,true);
            TeaHouse(V(-1,14,148),.86f);
            Ropeway(V(10,0,185),Q,.7f);
            Mill(V(17,0,88),Quaternion.Euler(0,31,0),.98f);
            FernBank(V(66,0,79),Quaternion.Euler(0,31,0),1.123f);
            Birds(V(8,9,59),.87f,6);
        }

        /// <summary>A bamboo irrigation wheel lifts water into a wooden sluice beside a covered landing.</summary>
        void Mill(Vector3 point,Quaternion turn,float scale)
        {
            g.At(point,turn,scale);
            var hub=V(-9,10,-7);
            var drum=new Geo();
            var bamboo=Ink(0xf0b15c);
            var timber=Ink(0x963e22);
            for(int k=-1;k<=1;k+=2)
            {
                var p=Fwd*k*1.85f;
                drum.Arc(p,10.3f,.46f,.46f,0,Tau,32,timber);
                drum.Arc(p,9.4f,.22f,.35f,0,Tau,32,bamboo);
                drum.Arc(p,2.75f,.34f,.48f,0,Tau,16,timber);
                var post=hub+Fwd*k*3.16f;
                for(int j=-1;j<=1;j+=2)
                {
                    g.Beam(post+V(j*5,-12,0),post+Up*.5f,1.15f,.98f,cedar);
                    g.Tube(post+V(j*5,-13,0),post+V(j*5,-7,0),1.75f,1.42f,cliff,6);
                }
                g.Box(post,V(4,1.69f,1.53f),timber);
                g.Tube(post-Fwd,post+Fwd,1.27f,1.27f,bamboo,12);
                for(int i=0;i<16;i++)
                {
                    float theta=i*Tau/16;
                    var d=V(Cos(theta),Sin(theta),0);
                    var t=V(-d.y,d.x,0);
                    drum.Beam(p+.63f*d,p+10.41f*d,.37f,.37f,bamboo);
                    drum.Beam(p+d*2.62f,p+d*9.06f+t*k*3.78f,.18f,.23f,cedar);
                    if(k<0) continue;
                    var edge=d*10.16f;
                    drum.Box(edge,V(1.78f,.24f,4.79f),timber,Quaternion.Euler(0,0,theta*Rad2Deg+17));
                    drum.Tube(edge-p*1.31f,edge+p*1.31f+t*.67f,.54f,.54f,bamboo,7,false);
                    drum.Tube(edge-p*1.31f,edge-p*1.29f,.43f,.43f,ink,7);
                }
            }
            drum.Tube(-Fwd*4.5f,Fwd*4.5f,.95f,.95f,timber,14);
            var wheel=Moving(drum,"Bamboo water wheel",point+turn*hub*scale,turn,scale);
            motion.Add(t=>wheel.rotation=turn*Quaternion.Euler(0,0,19*t));
            g.Box(V(11,2.38f,-7),V(16,1.1f,15),cedar);
            for(int i=0;i<=4;i++)
            {
                float x=4+i*3.5f;
                var post=V(x,0,-13);
                g.Tube(post-Up*3,post+Up*8,.36f,.31f,timber,7);
                g.Tube(post+Up*2,post+Up*3,.54f,.54f,bamboo,7);
                g.Oval(post+Up*6.77f,V(.64f,.88f,.64f),barrel,7,4);
                g.Box(post+Up*6,V(.22f,.69f,.22f),gold);
                g.Beam(post+Up*7,post+V(i==4?-1:1,8,-2),.39f,.39f,cedar);
                g.Box(V(x,2.37f,-3),V(.64f,11.61f,.64f),timber);
            }
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(V(11,9.4f,-8+k*3.41f),V(20,.58f,7.94f),tile,Quaternion.Euler(k*19,0,0));
                g.Box(V(11,8.22f,-8+k*7),V(20,.41f,.55f),timber);
                g.Beam(V(4,4.3f,-8+k*5),V(18,4.3f,-8+k*5),.22f,.23f,bamboo);
            }
            g.Box(V(11,10.81f,-8),V(21,.72f,.61f),tile);
            for(int i=0;i<12;i++)
                g.Box(V(11,2.98f+.45f*i,-.4f+i*.91f),V(6,.49f,.96f),cedar);
            g.Oval(V(5,2,12),V(25,9,12),cliff,11,5);
            g.Oval(V(5,9,12),V(23,3,10),grass,11,5);
            g.Tube(V(-14,0,12),V(-15,22,12),10,8,rock,9);
            g.Oval(V(-15,22,12),V(9,2,9),grass,8,4);
            CloudPine(V(-17,23,13),1.11f);
            for(int i=-2;i<=2;i++)
            {
                var p=V(-15+i*3.8f,0,4+1.5f*Cos(i));
                g.Tube(p-Up*2,p+Up*(5+i*.9f),4.3f,2.9f,cliff,7);
                g.Oval(p+Up*(5+i*.9f),V(3.6f,1.1f,3.2f),Fade(grass,.79f),7,3);
            }
            for(int k=-1;k<=1;k+=2)
                g.Box(V(-14+k*2,22,1),V(.59f,2,17),cedar);
            g.Box(V(-14,21.73f,1),V(4,.31f,17),jade);
            g.Quad(V(-16,21.81f,-7.52f),V(-12,21.81f,-7.52f),V(-13,15,-7.92f),V(-15,15,-7.92f),spray);
            TeaHouse(point+turn*V(9,10.7f,12)*scale,.91f*scale);
        }

        /// <summary>Contour terraces recede up a looping stone bank. Each row has a flooded ledge and a rice berm.</summary>
        void RiceSteps(Vector3 point,Quaternion turn,float scale)
        {
            g.At(point,turn,scale);
            const int sides=23;
            var water=Ink(0x54c1a5,Coat);
            Vector3 Ring(float j,int i,float y)
            {
                float a=Tau*i/sides;
                var d=Compass(a);
                float r=(39-j*4.55f)*(1+.062f*Sin(a*3+j*.27f)+.047f*Cos(a*6));
                return V(d.x*r,y,d.z*r*.79f+j*.73f);
            }
            for(int j=0;j<6;j++)
            {
                float h=2.3f+j*3.6f;
                for(int i=0;i<sides;i++)
                {
                    var a=Ring(j,i,h);var b=Ring(j,i+1,h);
                    var c=Ring(j+.27f,i+1,h);var d=Ring(j+.27f,i,h);
                    var rice=Ink(j%3==2?0xe7bb39:j%3==0?0x8eca35:0x499842);
                    g.Quad(a-Up*5,b-Up*5,b-Up*.65f,a-Up*.65f,Fade(rock,.72f+.18f*Sin(i*7)));
                    g.Quad(a,b,c,d,rice);
                    g.Quad(a,b,b-Up*.65f,a-Up*.65f,Fade(rice,.73f));
                    if(j<5)
                        g.Quad(d,c,Ring(j+1,i+1,h),Ring(j+1,i,h),j%2==0?water:Fade(rice,.82f));
                    else g.Tri(d,c,Up*h,grass);
                }
            }
            for(int k=-1;k<=1;k+=2)
            {
                var p=V(k*11,19,3);
                CloudPine(p,1.28f);
                CloudPine(p+V(k*5,-4,-3),.88f);
            }
            TeaHouse(point+turn*V(0,20,4)*scale,1.04f*scale);
        }

        /// <summary>Windswept cliff pine with a bent trunk and layered, asymmetrical needle pads.</summary>
        void CloudPine(Vector3 foot,float scale)
        {
            var p=foot+V(.82f,4.23f,0)*scale;
            var tip=p+V(-1.5f,4.8f,.75f)*scale;
            g.Tube(foot-Up*scale,p,.56f*scale,.33f*scale,cedar,5,false);
            g.Tube(p,tip,.34f*scale,.16f*scale,cedar,5,false);
            for(int i=0;i<4;i++)
            {
                var stem=Vector3.Lerp(p,tip,i/3f);
                var dir=Compass(i*2.34f+foot.x);
                var top=stem+(dir*(3-i*.9f)+Up)*scale;
                g.Tube(stem,top,.24f*scale,.12f*scale,cedar,4,false);
                g.Oval(top,V(3.2f,1.33f,2.6f)*scale,Ink(i==3?0x83af31:i==1?0x24682b:0x164e35),6,3);
            }
        }

        void RiverGorge()
        {
            // Long open reaches alternate with short rock galleries and stepped cataracts.
            int[] curtains={144,512,1_212,1_452,2_212,2_961,3_295,4_108,4_567,4_830,5_406,6_420,6_671,7_328,7_651,8_061,8_685};
            for(int i=0;i<curtains.Length;i++)
            {
                int k=i%3==0?1:-1;
                float size=i%4==1?1.19f:i%4==3?.68f:1;
                var f=course.Frame(curtains[i],k*(31+29*size));
                if(!Berth(f,27*size,43*size)) f=course.Frame(curtains[i],k*(45+31*size));
                if(!Berth(f,27*size,43*size)) continue;
                Fall(f.Pos,Quaternion.LookRotation(f.Right*k),size,i%4==0 || i==9 || i==15);
                footprints.Add((f.Pos,46*size));
                Flush("Cascade "+i);
            }
            foreach(int s in new[]{779,1_879,3_577,5_894,7_946,8_407})
            {
                StoneArch(s);
                Flush("Karst arch "+s);
            }
            // Place the villages before the smaller islands so their boat landings remain open.
            foreach(var (s,k,scale) in new[]{(116,-1,1.16f),(2_493,1,.89f),(4_426,-1,1.08f),(7_091,1,1f)})
            {
                var f=course.Frame(s,k*(27+35*scale));
                if(!Reserve(f.Pos,35*scale)) continue;
                Mill(f.Pos,Quaternion.LookRotation(f.Right*k),scale);
                Flush("Irrigation mill "+s);
            }
            foreach(var (s,k) in new[]{(375,1),(1_594,1),(2_613,-1),(3_809,1),(5_176,-1),(6_185,1),(7_520,-1),(8_235,1)})
            {
                var f=course.Frame(s,k*77);
                if(!Reserve(f.Pos,47)) continue;
                RiceSteps(f.Pos,Quaternion.LookRotation(f.Right*k),1);
                Flush("Rice terraces "+s);
            }
            for(int i=0;i<course.Length;i+=73)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    float r=R(13,34);
                    bool terrace=(i/73+(k==1?2:0))%11==0;
                    float h=terrace?R(8,20):R(24,86);
                    var p=course.Frame(i,k*(r*1.13f+R(24,46))).Pos;
                    if(!Reserve(p,1.15f*r)) continue;
                    Karst(p,r,h,true);
                    var channel=course.Frame(i);
                    var shore=channel.Right*-k;
                    FernBank(p+shore*r*.872f,Quaternion.LookRotation(-shore),Min(1.41f,r*.046f));
                    if(terrace) TeaHouse(p+Up*(h-.78f),r*.056f);
                    if(i%657==0 && k==-1) Birds(p+Up*18,1,5);
                }
                if(i%365==0) Flush("Rainforest "+i);
            }
            for(int i=0;i<course.Length;i+=96)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    var p=course.Frame(i+R(0,50),k*R(118,244)).Pos;
                    float r=R(30,75);
                    if(Reserve(p,r*1.1f)) Karst(p,r,R(61,186),false);
                }
                if(i%576==0) Flush("Limestone peaks "+i);
            }
        }

        /// <summary>Stratified limestone with an undercut base, vertical seams and clustered canopies.</summary>
        void Karst(Vector3 point,float r,float h,bool close)
        {
            g.At(point,Quaternion.Euler(0,R(0,360),0));
            int n=close?11:8;
            var previous=new Vector3[n];
            var ring=new Vector3[n];
            float[] levels={-3,.67f,h*.19f,h*.56f,h*.81f,h*.92f,h*.982f,h};
            float[] radii={.9f,.78f,.96f,.85f,.72f,.73f,.58f,.47f};
            var color=new[]{cliff,rock,cliff,cliff,rock,cliff,grass,grass};
            float skew=R(-.18f,.18f);
            for(int i=0;i<levels.Length;i++)
            {
                for(int j=0;j<n;j++)
                {
                    float a=j*Tau/n;
                    float edge=r*radii[i]*(1+.076f*Sin(a*3)+R(-.06f,.06f));
                    ring[j]=Compass(a)*edge+V(skew*i*r*.11f,levels[i]+(i>1&&i<7?h*R(-.045f,.045f):0),0);
                }
                for(int j=0;j<n;j++)
                {
                    int t=(j+1)%n;
                    if(i>0) g.Quad(previous[j],previous[t],ring[t],ring[j],Fade(color[i],R(.73f,1.05f)));
                    if(i==7) g.Tri(ring[j],ring[t],Up*h,grass);
                    if(i==5 && (j%2==0 || j==3))
                    {
                        var p=ring[j];
                        var ledge=Fade(grass,R(.58f,.88f));
                        // Grow moss down the actual rock face. A flat hanging triangle here can
                        // project into the sky and look detached when seen across the valley.
                        float drop=R(.06f,.29f);
                        var outward=Compass((j+.5f)*Tau/n)*r*.013f;
                        var foot=Vector3.Lerp(previous[j],previous[t],.34f);
                        var tip=Vector3.Lerp(Vector3.Lerp(p,ring[t],.34f),foot,drop*3.2f);
                        g.Tri(p+outward,ring[t]+outward,tip+outward,ledge);
                    }
                }
                (previous,ring)=(ring,previous);
            }
            if(!close)
            {
                if(h<117) CloudPine(Up*h,Min(2.5f,r*.04f));
                return;
            }
            for(int i=0;i<8;i++)
            {
                var dir=Compass(Tau*i/8);
                float width=R(.075f,.19f)*r;
                var p=dir*r*.88f;
                g.Tube(p-Up*3,p+Up*h*R(.19f,.57f)-dir*r*.17f,width*1.38f,width*.42f,Fade(rock,R(.64f,1.1f)),5);
                g.Oval(p+Up*.9f,V(width,width*.63f,width),Fade(grass,R(.47f,.84f)),6,3);
                var top=dir*r*.48f+Up*(h-.42f);
                g.Oval(top,V(width*1.47f,width*1.16f,width*1.4f),Fade(grass,R(.55f,1.12f)),6,3);
                if(i==0 && h>=24) CloudPine(top,Min(1.41f,r*.044f));
                if(i==3 || i==6) Palm(top,Min(r*.49f,10));
            }
        }

        /// <summary>A lip, accelerating sheets of water, foaming plunge pool and a curtain of overhanging vines.</summary>
        void Fall(Vector3 point,Quaternion turn,float scale,bool upper=false)
        {
            WaterMist(point,turn,scale);
            g.At(point,turn,scale);
            g.Box(V(0,24,9),V(54,54,25),cliff);
            if(upper)
            {
                // A narrow headfall fans out onto the shelf above the main curtain.
                g.Tube(V(0,50,14),V(-3,90,14),17,12,cliff,11);
                for(int k=-1;k<=1;k+=2)
                {
                    var p=V(14*k,92+8*k,12);
                    g.Tube(V(19*k,48,13),p,10,8,rock,7);
                    g.Oval(p,V(9,3,8),grass,9,4);
                    CloudPine(p+Up*2,1.37f);
                    g.Oval(V(13*k,52,4),V(8,2.5f,6),grass,8,4);
                }
                for(int i=-3;i<=3;i++)
                {
                    var a=V(i*2.45f-2,90.3f,9);
                    var b=V(i*2.56f-2,90.4f,.5f);
                    var c=V(i*2.47f-2,85,-4.9f+Sin(i*2));
                    var d=V(i*3.1f,51,-7.4f+Sin(i*2));
                    var w=Right*1.31f;
                    g.Quad(a-w,a+w,b+w,b-w,jade);
                    g.Quad(b-w,b+w,c+w,c-w,spray);
                    g.Quad(c-w,c+w,d+w*1.32f,d-w*1.32f,i%3==1?jade:spray);
                    g.Oval(d+Up*1.8f,V(3.4f,1.64f,3.1f),spray,7,4);
                }
            }
            for(int j=-4;j<=4;j++)
            {
                bool outer=Abs(j)>2;
                float h=outer?R(48,72):R(44,49);
                var foot=V(j*7.5f,-4,outer?-5:1);
                g.Tube(foot,foot+V(R(-3,3),h+3,2),outer?10:6,outer?8:5,Fade(rock,R(.55f,.93f)),7);
                var lip=V(j*7.5f,h-1,outer?-3:1);
                g.Oval(lip,V(9,4,8),Fade(grass,R(.62f,1)),7,4);
                if(outer)
                {
                    if(j==3 || j==-4) CloudPine(lip,1.64f);
                    else Palm(lip,10);
                    for(int pad=0;pad<3;pad++)
                    {
                        var ledge=V(j*7.5f,h*(.33f+pad*.22f),-10);
                        g.Oval(ledge,V(5.68f,1.54f,5),Fade(grass,.54f+.18f*pad),7,3);
                        for(int n=-2;n<=2;n++)
                        {
                            var a=ledge+V(n*1.66f,.6f,-3.8f);
                            g.Tri(a-Right*.6f,a+Right*.65f,a+V(.75f,-4-2*Sin(n+j),-1),Ink(0x438534));
                        }
                    }
                    for(int i=0;i<5;i++)
                    {
                        var line=lip+V(i*2-4,0,-7);
                        g.Beam(line,line+V(.52f*Sin(i),-R(4,23),-.73f),.23f,.36f,Ink(0x3b7934));
                    }
                    g.Oval(foot+V(0,4,-7),V(8,8,6),cliff,7,4);
                }
            }
            for(int i=-4;i<=4;i++)
            {
                float x=i*4.2f;
                float reach=R(-.51f,.55f);
                float peak=51.7f+R(-.42f,.27f);
                float width=R(2.03f,2.29f);
                var c=i%3==0?spray:jade;
                var a=V(x,peak,6);
                var b=V(x,peak+.23f,-5);
                var d=V(x,peak-1.6f,-8.4f+reach);
                var e=V(x,peak-5.9f,-10.31f+reach);
                var foot=V(x,-.56f,-16.6f+reach*2);
                var u=Right*width;
                g.Quad(a-u,a+u,b+u,b-u,spray);
                g.Quad(b-u,b+u,d+u,d-u,spray);
                g.Quad(d-u,d+u,e+u,e-u,spray);
                g.Quad(foot-u*1.34f,foot+u*1.34f,e+u,e-u,c);
                var tail=foot+V(0,1.02f,R(-6,-2));
                g.Quad(tail-u,tail+u,foot+Up*1.6f+u,foot+Up*1.6f-u,spray);
                for(int j=0;j<4;j++)
                {
                    float r=R(1.26f,3.71f);
                    var p=foot+V(R(-3,3),R(.55f,1.95f),R(-2,1));
                    // Low overlapping fans break the base of the falling sheet without a wall of white blocks.
                    p.y=(p.y-.8f)*.48f;
                    g.Oval(p,V(r*1.19f,r*.38f,r*1.57f),j==0?spray:Ink(0xa8e4df,Cascade),7,4);
                }
            }
            for(int k=-1;k<=1;k+=2)
                FernBank(point+turn*V(k*28*scale,0,-14*scale),turn,.93f*scale);
        }

        /// <summary>Broken limestone ledges and broad-leaf clusters at eye level on the racing line.</summary>
        void FernBank(Vector3 point,Quaternion turn,float scale)
        {
            g.At(point,turn,scale);
            // Three richer clumps share one bank. Keep the smaller waterline stones irregular.
            for(int j=-1;j<=1;j++)
            {
                float h=2.42f+.83f*Sin(j*3.42f+point.z);
                var p=V(j*6.3f,h*.31f,1.66f*Cos(j*2.37f));
                g.Oval(p,V(4.13f,h,3.93f),j%2==0?rock:cliff,7,4);
                var bed=p+Up*h*.71f;
                for(int n=-1;n<=1;n++)
                {
                    var chip=p+V(n*2.34f,-.53f,-3.24f+.68f*Cos(n+point.x));
                    g.Tube(chip-Up*1.31f,chip+Up*(.86f+.65f*Sin(point.z+n)),1.68f,.76f,cliff,5);
                }
                g.Oval(bed,V(3.57f,.78f,3.4f),Ink(0x416f31),7,3);
                for(int n=0;n<2;n++)
                {
                    var basePoint=bed+V((n-.5f)*3,.4f,n==0?-1:1);
                    float start=point.x+j+n;
                    var tip=basePoint+Up*(n==1?3.47f:1.8f);
                    g.Tube(basePoint-Up,tip,.153f,.062f,Ink(0x7e5439),5);
                    for(int u=0;u<8;u++)
                    {
                        float a=start+u*Tau/8;
                        var reach=Compass(a)*(1.76f+.65f*Sin(6.37f*start+u));
                        var stem=tip+reach*.58f+Up*(.68f+.55f*Cos(a*2));
                        var side=Compass(a+PI*.5f)*.422f;
                        var end=tip+reach-Up*(.63f+Sin(a*3));
                        var leaf=Ink(u%3==0?0x84c636:u%3==1?0x238439:0x1c6343);
                        g.Tri(tip,stem-side,stem+side,leaf);
                        g.Tri(stem-side,end,stem+side,Fade(leaf,1.18f));
                    }
                    var bloom=basePoint+V(.56f,.19f,-1.67f);
                    if(n==0)
                    {
                        for(int u=0;u<4;u++)
                        {
                            var a=Compass(u*1.74f);
                            g.Tri(bloom,bloom+a+Up*(1.33f+u*.17f),bloom+Compass(u*1.74f+1.6f)*.64f+Up*.33f,u%2==0?signal:amber);
                        }
                    }
                }
            }
        }

        /// <summary>One small particle batch per pool, animated and rewound by the course clock.</summary>
        void WaterMist(Vector3 point,Quaternion rotation,float scale,bool tower=false)
        {
            mistMaterial??=Material("Mist");
            var m=new Geo();
            for(int i=0;i<64;i++)
            {
                float a=i*2.39996f;
                var source=tower ? V(Sin(a)*5,.25f,Cos(a*3.11f)*5) :
                    V(Sin(a)*16.9f,1.31f,-17+Cos(a*3.11f)*1.8f);
                var seed=new Color32((byte)(i*47%256),(byte)(i*7%256),(byte)(i*137%256),tower?(byte)0:(byte)255);
                m.Quad(source,source,source,source,seed);
            }
            var mesh=m.Finish(tower?"Cooling tower":id==1?"Steam":"Plunge pool mist",false);
            mesh.bounds=tower?new Bounds(V(0,13,-4),V(45,52,49)):new Bounds(V(0,4,-17),V(65,23,31));
            var fog=Attach(root,mesh,mistMaterial).transform;
            fog.SetPositionAndRotation(point,rotation);
            fog.localScale=Vector3.one*scale;
        }

        /// <summary>A traversable rock span. The opening stays above the jump and chase-camera envelope.</summary>
        void StoneArch(float s)
        {
            var f=course.Frame(s);
            for(int k=-1;k<=1;k+=2)
            {
                var p=course.Frame(s,k*49).Pos;
                Karst(p,24,51,true);
                footprints.Add((p,29));
            }
            g.At(f.Pos,f.Rotation);
            for(int j=-5;j<=5;j++)
            {
                float h=28-Abs(j)*1.21f;
                float x=j*7;
                float height=R(15,25);
                g.Tube(V(x,h-.8f,0),V(x,h+height,0),R(6.11f,8.92f),R(8,12),Fade(rock,R(.66f,.98f)),7);
                g.Oval(V(x,h+height-.53f,0),V(12,5,13),Fade(grass,R(.69f,1)),7,4);
                for(int k=-1;k<=1;k+=2)
                {
                    var p=V(x,h+R(2,6),k*6);
                    g.Tube(p,p-Up*R(3,7),1.7f,.13f,cliff,5);
                    if(j%2==0) g.Beam(p,p+V(.23f,-R(4,8),1),.36f,.61f,grass);
                }
            }
        }

        /// <summary>Two curved tiled roofs with raised corners, timber columns and warm lanterns.</summary>
        void TeaHouse(Vector3 pos,float scale)
        {
            g.At(pos,Quaternion.Euler(0,R(0,85),0),scale);
            g.Box(Vector3.zero,V(12,2.24f,12),slate);
            for(int j=0;j<2;j++)
            {
                float w=6.73f-j*1.57f;
                var c=Up*(j*6.4f+5.9f);
                g.Box(c-Up*4.81f,V(1.6f*w,.86f,1.6f*w),cedar);
                g.Box(c-Up*2.43f,V(.91f*w,4.4f,.91f*w),cream);
                for(int k=0;k<4;k++)
                {
                    var rot=Quaternion.Euler(0,k*90,0);
                    var r=rot*Right; var d=rot*Fwd;
                    var corner=c+(r+d)*w+Up*1.46f;
                    var other=c+(-r+d)*w+Up*1.46f;
                    var edge=c+d*w;
                    var shoulder=c+(r+d)*w*.58f+Up*1.65f;
                    var opp=c+(-r+d)*w*.58f+Up*1.65f;
                    g.Tri(corner,edge,shoulder,tile);g.Tri(other,opp,edge,tile);
                    g.Tri(edge,opp,shoulder,tile);g.Tri(opp,shoulder,c+Up*4.22f,tile);
                    g.Beam(corner,edge,.23f,.37f,signal);
                    g.Beam(edge,other,.23f,.37f,signal);
                    var p=c+(d+r)*(.68f*w);
                    g.Tube(p-Up*4.82f,p+Up*1.21f,.28f,.25f,cedar,7);
                    g.Box(c+d*w*.47f-Up*2.71f,V(2.82f,3.66f,.25f),tile,rot);
                    for(int u=-1;u<=1;u++)
                        g.Box(c+d*(w*.47f+.16f)-Up*2.46f+r*.84f*u,V(.61f,1.72f,.13f),amber,rot);
                    g.Beam(corner,shoulder,.31f,.31f,Ink(0x348583));
                    g.Beam(p-Up*3.51f,c+(d-r)*(.68f*w)-Up*3.51f,.15f,.18f,cedar);
                    g.Oval(c+(d+r)*w*.85f,V(.55f,.88f,.55f),amber,7,4);
                }
            }
            g.Tube(Up*16,Up*20,.59f,.06f,amber,7);
        }

        /// <summary>The two suspended cabins meet over the fairway, with a catenary approximated by a parabola.</summary>
        void Ropeway(Vector3 pos,Quaternion rotation,float scale)
        {
            g.At(pos,rotation,scale);
            for(int k=-1;k<=1;k+=2)
            {
                var pier=V(k*81,0,0);
                g.Box(pier+Up*4,V(16,14,23),cliff);
                for(int j=-1;j<=1;j+=2)
                    g.Beam(pier+V(0,8,7*j),pier+V(0,46,2*j),.97f,1.25f,signal);
                g.Box(pier+Up*46,V(6,1,19),tile);
                g.Box(pier+Up*42,V(12,5,17),cedar);
                g.Box(pier+Up*42,V(12.61f,1.86f,17.6f),glass);
                g.Box(pier+Up*45,V(14,1,19),cream);
            }
            Vector3 Wire(float x,int k)=>V(x,34+12*(x*x/(81*81)),k*5);
            for(int k=-1;k<=1;k+=2)
            {
                for(int j=-9;j<9;j++) g.Beam(Wire(j*9,k),Wire(j*9+9,k),.14f,.14f,slate);
                int side=k;
                var m=new Geo();
                m.Beam(Vector3.zero,Up*-2.3f,.24f,.34f,slate);
                m.Box(Up*-2.4f,V(5.88f,.51f,3.8f),cream);
                m.Box(Up*-3.8f,V(5.52f,2.59f,3.4f),glass);
                m.Box(Up*-5.46f,V(5.65f,1.11f,3.62f),k==1?signal:amber);
                for(int n=-1;n<=1;n++) m.Box(V(n*2.64f,-3.7f,0),V(.13f,2.66f,3.6f),cream);
                var car=Moving(m,"Aerial tram",pos,rotation,scale);
                motion.Add(t=>car.position=pos+rotation*Wire(side*74*Sin(.205f*t),side)*scale);
            }
        }

        void Footbridge(RouteFrame frame)
        {
            g.At(frame.Pos,frame.Rotation);
            for(int k=-1;k<=1;k+=2)
            {
                var p=Right*k*46;
                g.Tube(p-Up*3,p+Up*24,14,10,cliff,10);
                g.Oval(p+Up*24,V(11,2,9),grass,7,4);
                for(int j=-1;j<=1;j+=2) g.Box(p+V(0,29,3*j),V(.83f,11,.83f),cedar);
                g.Box(p+Up*33,V(1,1,9.24f),cedar);
            }
            Vector3 Board(float x)=>V(x,20+x*x*.00248f,0);
            for(int j=-16;j<16;j++)
            {
                var a=Board(j*2.875f);var b=Board((j+1)*2.875f);
                g.Beam(a,b,6.3f,.56f,j%2==0?cedar:Ink(0xaf653c));
                for(int k=-1;k<=1;k+=2)
                {
                    var side=V(0,2.8f,k*3);
                    g.Beam(a+side,b+side,.22f,.16f,cedar);
                    g.Beam(a+side,a+Fwd*k*3,.13f,.13f,cedar);
                    if(j%4==0) g.Oval(a+side,V(.55f,.91f,.55f),amber,6,4);
                }
            }
        }
    }
}
