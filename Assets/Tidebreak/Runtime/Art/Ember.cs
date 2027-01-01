using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    internal sealed partial class Coast
    {
        static readonly Color32 Basalt=Ink(0x392f46,Volcanic), Scoria=Ink(0xa35142,Volcanic);
        static readonly Color32 Porcelain=Ink(0xfce4be,Coat), Copper=Ink(0xbc542a,Alloy);
        static readonly Color32 Magma=Ink(0xff4c0b,Lava);

        /// <summary>Frame a rapid outward run, a lava basin and an open return through the collector.</summary>
        void EmberCoast()
        {
            for(int i=0;i<course.Spec.Bridges.Length;i++)
            {
                float fraction=course.Spec.Bridges[i];
                var f=course.Frame(fraction*course.Length);
                bool collector=i==course.Spec.Bridges.Length-1;
                HeatMain(f.Pos,f.Rotation,collector,i);
                for(int k=-1;k<=1;k+=2) footprints.Add((f.Pos+f.Right*(31*k),15));
                Flush(collector?"Sun collector":"Heat main "+i);
            }

            // Keep the major landmarks visible before populating the intervening banks.
            foreach(var (s,k,size) in new[]{(.024f,-1,1f),(.078f,1,.85f),(.328f,1,.93f),
                                          (.695f,-1,1.16f),(.948f,1,1.1f)})
            {
                var f=course.Frame(s*course.Length,k*(28+39*size));
                if(!Reserve(f.Pos,39*size)) continue;
                PowerPlant(f.Pos,Quaternion.LookRotation(f.Right*k),size);
                Flush("Steam exchange");
            }
            foreach(var (s,k,size) in new[]{(.211f,-1,.78f),(.387f,1,.8f),(.429f,-1,1.19f),
                                          (.466f,1,1.35f),(.504f,-1,.84f),(.573f,1,1f),(.629f,-1,.7f)})
            {
                var f=course.Frame(s*course.Length,k*(26+34*size));
                if(!Reserve(f.Pos,34*size)) continue;
                LavaShelf(f.Pos,Quaternion.LookRotation(f.Right*k),size);
                Flush("Lava delta");
            }
            foreach(var (s,k,size) in new[]{(91,1,1f),(1_848,-1,1.24f),(4_384,1,.96f)})
            {
                var f=course.Frame(s,k*(28+25*size));
                if(!Reserve(f.Pos,25*size)) continue;
                DrillJetty(f.Pos,Quaternion.LookRotation(f.Right*k),size);
                Flush("Geothermal jetty");
            }
            // On an outside bank the cone remains in front of the pilot throughout the turn.
            foreach(float s in new[]{.157f,.434f,.558f,.829f})
            {
                var f=course.Frame(s*course.Length);
                int k=f.Bend>0?-1:1;
                float r=s<.2f?106:149;
                for(int j=0;j<4;j++)
                {
                    var p=f.Pos+f.Right*(k*(r+102+73*j));
                    if(!Reserve(p,r)) continue;
                    Caldera(p,r,r*R(.91f,1.42f));
                    Flush("Caldera");
                    break;
                }
            }

            for(int i=0;i<course.Length;i+=54)
            {
                float t=(float)i/course.Length;
                bool narrows=(t>.093f && t<.30f)||(t>.36f && t<.66f);
                for(int k=-1;k<=1;k+=2)
                {
                    if(!narrows && R()<.48f) continue;
                    float r=R(13,26), h=narrows?R(16,57):R(3,13);
                    var f=course.Frame(i+R(0,14),k*(r+R(25,narrows?35:69)));
                    if(!Reserve(f.Pos,r)) continue;
                    BasaltStack(f.Pos,r,h);
                }
                if(i%378==0) Flush("Columnar shore "+i);
            }
            for(int i=0;i<course.Length;i+=119)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    float r=R(36,75);
                    var p=course.Frame(i+R(-20,20),k*R(127,235)).Pos;
                    if(Reserve(p,r)) BasaltStack(p,r,R(23,94));
                }
                if(i%595==0) Flush("Rift skyline "+i);
            }
            Flush("Outcrops");
        }

        void EmberShowcase()
        {
            Caldera(V(-26,0,325),139,112);
            BasaltStack(V(-80,0,146),42,48);
            LavaShelf(V(-42,0,124),Quaternion.Euler(0,-23,0),.87f);
            PowerPlant(V(50,0,124),Quaternion.Euler(0,29,0),.82f);
            HeatMain(V(4,0,200),Q,true,0);
            DrillJetty(V(92,0,181),Quaternion.Euler(0,32,0),1.17f);
            BasaltStack(V(67,0,67),27,14);
            BasaltStack(V(-40,0,62),20,8);
        }

        /// <summary>Stepped columns share hexagonal faces but have individual scales and oxidised caps.</summary>
        void BasaltStack(Vector3 point,float r,float h)
        {
            g.At(point,Quaternion.Euler(0,R(0,360),0));
            g.Tube(-Up*3,Up*(h*.12f),r,.77f*r,Fade(Basalt,1.16f),10);
            for(int i=0;i<14;i++)
            {
                float d=i==0?0:i<=5?.35f:.687f;
                float a=i<=5?Tau*i/5:Tau*i/8;
                float radius=R(.22f,.304f)*r;
                float top=h*(i==0?1:R(.84f,1.41f)*(1-d));
                var p=Compass(a)*(d*r);
                var tip=p+Up*top+Fwd*(.045f*r);
                var c=Blend(Basalt,Scoria,R(.04f,.48f));
                if(r<=27 && top>6 && i%3!=1)
                {
                    RiftColumn(p,tip,radius,c,i);
                    continue;
                }
                if(i>5 && r<=27)
                {
                    var toe=Compass(a+.26f)*(.86f*r);
                    g.Tube(toe-Up,toe+Up*(radius*.66f),radius*.49f,radius*.31f,Fade(c,.74f),5);
                }
                g.Tube(p-Up,tip,radius,.89f*radius,c,6,false);
                g.Tube(tip,tip+Up*Min(.9f,.085f*top),.89f*radius,.76f*radius,Fade(c,1.4f),6);
            }
        }

        /// <summary>Triangulate the crater in radial strips so lava follows the actual folds of the cone.</summary>
        void Caldera(Vector3 position,float r,float h)
        {
            g.At(position,Q);
            const int n=28;
            var ring=new Vector3[n];
            var last=new Vector3[n];
            float[] levels={-3,h*.17f,h*.44f,h*.78f,h,.88f*h};
            float[] radii={1,.67f,.41f,.25f,.162f,.114f};
            for(int j=0;j<levels.Length;j++)
            {
                for(int i=0;i<n;i++)
                    ring[i]=Compass(i*Tau/n)*(r*radii[j]*R(.83f,1))+Up*(levels[j]*R(.94f,1.04f));
                for(int i=0;j>0 && i<n;i++)
                {
                    int next=(i+1)%n;
                    var c=Fade(Blend(Basalt,Scoria,.18f*j),R(.71f,1.09f));
                    g.Tri(last[i],last[next],ring[i],c);
                    g.Tri(ring[i],ring[next],last[next],Fade(c,.82f));
                    if(i%4!=0 || (j<3 && i%8==0)) continue;
                    var offset=Compass(i*Tau/n)*.2f+Up*.46f;
                    var a=last[i]+offset;
                    var b=ring[i]+offset;
                    var d=Vector3.Cross(Up,offset).normalized*r*.008f;
                    g.Quad(a-d,a+d,b+d,b-d,Magma);
                }
                (last,ring)=(ring,last);
            }
            for(int i=0;i<n;i++) g.Tri(last[i],last[(i+1)%n],Up*(h*.89f),amber);
        }

        /// <summary>The lava folds over two lips and fans out into the surf between cooled basalt columns.</summary>
        void LavaShelf(Vector3 position,Quaternion rotation,float scale)
        {
            g.At(position,rotation,scale);
            for(int i=-4;i<=4;i++)
            {
                float x=5.94f*i;
                float h=Abs(i)<2?31:R(36,62);
                var p=V(x,0,R(2,7));
                g.Tube(p-Up*2,p+Up*h,9,7.4f,Fade(Basalt,R(.81f,1.56f)),6);
                if(Abs(i)<2) continue;
                var basePoint=V(x,0,R(-12,-7));
                g.Tube(basePoint-Up,basePoint+Up*R(7,29),5,4.7f,Blend(Basalt,Scoria,R(.23f,.69f)),6);
            }
            g.Box(V(0,14,1),V(26,34,17),Scoria);
            g.Box(V(0,6,-7),V(24,16,10),Basalt);
            // Smaller ledges split the incandescent flow into thin secondary spills.
            for(int k=-1;k<=1;k+=2)
            {
                var p=V(18*k,0,-16);
                float h=k<0?16:9;
                g.Tube(p-Up,p+Up*h,4.74f,4.33f,Basalt,7);
                var a=p+V(0,h+.36f,1);
                var b=p+V(k,h+.15f,-5.13f);
                var c=p+V(k*1.36f,-.55f,-7.73f);
                g.Quad(b-Right*1.69f,b+Right*1.69f,a+Right*1.44f,a-Right*1.44f,Magma);
                g.Quad(c-Right*2.1f,c+Right*2.1f,b+Right*1.69f,b-Right*1.69f,Magma);
                g.Tube(c-Up,c+Up*1.65f,2.48f,1.28f,Scoria,6);
            }
            // A single unfolding V coordinate carries the incandescent seams across both lips.
            WaterMist(position,rotation,scale);
            var shelf=new[]{V(0,31.52f,5),V(0,31.8f,-8.1f),V(0,29,-9.8f),V(0,15,-10.6f),
                            V(0,14.65f,-12.8f),V(0,12.4f,-14.2f),V(0,1.47f,-16),V(0,-.9f,-20)};
            float[] widths={8.6f,9.8f,9.4f,8.8f,10,10.2f,12,15};
            float v=0;
            for(int i=1;i<shelf.Length;i++)
            {
                var a=shelf[i-1]; var b=shelf[i];
                float next=v-Vector3.Distance(a,b)*.054f;
                int index=g.Points.Count;
                g.Vertex(a-Right*widths[i-1],Magma,0,v);
                g.Vertex(a+Right*widths[i-1],Magma,1,v);
                g.Vertex(b+Right*widths[i],Magma,1,next);
                g.Vertex(b-Right*widths[i],Magma,0,next);
                g.QuadIndex(index);
                v=next;
            }
            for(int i=0;i<24;i++)
            {
                float x=R(-14,14);
                var p=V(x,0,R(-21,-15));
                float r=R(.49f,2.21f);
                g.Tube(p-Up,p+Up*r*.77f,r,r*.73f,Abs(x)>9?Basalt:Scoria,6);
            }
        }

        /// <summary>Pair a waisted cooling stack and an insulated heat exchanger on a raised pump wharf.</summary>
        void PowerPlant(Vector3 position,Quaternion rotation,float size)
        {
            g.At(position,rotation,size);
            g.Box(V(0,.8f,0),V(59,5.4f,40),darkSea);
            g.Box(V(0,3.4f,0),V(60,.72f,41),Porcelain);
            for(int j=-7;j<=7;j++)
            {
                g.Box(V(4*j,1,-20.4f),V(.82f,5.7f,1.2f),slate);
                g.Box(V(4*j,2.65f,-21),V(.86f,.74f,.2f),j%2==0?amber:cream);
            }
            // The open base exposes the intake vanes under the concrete shell.
            var p=V(-12,0,4);
            float[] y={7,9,18,28,35,38,40};
            float[] r={12,11.5f,8.2f,6.8f,7.6f,8.2f,8.6f};
            for(int j=0;j<18;j++)
            {
                var a=Compass(Tau*j/18); var b=Compass(Tau*(j+1)/18);
                g.Beam(p+a*13+Up*3,p+b*11.73f+Up*7,.8f,.86f,slate);
                g.Beam(p+b*13+Up*3,p+a*11.73f+Up*7,.8f,.86f,Copper);
            }
            for(int j=1;j<y.Length;j++)
                g.Tube(p+Up*y[j-1],p+Up*y[j],r[j-1],r[j],j==1||j==5?signal:Porcelain,18,false);
            WaterMist(g.Matrix.MultiplyPoint3x4(p+Up*40),rotation,size,true);
            g.Tube(p+Up*40,p+Up*40.77f,8.74f,8.74f,slate,18,false);
            g.Tube(p+Up*40.78f,p+Up*41,8.77f,8.77f,amber,18,false);
            for(int j=0;j<4;j++)
            {
                var origin=V(7+j*5.2f,0,10);
                float h=19+4*(j%2);
                g.Tube(origin+Up*3,origin+Up*h,2.32f,2.32f,Porcelain,10);
                g.Tube(origin+Up*(h-.32f),origin+Up*(h+1),2.53f,2.53f,signal,10);
                g.Tube(origin+Up*(h+1),origin+Up*(h+2),1.6f,.8f,slate,10);
                var elbow=origin+V(0,10,-24);
                g.Tube(origin+Up*10,elbow,.88f,.88f,Copper,8);
                g.Tube(elbow,elbow-Up*7,.88f,.88f,Copper,8);
                g.Tube(elbow+Fwd*2,elbow+Fwd*3,1.2f,1.2f,amber,8);
            }
            var centre=V(-12,0,-12);
            ServiceGallery(centre);
            g.Box(centre+Up*7,V(26,7,10),signal);
            g.Box(centre+Up*11,V(27,3.5f,11),glass);
            g.Box(centre+Up*13,V(28,.9f,12),cream);
            for(int j=-4;j<=4;j++)
                g.Box(centre+V(j*3,11,-5.5f),V(.25f,3.2f,.44f),slate);
            for(int j=0;j<2;j++)
            {
                var pole=centre+V(-9+j*4,13,1);
                g.Tube(pole,pole+Up*8,.13f,.08f,slate,6);
                g.Tube(pole+Up*8,pole+Up*8.58f,.16f,.16f,barrel,6);
            }
        }

        /// <summary>Two lattice derricks flank the geothermal inlet. The sheaves lift a travelling block on four falls.</summary>
        void DrillJetty(Vector3 point,Quaternion rotation,float size)
        {
            g.At(point,rotation,size);
            g.Box(Up*3,V(34,2.5f,32),darkSea);
            g.Box(Up*4.21f,V(35,.46f,32.8f),Porcelain);
            for(int k=-1;k<=1;k+=2)
            {
                for(int j=-2;j<=2;j++)
                {
                    var p=V(j*7.32f,0,k*14);
                    g.Tube(p-Up*2,p+Up*2.5f,1.42f,1.18f,slate,7);
                    g.Tube(p+Up*.89f,p+Up*1.35f,1.41f,1.33f,amber,7);
                }
                var wall=V(k*15.5f,0,0);
                g.Tube(wall+Up*6-Fwd*13,wall+Up*6+Fwd*14,1.38f,1.38f,Copper,8);
                for(int j=-2;j<=2;j++)
                {
                    var p=wall+Up*6+Fwd*(j*5);
                    g.Tube(p-Fwd*.31f,p+Fwd*.31f,1.58f,1.58f,cream,8);
                }
                g.Box(V(k*10,8,2),V(5,7.3f,17),signal);
                g.Box(V(k*10,10,2),V(5.46f,1.89f,17.2f),glass);
                g.Box(V(k*10,11.65f,2),V(5.6f,.55f,17.4f),Porcelain);
            }
            Vector3 Corner(int i,int tier)=>Compass(i*PI*.5f+PI*.25f)*(9.7f-tier*.98f)+Up*(4.3f+6*tier);
            for(int j=0;j<4;j++)
            {
                g.Beam(Corner(j,0),Corner(j,7),1.16f,1.16f,signal);
                for(int i=0;i<7;i++)
                {
                    var a=Corner(j,i); var b=Corner(j+1,i);
                    g.Beam(a,b,.47f,.47f,Porcelain);
                    g.Beam(a,Corner(j+1,i+1),.35f,.35f,slate);
                    g.Beam(b,Corner(j,i+1),.35f,.35f,slate);
                }
            }
            g.Box(Up*46,V(7,1.26f,7),darkSea);
            g.Box(Up*46.71f,V(7.1f,.26f,7.1f),gold);
            g.Arc(Up*49,3.1f,.63f,1.85f,0,Tau,18,signal);
            g.Tube(V(0,49,-1),V(0,49,1),1,1,amber,9);
            for(int i=0;i<6;i++)
                g.Beam(Up*49,Up*49+Quaternion.Euler(0,0,i*60)*Up*3,.26f,.26f,slate);
            for(int j=0;j<4;j++)
            {
                var p=Compass(j*PI*.5f)*1.25f;
                g.Tube(p+Up*4,p+Up*46,.112f,.099f,ink,5);
            }
            var m=new Geo();
            m.Tube(-Up*3,Up*3,1.66f,1.66f,Copper,10);
            for(int j=-1;j<=1;j+=2)
                m.Tube(Up*(j*2.48f-.28f),Up*(j*2.48f+.28f),1.83f,1.83f,amber,10);
            var block=Moving(m,"Travelling block",point+Up*size*21,rotation,size);
            motion.Add(t=>block.position=point+Up*(size*(22+12*Sin(.57f*t))));
        }

        /// <summary>Walkway and ventilation flues along the exchanger control room.</summary>
        void ServiceGallery(Vector3 centre)
        {
            g.Box(centre+V(0,9,-6.31f),V(28,.44f,2.1f),slate);
            g.Box(centre+V(0,10.48f,-7.31f),V(28,.14f,.14f),amber);
            for(int j=-6;j<=6;j++)
            {
                var p=centre+V(j*2.21f,9,-7.31f);
                g.Box(p+Up*.72f,V(.137f,1.51f,.137f),cream);
                if(j%2==0) g.Beam(p,p+V(0,-2,2.5f),.22f,.22f,slate);
            }
            for(int k=-1;k<=1;k+=2)
            {
                var end=centre+Right*k*13;
                for(int j=-2;j<=2;j++)
                {
                    g.Box(end+V(k*.73f,11,j*1.94f),V(.33f,3.67f,.26f),slate);
                    g.Box(end+V(k*.27f,6.92f,j*1.68f),V(.68f,2.17f,1.26f),ink);
                }
                for(int j=0;j<3;j++)
                    g.Box(end+V(k*.72f,6.19f+j*.71f,0),V(.57f,.18f,8.57f),Porcelain);
                var pipe=V(k*28,4.94f,0);
                for(int j=0;j<3;j++)
                {
                    float y=4.9f+j*1.61f;
                    var p=V(pipe.x,y,0);
                    g.Tube(p-Fwd*17,p+Fwd*15,.63f,.63f,Copper,8);
                    g.Tube(p+Fwd*15,p+Fwd*15-Up*(y-3),.63f,.63f,Copper,8);
                    g.Tube(p-Fwd*17,p-Fwd*17-Up*(y-3),.63f,.63f,Copper,8);
                }
                for(int j=-2;j<=2;j++)
                    g.Box(pipe+V(0,1.18f,j*6),V(1.64f,4.55f,.62f),slate);
            }
            for(int j=0;j<3;j++)
            {
                var unit=centre+V(2+j*3.8f,13.83f,0);
                g.Box(unit,V(3.3f,1.41f,4),slate);
                g.Tube(unit+Up*.71f,unit+Up*1.06f,1.37f,1.37f,Copper,12);
                g.Tube(unit+Up*1.07f,unit+Up*1.14f,.98f,.98f,ink,12);
            }
        }

        /// <summary>Cooling fractures shift the strata of close columns. Broken seams stop below their crust.</summary>
        void RiftColumn(Vector3 p,Vector3 tip,float radius,Color32 tint,int column)
        {
            var delta=tip-p;
            var shift=Compass(column*2.51f)*(radius*.17f);
            var cut=p+delta*(.37f+.21f*Sin(column*5.7f));
            var rim=tip+shift;
            g.Tube(p-Up,cut,radius,radius*.98f,tint,6,false);
            g.Tube(cut,cut+Up*.43f+shift,radius*.98f,radius*.87f,Fade(tint,.6f),6,false);
            g.Tube(cut+Up*.43f+shift,rim,radius*.96f,radius*.81f,Fade(tint,1.14f),6);
            g.Tube(rim,rim+Up*.58f,radius*.82f,radius*.71f,Fade(tint,1.46f),6);
            for(int j=0;j<6;j+=2)
            {
                var a=Compass(j*PI/3);
                var b=Compass((j+1)*PI/3);
                g.Tri(rim+a*radius*.81f,rim+b*radius*.81f,
                      rim+(a+b)*radius*.53f-delta*.29f,Fade(tint,.79f));
            }
        }

        /// <summary>Insulated pipelines cross the race at different heights. Only the two feet touch water.</summary>
        void HeatMain(Vector3 position,Quaternion rotation,bool collector,int style)
        {
            g.At(position,rotation);
            float top=collector?19:18+style*3;
            for(int side=-1;side<=1;side+=2)
            {
                var p=Right*(31*side);
                g.Tube(p-Up*2,p+Up*2,9,8.5f,slate,8);
                g.Tube(p+Up*2,p+Up*2.62f,8.5f,8.65f,amber,8);
                g.Tube(p+Up*2.62f,p+Up*5,8.6f,5.6f,Porcelain,8);
                g.Box(p+Up*(top*.5f+2),V(7,top-4,8),darkSea);
                for(int j=-1;j<=1;j+=2)
                {
                    var a=p+Up*4+Fwd*(j*4);
                    var b=p+Up*top+Fwd*(j*4);
                    g.Beam(a+Right*4,b-Right*4,1.59f,1.65f,signal);
                    g.Beam(a-Right*4,b+Right*4,1.59f,1.65f,signal);
                }
                g.Box(p+Up*top,V(12,2.2f,11),slate);
                if(!collector)
                {
                    g.Beam(p+Up*6,V(19*side,top,0),2.8f,3.4f,Porcelain);
                    g.Box(p+Up*(top+4),V(8.3f,6.6f,10),Porcelain);
                    g.Box(p+Up*(top+5),V(8.64f,1.83f,10.5f),glass);
                    g.Box(p+Up*(top+7),V(9,.47f,11),signal);
                    var b=p+Up*(top+7);
                    var tip=b+Up*(11+style*4)+Right*(6*side);
                    g.Beam(b,tip,1.65f,2,signal);
                    for(int j=0;j<3;j++) g.Beam(tip,V(j*7*side,top+.54f,0),.22f,.22f,ink);
                    g.Box(tip,V(1.76f,.98f,2.1f),amber);
                }
            }
            if(collector) { SunCollector(position,rotation);return; }

            g.Box(Up*top,V(63,1.6f,7),darkSea);
            for(int j=-1;j<=1;j+=2)
            {
                float z=2.03f*j;
                g.Tube(V(-30,top+2,z),V(30,top+2,z),1.27f,1.27f,Copper,10);
                for(int i=-4;i<=4;i++)
                    g.Tube(V(i*5-.42f,top+2,z),V(i*5+.42f,top+2,z),1.49f,1.49f,Porcelain,10);
                g.Box(V(0,top,3.53f*j),V(56,.29f,.21f),gold);
            }
        }

        /// <summary>A rotating inner track of mirrors sits inside two fixed faces of the sunset arch.</summary>
        void SunCollector(Vector3 position,Quaternion rotation)
        {
            var hub=Up*5;
            for(int j=-1;j<=1;j+=2)
            {
                var c=hub+Fwd*(j*4);
                g.Arc(c,36,4,2,-.26f,PI+.26f,42,Porcelain);
                g.Arc(c,32,.47f,2,-.26f,PI+.26f,42,gold);
                for(int m=0;m<44;m++)
                {
                    var q=Quaternion.Euler(0,0,(m+.5f)*180/44-90);
                    g.Box(c+q*Up*34+Fwd*(j*1.35f),V(1.82f,.42f,.22f),m%2==0?gold:ink,q);
                }
                g.Arc(c+Fwd*(j*1.1f),35,1.8f,.42f,-.26f,PI+.26f,42,Copper);
            }
            for(int j=0;j<=22;j++)
            {
                var q=Quaternion.Euler(0,0,j*180f/22-90);
                var p=hub+q*Up*34;
                g.Box(p,V(.91f,5,11),slate,q);
                if(j%2!=0) continue;
                g.Box(hub+q*Up*41,V(4.8f,10,6),signal,q);
                g.Box(hub+q*Up*40,V(3.91f,7.2f,6.28f),slate,q);
                for(int u=-2;u<=2;u++)
                    g.Box(hub+q*Up*(40+1.26f*u),V(3.26f,.66f,6.52f),u==0?gold:Copper,q);
                for(int k=-1;k<=1;k+=2)
                    g.Beam(hub+q*V(k*1.8f,42,0),hub+q*V(k*5,34,0),.61f,1.19f,Porcelain);
                g.Box(hub+q*Up*45,V(5.1f,1.46f,6.34f),amber,q);
            }
            var mirrors=new Geo();
            for(int j=0;j<52;j++)
            {
                var q=Quaternion.Euler(0,0,j*360f/52);
                var p=q*Up*30;
                mirrors.Box(p,V(3.12f,4,5.4f),darkSea,q);
                mirrors.Box(p,V(2.62f,3.42f,5.7f),j%4==0?amber:glass,q);
                mirrors.Box(q*Up*28,V(3.13f,.35f,5.4f),amber,q);
            }
            var ring=Moving(mirrors,"Collector mirrors",position+Up*5,rotation);
            motion.Add(t=>ring.rotation=rotation*Quaternion.Euler(0,0,t*2.8f));
        }
    }
}
