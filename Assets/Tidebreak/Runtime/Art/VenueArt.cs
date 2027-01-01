using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>Shore-mounted signals and non-solid light paths. All points are authored in the course's metre frame.</summary>
    internal static class VenueArt
    {
        static readonly Color32 Steel=Ink(0x142b43,Alloy), Porcelain=Ink(0xe7f3ee,Coat);
        static readonly Color32 Amber=Ink(0xff9e25,Glow), Lemon=Ink(0xffed50,Glow), Ice=Ink(0x7affef,Glow);
        static readonly int[] Spectrum={0xff486e,0xffaa30,0xffed5a,0x47ffba,0x48ceff,0xb88aff};

        /// <summary>Each site has its own culling bounds and at most two draws. The coast owns both meshes.</summary>
        internal static void Create(Transform root,Course track,Material paint,Material glow)
        {
            var solid=new Geo();var light=new Geo();
            for(int i=0;i<track.Challenges.Length;i++)
            {
                Build(track,track.Challenges[i],solid,light);
                var markers=solid.Finish("Shore signals "+i);
                var path=light.Finish("Light path "+i,false);
                var bounds=path.bounds;
                bounds.Expand(Up*2); // The vertex shader follows the same waves as the sea.
                path.bounds=bounds;
                Attach(root,markers,paint);
                Attach(root,path,glow,4);
#if !UNITY_EDITOR
                markers.UploadMeshData(true);
                path.UploadMeshData(true);
#endif
                solid.Clear();light.Clear();
            }
        }

        internal static void Build(Course track,CourseChallenge site,Geo solid,Geo light)
        {
            switch(track.Id)
            {
                case 1: case 2: Strait(track,site,solid,light);break;
                case 3: Pilotage(track,site,solid,light);break;
                case 4: Rainbow(track,site,solid,light);break;
                case 5: Circuit(track,site,solid,light);break;
            }
        }

        /// <summary>Subdivide in both directions to follow curvature and wave crests, even across a full-width line.</summary>
        static void Water(Geo g,Course track,float start,float end,float from,float to,float width,Color32 colour,float bow=0)
        {
            int n=Max(1,CeilToInt((end-start)/1.65f));
            int m=Max(1,CeilToInt(width/1.65f));
            for(int i=0;i<=n;i++)
            {
                float t=(float)i/n;
                float mid=Lerp(from,to,t),s=Lerp(start,end,t);
                for(int j=0;j<=m;j++)
                {
                    float u=(float)j/m;
                    var frame=track.Frame(s+bow*Sin(u*PI),mid+(u-.5f)*width);
                    int k=g.Points.Count;
                    g.Vertex(frame.Pos+Up*.095f,colour,u,t);
                    if(i==0 || j==0) continue;
                    g.Triangle(k-m-2,k-m-1,k);g.Triangle(k-m-2,k,k-1);
                }
            }
        }

        // The light shader distinguishes airborne ribbons (UV band 2) from softly drifting mist (band 4).
        static void Ribbon(Geo g,Vector3 a,Vector3 b,Color32 colour,float t,bool mist=false)
        {
            int k=g.Points.Count;
            float v=t+(mist?4:2);
            g.Vertex(a,colour,0,v);g.Vertex(b,colour,1,v);
            if(t>0) {g.Triangle(k-2,k-1,k);g.Triangle(k,k-1,k+1);}
        }

        static void Plinth(Geo g,Course track,float s,int side,Color32 accent,float gap=5.6f)
        {
            var f=track.Frame(s,side*(track.Width+gap));
            g.At(f.Pos,f.Rotation);
            g.Tube(Up*-1.4f,Up*1.09f,1.23f,.93f,Steel,8);
            g.Tube(Up*.82f,Up*1.08f,1.08f,1.04f,accent,8,false);
            g.Tube(Up*1.09f,Up*1.38f,1.03f,.84f,Porcelain,8);
        }

        /// <summary>Full-width amber acceleration water or unbroken turquoise ripples between the ice shards.</summary>
        static void Strait(Course c,CourseChallenge z,Geo solid,Geo light)
        {
            bool sun=c.Id==1;
            int tint=sun?0xff7d1d:0x28ffdb;
            float width=c.Width*2;
            Water(light,c,z.Start,z.End,0,0,width,Ink(tint,57));
            Water(light,c,z.Start,z.Start+1.3f,0,0,width,Ink(tint,208));
            Water(light,c,z.End-1.3f,z.End,0,0,width,Ink(tint,208));
            for(int k=-1;k<=1;k+=2)
            {
                float edge=k*(c.Width-1.46f);
                Water(light,c,z.Start,z.End,edge,edge,1.14f,Ink(tint,206));
                Plinth(solid,c,z.Start,k,sun?Amber:Ice,6.6f);
                if(sun) Sundial(solid); else Crystal(solid,k);
                Plinth(solid,c,z.End,k,sun?Amber:Ice,6.6f);
                if(sun) Sundial(solid); else Crystal(solid,-k);
                if(!sun)
                {
                    for(int j=0;j<=36;j++)
                    {
                        float t=j/36f;
                        var p=c.Frame(Lerp(z.Start,z.End,t),k*(c.Width+1.87f+Sin(t*12))).Pos;
                        float h=4.7f+Sin(t*11)*1.45f;
                        Ribbon(light,p+Up*(h-3),p+Up*(h+3+Sin(t*22)),Ink(0x72ffdf,142),t,true);
                    }
                }
                else for(int i=1;i<=3;i++)
                {
                    Plinth(solid,c,Lerp(z.Start,z.End,i*.25f),k,Amber);
                    solid.Tube(Up*1.38f,Up*2.83f,.58f,.41f,Amber,8);
                    solid.Tube(Up*2.83f,Up*3.09f,.52f,.36f,Steel,8);
                }
            }
            for(int i=1;i<=5;i++)
            {
                float s=Lerp(z.Start,z.End,i/6f);
                if(sun)
                {
                    for(int k=-1;k<=1;k+=2)
                        Water(light,c,s-3,s+2,k*7,k*.5f,3.4f,Ink(0xffc04a,156));
                }
                else Water(light,c,s,s+.78f,0,0,width,Ink(0xa2fffd,121),i%2==0?1.9f:-1.9f);
            }
        }

        static void Sundial(Geo g)
        {
            var hub=Up*4.72f;
            g.Tube(Up*1.36f,Up*2.69f,.6f,.42f,Steel,8);
            g.Arc(hub,2.32f,.44f,.46f,0,Tau,28,Steel);
            g.Arc(hub-Fwd*.26f,2.23f,.24f,.09f,0,Tau,28,Amber);
            for(int i=-3;i<=3;i++)
            {
                float h=i*.47f;
                float w=2*Sqrt(1.77f*1.77f-h*h);
                g.Box(hub+Up*h,V(w,.32f,.19f),i>0?Lemon:Amber);
            }
            for(int i=0;i<12;i++)
            {
                var d=V(Cos(i*Tau/12),Sin(i*Tau/12),0);
                g.Tube(hub+2.38f*d,hub+(i%3==0?3.14f:2.78f)*d,.127f,.059f,Lemon,4,false);
            }
        }

        /// <summary>Facets have offset tips and a coloured lower core so their silhouette differs from a gate.</summary>
        static void Crystal(Geo g,int side)
        {
            for(int i=-1;i<=1;i++)
            {
                float h=i==0?8.9f:5.2f+i*side*.75f;
                var foot=V(.48f*i,.68f,0);
                var crown=V(1.46f*i,h*.69f,.4f*i);
                var tip=V(i*2.14f+.28f*side,h,.16f);
                float r=i==0?.91f:.56f;
                Vector3 Cut(int k)=>crown+V(Cos(k*Tau/5)*r,0,Sin(k*Tau/5)*r);
                for(int k=0;k<5;k++)
                {
                    var a=Cut(k);var b=Cut(k+1);
                    g.Tri(foot,a,b,Ink(k%2==0?0x1199ad:0x24658c,Glass));
                    g.Tri(a,b,tip,k%2==0?Ice:Porcelain);
                    if(k>=3) g.Tube(foot,a,.043f,.09f,Ice,4,false);
                }
            }
        }

        /// <summary>A single lit bank, a tapering yellow lead-in and a transverse line only on the scoring side.</summary>
        static void Pilotage(Course c,CourseChallenge z,Geo solid,Geo light)
        {
            int k=z.Side;
            for(int j=0;j<=4;j++)
            {
                float s=Lerp(z.Start,z.End,j*.25f);
                Plinth(solid,c,s,k,Lemon);
                float h=j==4?8.34f:3.5f;
                solid.Tube(Up*1.35f,Up*h,.29f,.19f,Steel,8);
                solid.Tube(Up*(h-.91f),Up*h,.61f,.54f,Lemon,8);
                solid.Tube(Up*h,Up*(h+.23f),.73f,.55f,Steel,8);
                if(j==4)
                {
                    solid.Box(Up*5.84f,V(4.58f,2.84f,.3f),Steel);
                    for(int a=-1;a<=1;a+=2)
                    {
                        var p=V(k*(a-.57f),5.84f,-.17f);
                        var tip=p+Right*(1.16f*k);
                        for(int sign=-1;sign<=1;sign+=2)
                        {
                            var q=p+Up*(1.12f*sign);
                            solid.Quad(q,q+Right*(.73f*k),tip+Right*(.73f*k),tip,Lemon);
                        }
                    }
                    // The pennant remains legible from the far bank even when spray covers the approach lights.
                    solid.Tube(Up*8.48f,Up*11.75f,.097f,.069f,Porcelain,6);
                    var l=V(0,10.48f,0);var r=V(k*1.46f,10.24f,.48f);
                    solid.Quad(l-Up,l+Up,r+Up*.69f,r-Up*.69f,Lemon);
                    solid.Tri(r-Up*.69f,r+Up*.69f,V(k*3.4f,10.41f,-.16f),Lemon);
                }
            }
            Water(light,c,z.Start,z.End,0,z.X,3.6f,Ink(0xffd333,116));
            float centre=z.X+k*.5f;
            Water(light,c,z.End-13,z.End,centre,centre,c.Width-1,Ink(0xffd21c,104));
            Water(light,c,z.End-1.8f,z.End,centre,centre,c.Width-1,Ink(0xffef6a,232));
            for(int j=1;j<=4;j++)
            {
                float t=j*.2f,s=Lerp(z.Start,z.End,t);
                float x=z.X*t;
                Water(light,c,s-3.4f,s,x-2.5f*k,x+2.5f*k,2.4f,Ink(0xfff77c,219));
                Water(light,c,s,s+3.4f,x+2.5f*k,x-2.5f*k,2.4f,Ink(0xfff77c,219));
            }
        }

        /// <summary>Leave the existing launch ramp intact. The spray and spectrum have no opaque span over the water.</summary>
        static void Rainbow(Course c,CourseChallenge z,Geo solid,Geo light)
        {
            var end=c.Frame(z.End);
            for(int colour=0;colour<Spectrum.Length;colour++)
            {
                for(int j=0;j<=42;j++)
                {
                    float t=j/42f,a=PI*t;
                    var normal=end.Right*Cos(a)+Up*Sin(a);
                    var p=end.Pos+Up*1.86f+normal*(c.Width+3.24f-colour*.46f);
                    Ribbon(light,p,p-normal*.63f,Ink(Spectrum[colour],180),t);
                }
            }
            for(int k=-1;k<=1;k+=2)
            {
                Plinth(solid,c,z.End,k,Ice);
                for(int i=-1;i<=1;i++)
                {
                    var top=V(.98f*i,4.9f-Abs(i)*1.28f,0);
                    solid.Tube(Up*1.29f,top,.39f,.19f,Ink(0x04777c,Coat),6);
                    solid.Tube(top,top+Up*.83f,.26f,.09f,Ice,6);
                }
                var foot=end.Pos+end.Right*(k*(c.Width+1));
                for(int i=0;i<=7;i++)
                {
                    float t=i/7f;
                    var p=foot+Up*(.23f+t*6)+end.Right*(k*t*2);
                    Ribbon(light,p-end.Right*4,p+end.Right*4,Ink(0xdfffff,171),t,true);
                }
                // Small side notches mark the required height without drawing a solid bar over the route.
                var notch=end.Pos+Up*(CourseChallenge.RainbowHeight+.64f);
                var inner=notch+end.Right*(c.Width-4)*k;
                var outer=notch+end.Right*c.Width*k;
                Ribbon(light,inner-Up*.18f,inner+Up*.18f,Ice,0);
                Ribbon(light,outer-Up*.28f,outer+Up*.28f,Ice,1);
                float x=k*(c.Width-1.41f);
                Water(light,c,z.Start+1,z.End,x,x,1.2f,Ink(0x93ffe2,151));
            }
        }

        /// <summary>Landing pads and shore repeaters share a one, two, three beat across the illuminated arcade.</summary>
        static void Circuit(Course c,CourseChallenge z,Geo solid,Geo light)
        {
            const float width=CourseChallenge.PadRadius*2;
            for(int i=0;i<3;i++)
            {
                float x=z.NodeX(i),s=z.NodeS(i);
                int k=x<0?-1:x>0?1:z.Side;
                int rgb=i==0?0x4afaff:i==1?0xe68fff:0xff58a6;
                var lamp=Ink(rgb,Glow);
                Plinth(solid,c,s,k,lamp,4.52f);
                solid.Box(Up*3.69f,V(1.92f,4.72f,1.1f),Steel);
                for(int n=0;n<=i;n++) solid.Box(V(0,5.18f-n*1.07f,-.58f),V(1.56f,.71f,.18f),lamp);
                solid.Box(Up*6.14f,V(2.08f,.27f,1.23f),lamp);
                if(i>0) Water(light,c,z.NodeS(i-1)+5,s-5,z.NodeX(i-1),x,.73f,Ink(rgb,134));
                Water(light,c,s-5,s+5,x,x,width,Ink(rgb,109));
                for(int side=-1;side<=1;side+=2)
                {
                    float edge=x+(CourseChallenge.PadRadius-.46f)*side;
                    Water(light,c,s-5,s+5,edge,edge,.92f,Ink(rgb,232));
                    float at=s+side*4.51f;
                    Water(light,c,at-.49f,at+.49f,x,x,width,Ink(rgb,232));
                }
                for(int n=0;n<=i;n++)
                {
                    float at=s+(n-i*.5f)*1.82f;
                    Water(light,c,at-.54f,at+.54f,x,x,5.81f,Ink(0xfbffff,222));
                }
            }
        }
    }
}
