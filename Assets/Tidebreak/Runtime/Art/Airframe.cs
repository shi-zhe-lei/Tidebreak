using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Geo;

namespace Tidebreak
{
    internal static partial class Foil
    {
        const byte Weave=26, Ceramic=88, Petrol=151, Plasma=222;
        static readonly Color32 Carbon=Ink(0x263243,Weave), Titanium=Ink(0x77889a,Alloy);
        static readonly Color32 Copper=Ink(0xca7a49,Alloy),Enamel=Ink(0xf1f4ee,Ceramic);
        static readonly Color32 Heat=Ink(0xff461c,Glow),Neon=Ink(0x22d9ff,Plasma);
        static readonly Color32 Mask=Ink(0x091421),Bolt=Ink(0xc0d0d5,Alloy);

        // One rounded shoulder, two sharp planing steps and an inset at the rub strip.
        static readonly Vector2[] SkinHalf={
            new(0,1),new(.17f,.997f),new(.21f,.995f),new(.4f,.973f),new(.54f,.945f),
            new(.68f,.891f),new(.81f,.796f),new(.91f,.65f),new(.969f,.487f),new(.995f,.322f),
            new(1,.232f),new(.994f,.185f),new(.978f,-.193f),new(.968f,-.247f),new(.968f,-.314f),
            new(.948f,-.35f),new(.904f,-.51f),new(.724f,-.79f),new(.52f,-.946f),new(0,-1)
        };

        /// <summary>Cubic Hermite station interpolation with tangents measured along the actual keel.</summary>
        static Station Between(Station[] path,int i,float t)
        {
            var a=path[Max(0,i-1)];var b=path[i];var c=path[i+1];var d=path[Min(i+2,path.Length-1)];
            float h=c.Z-b.Z;
            float Value(float p,float q,float r,float s)
            {
                float m=(r-p)*h/(c.Z-a.Z),n=(s-q)*h/(d.Z-b.Z);
                return q+t*(m+t*(3*(r-q)-2*m-n+t*(2*(q-r)+m+n)));
            }
            return new Station(b.Z+t*h,Value(a.X,b.X,c.X,d.X),Value(a.Y,b.Y,c.Y,d.Y),
                Value(a.W,b.W,c.W,d.W),Value(a.H,b.H,c.H,d.H));
        }

        static Vector3 Rim(Station s,int side,int j)
        {
            var p=SkinHalf[j];
            return V(s.X+side*s.W*p.x,s.Y+s.H*p.y,s.Z);
        }

        /// <summary>Continuous shell bands share longitudinal normals. The race stripes are part of the skin.</summary>
        static void Shell(Geo g,Station[] path,int outboard,Color32 paint,Color32 trim,Color32 stripe,bool detail)
        {
            int steps=detail?4:1;
            int count=(path.Length-1)*steps;
            var cross=new Station[count+1];
            for(int i=0;i<count;i++) cross[i]=Between(path,i/steps,(i%steps)/(float)steps);
            cross[count]=path[path.Length-1];
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=0;j<SkinHalf.Length-1;j++)
                {
                    Color32 color;
                    if(outboard==0)
                        color=j switch {0=>paint,1=>stripe,2 or 3 or 4=>paint,5=>Black,6 or 7 or 8=>trim,
                            9=>paint,10=>Rubber,11 or 12=>paint,13=>Titanium,_=>Carbon};
                    else
                        color=j switch {0=>trim,1=>Black,2=>side==outboard?paint:stripe,3=>paint,
                            4 or 5 or 6 or 7 or 8=>paint,9=>stripe,10=>Mask,11 or 12=>trim,
                            13=>Black,14=>Titanium,15=>paint,_=>Carbon};
                    for(int row=0;row<=count;row++)
                    {
                        var s=cross[row];
                        int v=g.Points.Count;
                        g.Vertex(Rim(s,side,j),color);g.Vertex(Rim(s,side,j+1),color);
                        if(row>0)
                        {
                            if(side==1) {g.Triangle(v-2,v,v-1);g.Triangle(v-1,v,v+1);}
                            else {g.Triangle(v-2,v-1,v);g.Triangle(v-1,v+1,v);}
                        }
                    }
                    var back=cross[0];var front=cross[count];
                    g.Tri(V(back.X,back.Y,back.Z),Rim(back,side,j+1),Rim(back,side,j),Carbon);
                    g.Tri(V(front.X,front.Y,front.Z),Rim(front,side,j),Rim(front,side,j+1),Black);
                }
            }
            if(!detail) return;
            for(int i=2;i<count;i+=4)
            {
                var s=cross[i];
                if(s.W<.2f) continue;
                for(int side=-1;side<=1;side+=2)
                {
                    for(int j=3;j<13;j++)
                    {
                        var normal=V(side*SkinHalf[j].x,SkinHalf[j].y,0);
                        var a=Rim(s,side,j)+normal*.004f;
                        var b=Rim(s,side,j+1)+normal*.004f;
                        g.Quad(a,b,b+Fwd*.011f,a+Fwd*.011f,Fade(Black,1.26f));
                    }
                    Fastener(g,Rim(s,side,5)+Up*.005f,V(side*.38f,1,0),.024f);
                }
            }
        }

        static void Fastener(Geo g,Vector3 p,Vector3 normal,float radius)
        {
            var tip=normal.normalized*.009f;
            g.Tube(p-tip,p+tip,radius*1.26f,radius,Black,6);
            g.Tube(p+tip,p+tip*1.4f,radius*.67f,radius*.67f,Bolt,6);
        }

        /// <summary>Use the same six silhouettes throughout the fleet. The local craft retains cabin and service detail.</summary>
        public static Mesh Build(int index,bool detail=false)
        {
            var l=Livery.All[index];
            Color32 paint=Ink(l.Body,Coat),trim=Ink(l.Trim,Ceramic),stripe=Ink(l.Stripe,Coat);
            var g=new Geo();
            Shell(g,new Station[]{
                new(-3.21f,0,.05f,.76f,.351f),new(-2.64f,0,.12f,.99f,.56f),
                new(-1.39f,0,.159f,1.032f,.717f),new(-.29f,0,.202f,.963f,.63f),
                new(.68f,0,.215f,.838f,.546f),new(1.46f,0,.222f,.675f,.385f),
                new(2.41f,0,.218f,.446f,.262f),new(3.23f,0,.219f,.245f,.124f),
                new(3.87f,0,.241f,.053f,.047f)},0,paint,trim,stripe,detail);
            Loft(g,Carbon,Black,Steel,new(-3.11f,0,-.229f,.73f,.23f),new(-1,0,-.252f,.96f,.326f),
                new(1.32f,0,-.102f,.677f,.25f),new(3.21f,0,.127f,.154f,.091f));
            Cabin(g,paint,trim,stripe,detail);
            for(int k=-1;k<=1;k+=2)
            {
                DeckSpar(g,k,paint,trim,stripe,detail);
                Shell(g,new Station[]{
                    new(-3.64f,k*1.64f,.107f,.44f,.443f),new(-3.29f,k*1.67f,.12f,.56f,.54f),
                    new(-2.29f,k*1.74f,.163f,.717f,.641f),new(-1.21f,k*1.81f,.141f,.676f,.547f),
                    new(-.34f,k*1.872f,.086f,.622f,.483f),new(.91f,k*1.924f,.056f,.513f,.411f),
                    new(2.19f,k*1.847f,.103f,.412f,.351f),new(3.38f,k*1.656f,.187f,.272f,.247f),
                    new(4.06f,k*1.502f,.228f,.143f,.138f),new(4.535f,k*1.395f,.295f,.034f,.036f)},
                    k,paint,trim,stripe,detail);
                Loft(g,Black,Carbon,Rubber,new(-3.54f,k*1.63f,-.197f,.41f,.205f),new(-2.19f,k*1.745f,-.283f,.65f,.24f),
                    new(.77f,k*1.91f,-.203f,.467f,.215f),new(2.9f,k*1.72f,.041f,.288f,.193f),
                    new(4.42f,k*1.416f,.273f,.047f,.051f));
                Nacelle(g,k,l.Number,paint,trim,stripe,detail);
                Jet(g,k,paint,detail);
                Stabiliser(g,k,index,paint,trim,stripe,detail);
            }
            Keel(g,l,paint,trim,stripe,detail);
            Diffuser(g,paint,trim,stripe,detail);
            if(!detail) Flaps(g,0);
            return g.Finish("TB–"+l.Number.ToString("00")+" / "+l.English+(detail?" / flight":""));
        }

        /// <summary>Sandwich structure under the bridge, leading-edge slats, service doors and recessed cooling ducts.</summary>
        static void DeckSpar(Geo g,int k,Color32 paint,Color32 trim,Color32 stripe,bool detail)
        {
            Plate(g,V(k*.62f,.453f,1.75f),V(k*1.83f,.27f,.82f),V(k*2.18f,.08f,-2.68f),
                V(k*.67f,.42f,-2.55f),Up*.24f,Carbon,Black);
            Plate(g,V(k*.71f,.462f,1.62f),V(k*1.82f,.335f,.76f),V(k*1.8f,.275f,.19f),
                V(k*.74f,.463f,1.08f),Up*.065f,trim,Steel);
            Plate(g,V(k*.72f,.473f,1.14f),V(k*1.86f,.329f,.31f),V(k*1.86f,.266f,-.16f),
                V(k*.82f,.45f,.62f),Up*.047f,paint,Rubber);
            g.Beam(V(k*.82f,.472f,1.56f),V(k*1.69f,.347f,.867f),.052f,.047f,stripe);
            g.Beam(V(k*.73f,.063f,-2.7f),V(k*1.66f,.01f,-2.85f),.26f,.21f,Steel);
            if(!detail) return;
            for(int j=0;j<9;j++)
            {
                var v=V(0,0,.19f-j*.224f);
                g.Beam(v+V(k*.85f,.455f,0),v+V(k*1.52f,.321f,-.225f),.13f,.089f,Black);
                g.Beam(v+V(k*.85f,.498f,0),v+V(k*1.52f,.365f,-.225f),.052f,.019f,Titanium);
            }
            for(int j=0;j<2;j++)
            {
                var v=V(0,-.13f,j*1.53f);
                g.Tube(v+V(k*.71f,0,-2.58f),v+V(k*1.78f,0,-2.65f),.076f,.076f,Titanium,10);
                g.Tube(v+V(k*.87f,0,-2.6f),v+V(k*1.15f,0,-2.614f),.112f,.112f,Copper,10);
            }
            // Dash-shaped running lights inset between the nose and cockpit coaming.
            g.Beam(V(k*.523f,.61f,1.02f),V(k*.351f,.404f,2.19f),.117f,.054f,Black);
            g.Beam(V(k*.519f,.629f,1.046f),V(k*.358f,.438f,2.131f),.052f,.028f,Core);
            g.Beam(V(k*.711f,.463f,-2.98f),V(k*.837f,.653f,-2.14f),.056f,.06f,SteelHi);
        }
    }
}
