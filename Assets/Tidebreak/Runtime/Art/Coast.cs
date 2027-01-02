using System;
using System.Collections.Generic;
using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;
using Random=System.Random;

namespace Tidebreak
{
    /// <summary>Procedural coastlines are seeded per venue. Only clear water inside the marked channel is navigable.</summary>
    internal sealed partial class Coast : IDisposable
    {
        readonly Transform root;
        readonly Course course;
        readonly int id;
        readonly Random random;
        readonly Material paint;
        Transform signals;
        Material venueLight;
        readonly List<Transform> rotors=new();
        readonly List<Transform> gulls=new();
        readonly List<Vector3> birdAnchors=new();
        readonly List<Transform> boats=new();
        readonly List<Vector3> docks=new();
        readonly Geo g=new();
        readonly Sightline sightline;
        internal readonly Shoreline Banks;
        bool collectBanks;
        readonly Color32 slate=Ink(0x203343),cream=Ink(0xfffbeb),scarlet=Ink(0xfe4522);
        readonly Color32 glass=Ink(0x193956,Glass),gold=Ink(0xffd341,Glow),aqua=Ink(0x5affff,Glow);
        readonly Color32 cliff,rock,grass,sand;
        readonly bool story,hasChallenges;
        float R(float low=0,float high=1)=>Lerp(low,high,(float)random.NextDouble());
        Vector3 Compass(float a)=>V(Cos(a),0,Sin(a));

        public Coast(Transform owner,Course track,Material material,bool showroom,bool listening=false,bool challenges=false)
        {
            course=track; id=track.Id; paint=material; story=listening;
            root=new GameObject(showroom?"Home waters":"Course / "+track.Spec.Code).transform;
            root.SetParent(owner,false);
            random=new Random(10_671+id);
            cliff=Ink(id switch {0=>0x657881,1=>0x754c64,2=>0xa4dceb,3=>0x526178,4=>0x2d5455,_=>0x27315a});
            if(id==4) cliff=new Color32(cliff.r,cliff.g,cliff.b,Limestone);
            rock=Ink(id switch {0=>0xb1a694,1=>0xb76a5b,2=>0xdcecf8,3=>0xb19887,4=>0x829787,_=>0x46508c});
            if(id==4) rock=new Color32(rock.r,rock.g,rock.b,Limestone);
            grass=Ink(id switch {0=>0x85b82b,1=>0xe48b37,2=>0xdcffff,3=>0x94a949,4=>0x7cb735,_=>0x366f81});
            sand=Ink(id switch {0=>0xffdeb2,1=>0xeba765,2=>0x95deef,3=>0xf2c980,4=>0xd6d098,_=>0x8475ae});
            hasChallenges=!showroom && !story && id!=0;
            if(!showroom && !story) sightline=new Sightline();
            Banks=new Shoreline(course,showroom);
            collectBanks=true;
            if(showroom) Showcase(); else Raceway();
            Flush("Foreshore");
            SetChallenges(challenges);
        }

        /// <summary>Attach only the optional race markers. The coast and its visibility data never need rebuilding.</summary>
        internal void SetChallenges(bool enabled)
        {
            if(!hasChallenges || enabled==(signals!=null)) return;
            if(enabled)
            {
                signals=new GameObject("Course signals").transform;
                signals.SetParent(root,false);
                venueLight=Material("VenueLight");
                VenueArt.Create(signals,course,paint,venueLight);
                return;
            }
            signals.gameObject.SetActive(false);
            // The owner may also be torn down before deferred destruction at the end of this frame.
            signals.SetParent(null,false);
            foreach(var part in signals.GetComponentsInChildren<MeshFilter>(true)) Object.Destroy(part.sharedMesh);
            Object.Destroy(signals.gameObject);Object.Destroy(venueLight);
            signals=null;venueLight=null;
        }

        /// <summary>Check the coastline between the race camera and a rival. Showrooms and story scenes have no index.</summary>
        public bool Blocked(Vector3 eye,Vector3 target)=>sightline!=null && sightline.Blocked(eye,target);

        void Flush(string label)
        {
            if(g.Points.Count>0)
            {
                sightline?.Add(g);
                var mesh=g.Finish(label);
                if(collectBanks)
                {
                    Banks.Casters.Add(mesh);
                    if(Banks.Intersects(mesh.bounds)) Banks.Trace(g);
                }
                Attach(root,mesh,paint);
                // These chunks are immutable. The renderer can release its CPU copy on long circuits.
#if !UNITY_EDITOR
                mesh.UploadMeshData(true);
#endif
            }
            g.Clear();
        }

        /// <summary>Build stratified sea stacks with a narrow beach, a hard cliff break and an uneven crown.</summary>
        void Island(Vector3 pos,float radius,float height,int count=15,bool trees=true,float crown=.62f)
        {
            var old=g.Matrix;
            g.At(pos,Quaternion.Euler(0,R(0,360),0));
            var prev=new Vector3[count];
            var next=new Vector3[count];
            var profile=new float[]{1,.97f,.84f,.77f,crown+.045f,crown,crown*.84f,crown*.57f};
            var levels=new float[]{-2,.22f,.87f,height*.25f,height*.75f,height*.86f,height*.93f,height};
            var tones=new[]{rock,sand,sand,cliff,cliff,rock,grass,grass};
            float phase=R(0,6),lean=R(-.1f,.1f);
            for(int j=0;j<levels.Length;j++)
            {
                for(int i=0;i<count;i++)
                {
                    float angle=i*Tau/count, k=1+Sin(angle*3+phase)*.09f+Sin(angle*5)*.058f;
                    float h=levels[j]*(j>=3?R(.88f,1.09f):1);
                    next[i]=Compass(angle)*(radius*profile[j]*k*R(.918f,1.038f))+V(h*lean,h,0);
                }
                if(j>0)
                {
                    for(int i=0;i<count;i++)
                    {
                        int k=(i+1)%count;
                        float shade=R(.88f,1.08f)*(j==4&&i%4==0 ? .78f : 1);
                        var baseColor=j==4 ? Blend(cliff,rock,R(.02f,.51f)) : tones[j];
                        if(id==0 && j<=5) baseColor.a=j<=2?Beach:CoastalRock;
                        g.Tri(prev[i],next[i],next[k],Fade(baseColor,shade));
                        g.Tri(prev[i],next[k],prev[k],Fade(baseColor,shade*R(.93f,1.05f)));
                    }
                }
                (next,prev)=(prev,next);
            }
            for(int i=0;i<count;i++) g.Tri(prev[i],Up*height,prev[(i+1)%count],Fade(grass,R(.9f,1.08f)));
            if(trees && count>=12)
            {
                for(int i=0;i<count+3;i++)
                {
                    float a=R(0,Tau);
                    var p=Compass(a)*(radius*crown*R(.34f,.9f))+Up*height*.91f+Right*height*lean;
                    float size=R(.055f,.15f)*radius;
                    var shade=Fade(Blend(grass,cliff,.12f),R(.71f,1.12f));
                    if(id==2)
                    {
                        g.Tube(p-Up*size*.5f,p+V(size*.3f,size*R(1,3.3f),size*.2f),size*.64f,.08f,rock,5);
                    }
                    else
                    {
                        g.Oval(p+Up*size*.23f,V(size,size*1.02f,size*.9f),shade,6,4);
                        if(i%3==0) Palm(p,size*1.7f);
                    }
                }
            }
            if(count>10) for(int i=0;i<count;i++)
            {
                float size=radius*R(.027f,.115f);
                var p=Compass(i*Tau/count)*radius*R(.81f,1.06f);
                var stone=rock;
                if(id==0) stone.a=CoastalRock;
                g.Oval(p,V(size*1.3f,size*R(.7f,1.86f),size),Fade(stone,R(.57f,.96f)),6,4);
            }
            g.Matrix=old;
        }

        void Palm(Vector3 p,float height)
        {
            float start=R(0,Tau);
            var top=p+Up*height+Compass(start)*height*.17f;
            g.Tube(p-Up*.1f,top,.043f*height,.024f*height,Ink(0x6f5740),5);
            for(int i=0;i<9;i++)
            {
                float a=start+Tau*i/9;
                var dir=Compass(a); float reach=height*R(.32f,.55f);
                var mid=top+reach*(dir*.56f+Up*R(.08f,.26f));
                var edge=Compass(a+PI*.5f)*reach*.123f;
                var tip=top+reach*(dir-Up*R(.05f,.52f));
                var green=Blend(grass,Ink(0x07685c),R(.13f,.81f));
                g.Tri(top,mid+edge,mid-edge,green); g.Tri(mid+edge,tip,mid-edge,green);
                if(id!=0) continue;
                for(int j=0;j<4;j++)
                {
                    float t=j*.21f;
                    var leaf=Vector3.Lerp(mid,tip,t);
                    var spread=edge*(1-t);
                    var end=leaf+dir*reach*.22f-Up*reach*.19f;
                    g.Tri(leaf,leaf+spread,end+spread*1.57f,Fade(green,1.28f));
                    g.Tri(leaf,leaf-spread,end-spread*1.57f,Fade(green,.83f));
                }
            }
        }

        void Lighthouse(Vector3 pos,float size)
        {
            var old=g.Matrix;
            g.At(pos,Q,size);
            var baseTone=Ink(0xf6e8cf);
            g.Tube(Up*-2,Up*.7f,3.8f,3.4f,rock,16);
            g.Tube(Up*.7f,Up*1.2f,3.5f,3.5f,slate,18);
            for(int i=0;i<5;i++)
            {
                float y=1.18f+i*2.86f;
                g.Tube(Up*y,Up*(y+2.86f),2.31f-i*.16f,2.15f-i*.16f,i%2==0?baseTone:scarlet,16,false);
                g.Box(V(0,y+1.03f,-2.25f+.16f*i),V(.52f,1.07f,.154f),slate);
                g.Box(V(0,y+1.03f,-2.33f+.16f*i),V(.33f,.83f,.038f),i>2?gold:glass);
            }
            g.Tube(Up*15.47f,Up*16.4f,1.52f,2.88f,cream,18);
            g.Tube(Up*16.37f,Up*16.68f,2.94f,2.94f,slate,18);
            g.Tube(Up*16.65f,Up*17.4f,1.67f,1.49f,scarlet,16);
            g.Tube(Up*17.39f,Up*19.26f,1.47f,1.47f,gold,16);
            for(int j=0;j<12;j++)
            {
                var a=Compass(j*Tau/12); var b=Compass((j+1)*Tau/12);
                g.Beam(a*2.82f+Up*16.6f,a*2.82f+Up*17.52f,.084f,.084f,slate);
                g.Beam(a*2.82f+Up*17.52f,b*2.82f+Up*17.52f,.086f,.086f,slate);
                if(j%2==0) g.Beam(a*1.47f+Up*17.2f,a*1.47f+Up*19.33f,.126f,.126f,slate);
            }
            g.Tube(Up*19.26f,Up*19.57f,1.92f,1.94f,slate,16);
            g.Tube(Up*19.57f,Up*20.87f,1.9f,.23f,scarlet,16);
            g.Tube(Up*20.74f,Up*22.9f,.1f,.06f,slate,6);
            if(id==0)
            {
                for(int j=0;j<4;j++)
                {
                    var p=Compass(j*PI*.5f);
                    g.Tube(p*1.8f+Up*18.33f,p*2.08f+Up*18.33f,.43f,.34f,cream,8);
                    g.Tube(p*2.08f+Up*18.33f,p*2.17f+Up*18.33f,.31f,.3f,gold,8);
                }
                for(int j=0;j<6;j++)
                    g.Box(V(0,.18f*j,-4.55f+j*.32f),V(1.91f,.3f,.38f),Stucco);
                g.Box(V(0,2.35f,-2.3f),V(1.35f,2.54f,.17f),Aegean);
                g.Arc(V(0,3.57f,-2.29f),.89f,.19f,.24f,0,PI,12,Stucco);
            }
            g.Tri(V(.08f,22.78f,0),V(2.58f,22.56f,.24f),V(.08f,22.08f,0),scarlet);
            g.Matrix=old;
        }

        void Turbine(Vector3 pos,float s,float yaw)
        {
            var old=g.Matrix;
            var rotation=Quaternion.Euler(0,yaw,0);
            g.At(pos,rotation,s);
            g.Tube(Up*-3,Up*5,3.3f,2.5f,scarlet,10);
            g.Tube(Up*4.9f,Up*7,2.88f,2.72f,slate,10);
            g.Tube(Up*7,Up*49,1.69f,.83f,cream,10);
            g.Box(V(0,49,1),V(2.18f,2.19f,5.7f),cream);
            g.Tube(V(0,49,-2.06f),V(0,49,-4.36f),1.57f,.14f,cream,10);
            var fan=new Geo();
            for(int i=0;i<3;i++)
            {
                var q=Quaternion.Euler(0,0,120*i);
                fan.Quad(q*V(-.41f,0,0),q*V(.47f,0,0),q*V(1.09f,6,0),q*V(-1.34f,6,0),cream);
                fan.Quad(q*V(-1.34f,6,0),q*V(1.09f,6,0),q*V(.22f,21,0),q*V(-.53f,21,0),cream);
                fan.Tri(q*V(-.53f,21,0),q*V(.22f,21,0),q*V(-.32f,24,0),scarlet);
            }
            var rotor=Attach(root,fan.Finish("Rotor"),paint).transform;
            rotor.SetPositionAndRotation(g.Matrix.MultiplyPoint3x4(V(0,49,-2.74f)),rotation);
            rotor.localScale=Vector3.one*s;
            rotors.Add(rotor); g.Matrix=old;
        }

        void Village(Vector3 pos,float scale,int n)
        {
            var old=g.Matrix;
            g.At(pos,Q,scale*.52f);
            for(int i=0;i<n;i++)
            {
                var p=Right*((i-(n-1)*.5f)*8.41f);
                g.Box(p-Up*1.4f,V(8.35f,3,8.24f),Stucco);
                AzureHouse(p,i%4);
            }
            g.Matrix=old;
        }

        void Yacht(Vector3 position,float scale,float yaw,int accent)
        {
            var m=new Geo();
            var cloth=Ink(accent);
            m.Oval(Vector3.zero,V(.84f,.49f,2.9f),cream,10,6);
            m.Oval(Up*.22f,V(.85f,.42f,2.95f),cloth,10,5);
            m.Tube(Up*.3f,Up*7.48f,.063f,.042f,slate,6);
            m.Tri(V(.04f,.94f,.16f),V(-.09f,7.26f,.13f),V(.18f,1.52f,2.36f),cream);
            m.Quad(V(.11f,1,-.05f),V(0,3.63f,-.06f),V(.16f,3.85f,-1.93f),V(.06f,.78f,-2.68f),cloth);
            m.Tri(V(0,3.68f,-.06f),V(0,7.39f,-.1f),V(.16f,3.93f,-1.92f),cream);
            var o=Attach(root,m.Finish("Sloop"),paint).transform;
            o.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0)); o.localScale=Vector3.one*scale;
            boats.Add(o); docks.Add(position);
        }

        void Birds(Vector3 anchor,float size,int count)
        {
            for(int i=0;i<count;i++)
            {
                var m=new Geo();
                for(int k=-1;k<=1;k+=2)
                {
                    m.Tri(V(0,0,.24f),V(k*.56f,.28f,0),V(k*.41f,.19f,-.27f),cream);
                    m.Tri(V(0,0,.24f),V(k*.41f,.19f,-.27f),V(0,0,-.12f),sand);
                    m.Tri(V(k*.56f,.28f,0),V(k*1.25f,.14f,-.51f),V(k*.41f,.19f,-.27f),slate);
                }
                var bird=Attach(root,m.Finish("Petrel"),paint).transform;
                bird.localScale=Vector3.one*size*R(.68f,1.24f);
                birdAnchors.Add(anchor+V(R(-8,8),R(-3,3),R(-4,4))*size);
                gulls.Add(bird);
            }
        }

        /// <summary>Build a deeply folded skyline. Sample a private seed so detail never moves a nearer landmark.</summary>
        void Ridge(Vector3 pos,float width,float height)
        {
            var old=g.Matrix;
            var rng=new Random(random.Next());
            float J(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
            // Retain the legacy coast's random sequence for the rest of this venue.
            for(int i=0;i<56;i++) random.Next();
            bool ice=id==2,mesa=id==4,caldera=id==1;
            g.At(pos,Quaternion.Euler(0,J(0,360),0));
            float crown=ice?.045f:mesa?.43f:caldera?.25f:id==0?.19f:.26f;
            float h=height*(id switch {0=>.71f,1=>.82f,2=>1.17f,3=>.57f,4=>1.04f,_=>.51f});
            float bias=J(-.21f,.21f),skew=J(-.19f,.19f),phase=J(0,Tau);
            var baseTone=Blend(cliff,Ink(0x172844),caldera?.64f:ice?.25f:.37f);
            var cap=ice?cream:caldera?Ink(0x9e5953):Blend(grass,rock,.42f);
            const int sides=19;
            var last=new Vector3[sides];
            var ring=new Vector3[sides];
            for(int layer=0;layer<5;layer++)
            {
                float rise=layer switch {0=>0,1=>.24f,2=>.54f,3=>.8f,_=>1};
                float radius=Lerp(1,crown,mesa?Pow(rise,2.3f):Sqrt(rise)*.46f+rise*.54f);
                for(int i=0;i<sides;i++)
                {
                    float a=i*Tau/sides;
                    float folded=.82f+.11f*Sin(a*3+phase)+.11f*Cos(a*8-phase);
                    float y=rise*h*(1+.08f*Sin(2*a+phase)+J(-.065f,.065f));
                    ring[i]=Compass(a)*(width*radius*folded*J(.93f,1.02f))+V(bias*rise*width,y-4,skew*rise*width);
                }
                if(layer>0)
                {
                    for(int i=0;i<sides;i++)
                    {
                        int k=(i+1)%sides;
                        float capLine=ice?.54f+.09f*Sin(i*2.67f):.82f;
                        var tone=Blend(baseTone,cap,SmoothStep(0,1,InverseLerp(capLine,1,rise)));
                        g.Tri(last[i],ring[i],last[k],Fade(tone,J(.71f,1.05f)));
                        g.Tri(last[k],ring[i],ring[k],Fade(tone,J(.78f,1.16f)));
                    }
                }
                (ring,last)=(last,ring);
            }
            var tip=V(bias*width,h*(caldera?.87f:ice?1.1f:1.02f)-4,skew*width);
            for(int i=0;i<sides;i++) g.Tri(last[i],tip,last[(i+1)%sides],Fade(cap,J(.75f,1.08f)));
            g.Matrix=old;
        }

        void Showcase()
        {
            if(id==1) { EmberShowcase();return; }
            if(id==2) { PolarShowcase();return; }
            if(id>=3) { LongShowcase();return; }
            for(int j=0;j<14;j++)
                Ridge(V(R(-410,410),0,R(410,660)),R(84,194),R(39,90));
            Island(V(-89,0,163),49,26,17,true,.49f);
            Island(V(-48,0,224),42,25,12,true,.34f);
            Island(V(2,0,192),39,11);
            Island(V(82,0,152),36,17,15);
            Island(V(52,0,64),19,7.5f,15,false,.55f);
            Lighthouse(V(52,6.73f,64),.81f);
            Turbine(V(-28,0,171),.41f,23);
            Turbine(V(-12,0,178),.51f,5);
            Turbine(V(4,0,183),.43f,-12);
            AzureTown(V(18,0,103),Quaternion.Euler(0,10,0),1.12f,true);
            Flush("White town");
            AzureLanding(V(-41,0,76),Quaternion.Euler(0,-32,0),.84f);
            Yacht(V(7,0,51),1.07f,65,0xf24a22);
            Yacht(V(13.2f,0,79),.88f,64,0x1964a3);
            Yacht(V(-11,0,47),.7f,-39,0xffbd42);
            Birds(V(8,10,38),.65f,6);
            Birds(V(-16,14,73),1.1f,7);
        }

        public void Tick(float time)
        {
            foreach(var drive in motion) drive(time);
            for(int i=0;i<rotors.Count;i++)
            {
                var f=rotors[i];
                var angles=f.localEulerAngles;
                f.localRotation=Quaternion.Euler(0,angles.y,i*89+time*(12+i%5));
            }
            for(int i=0;i<gulls.Count;i++)
            {
                float a=time*.31f+i*.43f;
                var p=birdAnchors[i];
                gulls[i].position=p+V(Sin(a)*9,Sin(a*2+i)*1.65f,Cos(a)*4);
                gulls[i].rotation=Quaternion.Euler(6*Cos(a*2),a*Rad2Deg+90,Sin(a*4)*19);
            }
            for(int i=0;i<boats.Count;i++)
            {
                var p=docks[i];
                boats[i].position=p+Up*course.Wave(p,time);
                boats[i].rotation=Quaternion.Euler(2*Sin(time+i),boats[i].eulerAngles.y,6*Sin(time*1.6f+i));
            }
        }

        public void Dispose()
        {
            root.gameObject.SetActive(false);
            if(mistMaterial) Object.Destroy(mistMaterial);
            if(venueLight) Object.Destroy(venueLight);
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)) Object.Destroy(f.sharedMesh);
            Object.Destroy(root.gameObject);
        }
    }
}
