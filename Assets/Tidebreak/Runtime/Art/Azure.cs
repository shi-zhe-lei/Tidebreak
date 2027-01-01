using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    internal sealed partial class Coast
    {
        static readonly Color32 Aegean=Ink(0x096ebb,Coat), Clay=Ink(0xe15a33), Stucco=Ink(0xfff1d5);
        static readonly Color32 Bougainvillea=Ink(0xf91975), Olive=Ink(0x499535), Cypress=Ink(0x167763);

        /// <summary>Lay out the three settlements and the smaller landings before filling the wild shore.</summary>
        void AzurePorts()
        {
            foreach(float t in course.Spec.Bridges)
            {
                for(int k=-1;k<=1;k+=2)
                for(int j=0;j<3;j++)
                    footprints.Add((course.Frame(t*course.Length,k*(26+30*j)).Pos,16));
            }
            foreach(var (s,k,size,style) in new[]{(108,1,1.24f,0),(301,-1,.84f,1),(819,-1,1.13f,2),
                                                 (1_347,1,.88f,1),(1_981,-1,1.02f,0),(2_464,1,1.1f,2),
                                                 (3_140,-1,.96f,1)})
            {
                float r=size*40;
                var f=course.Frame(s,k*(r+26));
                if(!Reserve(f.Pos,r)) continue;
                var rotation=Quaternion.LookRotation(f.Right*k)*Quaternion.Euler(0,-k*17,0);
                if(style==1) AzureLanding(f.Pos,rotation,size);
                else AzureTown(f.Pos,rotation,size,style==0);
                Flush(style==1?"Fishing harbour":"Hillside quarter");
            }
        }

        /// <summary>Whitewashed houses climb stepped quays. Leave a central pedestrian stair between both rows.</summary>
        void AzureTown(Vector3 point,Quaternion attitude,float size,bool bell)
        {
            g.At(point,attitude,size);
            for(int j=0;j<3;j++)
            {
                float y=2+j*5.4f,z=-16+j*13;
                float half=26-j*4;
                g.Box(V(0,y*.5f-1,z+3),V(half*2,y+2,13),j==0?rock:sand);
                g.Box(V(0,y-.26f,z+3),V(half*2+.36f,.52f,13.43f),Stucco);
                if(j!=2)
                {
                    for(int i=0;i<14;i++)
                        g.Box(V(0,y+.195f+i*.385f,z+2+i*.56f),V(3.6f,.42f,.58f),cream);
                    for(int k=-1;k<=1;k+=2)
                        g.Beam(V(k*1.86f,y+.48f,z+1.75f),V(k*1.86f,y+5.9f,z+9.52f),.41f,1.08f,Stucco);
                }
                for(int k=-1;k<=1;k+=2)
                {
                    int count=j==2?1:2;
                    for(int i=0;i<count;i++)
                    {
                        var home=V((6.8f+i*8.5f)*k,y,z+5.1f+(k>0?.24f:0));
                        int style=(j*3+i+(k>0?1:0)+(bell?0:2))%4;
                        if(j==2 && k==(bell?1:-1)) BlueDome(home,bell);
                        else AzureHouse(home,style);
                    }
                    if(j<2)
                    {
                        var tree=V((half-1.4f)*k,y,z+2);
                        g.Oval(tree+Up*3.6f,V(1.32f,4.3f,1.32f),Cypress,7,5);
                        if(j==0) Palm(tree+Fwd*5,10);
                    }
                    else Palm(V(15*k,y,z+5),k<0?10:7);
                }
            }
            for(int i=-5;i<=5;i++)
            {
                if(i==0) continue;
                var p=V(i*4.4f,2,-18);
                g.Tube(p,p+Up*2.93f,.082f,.071f,slate,6);
                for(int j=0;j<10;j++)
                    g.Tri(p+Up*3.31f,p+Up*2.55f+Compass(j*Tau/10)*1.85f,
                          p+Up*2.55f+Compass((j+1)*Tau/10)*1.85f,j%2==0?cream:i>0?Clay:Aegean);
                g.Tube(p+Up*.73f,p+Up*.85f,.89f,.89f,cream,8);
            }
            for(int i=-4;i<=4;i++)
                g.Box(V(i*5.8f,.54f,-19.69f),V(.88f,4,.78f),slate);
            for(int k=-1;k<=1;k+=2)
                g.Tube(V(k*15,2,-15.25f),V(k*15,7.4f,-15.25f),.13f,.086f,slate,6);
            Bunting(V(-15,7,-15.25f),V(15,7,-15.25f),19);
            FishingBoat(V(10,0,-24),1.08f,Aegean);
            FishingBoat(V(-12,0,-24),.92f,Clay);
        }

        void AzureHouse(Vector3 p,int style)
        {
            var trim=style==0?Aegean:style==1?Clay:style==2?Cypress:Ink(0x426add);
            float h=style==1||style==3?7:4;
            g.Box(p+Up*(h*.5f),V(7.76f,h,7.21f),style==2?sand:cream);
            g.Box(p+Up*h,V(8.12f,.38f,7.6f),Stucco);
            if(style==1||style==2)
            {
                for(int k=-1;k<=1;k+=2)
                    g.Box(p+V(2*k,h+.81f,0),V(4.48f,.39f,7.82f),Clay,Quaternion.Euler(0,0,-k*18));
                g.Tri(p+V(-4,h,-3.62f),p+V(4,h,-3.62f),p+V(0,h+1.44f,-3.62f),Stucco);
            }
            else
            {
                g.Box(p+V(0,h+.51f,-3.44f),V(7.75f,.74f,.35f),cream);
                for(int k=-1;k<=1;k+=2)
                    g.Box(p+V(3.69f*k,h+.51f,0),V(.35f,.74f,7.21f),cream);
                g.Box(p+V(-2.5f,h+.93f,1),V(1.02f,1.9f,1.18f),Stucco);
            }
            g.Box(p+V(1.7f,1.41f,-3.63f),V(1.74f,2.86f,.18f),trim);
            g.Box(p+V(-1.71f,1.84f,-3.61f),V(1.68f,1.83f,.21f),glass);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(p+V(-1.71f+k*1.24f,1.84f,-3.76f),V(.71f,1.83f,.18f),trim);
                g.Box(p+V(k*3.89f,1.73f,0),V(.21f,1.86f,1.63f),trim);
            }
            if(h>5)
            {
                g.Box(p+V(0,5.14f,-3.64f),V(4.83f,2.32f,.21f),glass);
                g.Box(p+V(0,3.83f,-4.33f),V(6.3f,.34f,1.87f),Stucco);
                g.Box(p+V(0,4.95f,-5.15f),V(6.26f,.16f,.16f),trim);
                for(int j=-5;j<=5;j++) g.Box(p+V(j*.6f,4.45f,-5.15f),V(.09f,1.14f,.09f),trim);
            }
            else
            {
                for(int j=-3;j<=3;j++)
                    g.Box(p+V(j*.92f,3.18f,-4.4f),V(.923f,.18f,2.04f),j%2==0?cream:trim,Quaternion.Euler(-21,0,0));
            }
            var edge=p+V(-3.3f,0,-4.14f);
            g.Tube(edge,edge+Up*3.22f,.13f,.085f,Olive,5);
            for(int j=0;j<5;j++)
            {
                var vine=edge+V(j*.66f,3+Sin(j)*.47f,-.18f);
                g.Oval(vine,V(.73f,.59f,.58f),j%3==0?Olive:Bougainvillea,5,3);
            }
        }

        void BlueDome(Vector3 p,bool tall)
        {
            float h=tall?13:7;
            g.Box(p+Up*(h*.5f),V(7.8f,h,7.8f),cream);
            g.Box(p+Up*h,V(8.4f,.71f,8.4f),Stucco);
            g.Tube(p+Up*h,p+Up*(h+3),3.87f,3.76f,cream,14);
            g.Oval(p+Up*(h+3),V(4.25f,4.25f,4.25f),Aegean,16,8);
            g.Tube(p+Up*(h+7),p+Up*(h+9.9f),.24f,.06f,gold,8);
            for(int j=0;j<4;j++)
            {
                var q=Quaternion.Euler(0,j*90,0);
                var front=p+Up*(h-2.95f)-q*Fwd*3.93f;
                g.Box(front-Up*.77f,V(2,1.6f,.21f),ink,q);
                g.Tube(front-q*Fwd*.14f,front,1,1,ink,12);
                g.Box(front-Up*1.51f,V(3.7f,.25f,.86f),Aegean,q);
            }
        }

        /// <summary>A curved drape between two fixed moorings, broken into individual cloth pennants.</summary>
        void Bunting(Vector3 a,Vector3 b,int n)
        {
            Vector3 Point(float x)=>Vector3.Lerp(a,b,x/n)-Up*Sin(PI*x/n)*2;
            for(int i=0;i<n;i++)
            {
                var left=Point(i);var right=Point(i+1);
                g.Beam(left,right,.064f,.064f,slate);
                g.Tri(left,right,Point(i+.5f)-Up*1.24f-Fwd*.27f,i%3==0?signal:i%3==1?Aegean:cream);
            }
        }

        /// <summary>Timber pilings, a coloured sail loft, a lookout and three small fishing boats.</summary>
        void AzureLanding(Vector3 point,Quaternion attitude,float size)
        {
            g.At(point,attitude,size);
            g.Box(V(0,1.95f,4),V(51,.73f,19),Ink(0xb78251));
            for(int k=-1;k<=1;k+=2)
            {
                for(int j=-6;j<=6;j++)
                {
                    var p=V(4*j,0,4+k*8.83f);
                    g.Tube(p-Up*2,p+Up*2.74f,.52f,.45f,slate,7);
                    if(k==-1) g.Arc(p-Fwd*.73f+Up*1.01f,.72f,.23f,.59f,0,Tau,9,ink);
                }
                var pole=V(k*22,0,-4.84f);
                g.Tube(pole,pole+Up*12,.23f,.15f,Stucco,7);
                g.Tube(pole+Up*12,pole+Up*12.54f,.28f,.29f,amber,8);
                for(int i=0;i<2;i++) AzureHouse(V(k*(7+i*8.52f),2.3f,6),i+(k==1?0:2));
                g.Box(V(k*21,1.38f,-13),V(4,.51f,18),Ink(0xa96c44));
                for(int j=0;j<3;j++) g.Tube(V(k*21,-2,-10-j*5),V(k*21,1.84f,-10-j*5),.61f,.51f,slate,7);
            }
            Bunting(V(-22,11.7f,-4.84f),V(22,11.7f,-4.84f),27);
            for(int j=-1;j<=1;j++) FishingBoat(V(j*12,0,j==0?-16:-10),j==0?1.25f:.93f,j==0?Aegean:j>0?Clay:Cypress);
        }

        /// <summary>Build one hull in local coordinates, then use the existing wave-following mooring animation.</summary>
        void FishingBoat(Vector3 position,float size,Color32 enamel)
        {
            var m=new Geo();
            m.Oval(Vector3.zero,V(5,1.84f,1.95f),enamel,12,6);
            m.Oval(Up*.68f,V(5.1f,1.18f,2.08f),cream,12,5);
            m.Box(V(-.54f,1.67f,0),V(4,1.8f,2.76f),Stucco);
            m.Box(V(-.54f,2.69f,0),V(4.2f,1.12f,2.85f),glass);
            m.Box(V(-.54f,3.32f,0),V(4.7f,.29f,3.26f),enamel);
            m.Tube(V(.76f,3,0),V(.76f,7.8f,0),.11f,.08f,cream,6);
            m.Beam(V(.76f,6.7f,0),V(3.82f,1.29f,0),.077f,.077f,slate);
            m.Tri(V(.76f,7.7f,0),V(.76f,6.5f,0),V(-1.41f,7.42f,.32f),enamel);
            m.Arc(V(-1.62f,1.71f,-1.49f),.65f,.21f,.22f,0,Tau,12,signal);
            var p=g.Matrix.MultiplyPoint3x4(position);
            boats.Add(Moving(m,"Fishing boat",p,g.Matrix.rotation,g.Matrix.lossyScale.x*size));
            docks.Add(p);
        }
    }
}
