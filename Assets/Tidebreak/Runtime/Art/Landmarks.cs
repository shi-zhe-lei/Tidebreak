using System;
using System.Collections.Generic;
using UnityEngine;
using static Tidebreak.Geo;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    internal sealed partial class Coast
    {
        readonly List<Action<float>> motion=new();
        readonly List<(Vector3 point,float radius)> footprints=new();
        readonly Color32 signal=Ink(0xff6330,Coat),marine=Ink(0x124069,Coat),ink=Ink(0x10253b);
        readonly Color32 pink=Ink(0xff4688,Glow),blue=Ink(0x3c93ff,Glow),violet=Ink(0xa052ff,Glow);

        Transform Moving(Geo part,string name,Vector3 point,Quaternion attitude,float scale=1)
        {
            var mesh=part.Finish(name);
            var obj=Attach(root,mesh,paint).transform;
            obj.SetPositionAndRotation(point,attitude);
            obj.localScale=Vector3.one*scale;
#if !UNITY_EDITOR
            mesh.UploadMeshData(true);
#endif
            return obj;
        }

        /// <summary>Check an oriented footprint along its full length so the bow of a long ship clears bends.</summary>
        bool Berth(RouteFrame frame,float halfBeam,float halfLength)
        {
            float r=course.Width+4;
            for(int i=0;i<course.Length;i+=5)
            {
                var v=course.Path[i]-frame.Pos;
                float x=Max(0,Abs(Vector3.Dot(v,frame.Right))-halfBeam);
                float z=Max(0,Abs(Vector3.Dot(v,frame.Forward))-halfLength);
                if(x*x+z*z<r*r) return false;
            }
            return true;
        }

        /// <summary>Keep hilltops, house foundations and the far skyline distinct across adjacent hairpins.</summary>
        bool Reserve(Vector3 p,float radius)
        {
            if(!Clear(p,radius)) return false;
            foreach(var item in footprints)
            {
                float r=item.radius+radius;
                if((item.point-p).sqrMagnitude<r*r) return false;
            }
            footprints.Add((p,radius));
            return true;
        }

        void LongCoast()
        {
            if(id==3) WorkingPort();
            if(id==4) RiverGorge();
            if(id==5) NightCity();
            Flush("Waterfront");
        }

        /// <summary>Identify the selected venue from the waterline, including while painting the hull.</summary>
        void LongShowcase()
        {
            if(id==3)
            {
                for(int j=0;j<9;j++) Ridge(V(-400+j*100,0,R(380,650)),R(106,186),R(40,83));
                Freighter(V(10,0,121),Quaternion.Euler(0,-105,0),.76f);
                for(int i=-1;i<3;i++)
                    Pier(V(54*i+6,0,167),Quaternion.Euler(0,-90,0),.58f,i==0?1:0);
                Tug(V(34,0,67),Quaternion.Euler(0,-122,0),.77f);
                Plane(V(-9,13,92),.72f,41,0);
                Birds(V(7,8,47),.71f,6);
            }
            else if(id==4)
            {
                for(int j=0;j<11;j++) Karst(V(-319+j*64,0,R(228,365)),R(34,65),R(38,121),false);
                Fall(V(42,0,133),Quaternion.Euler(0,18,0),.687f);
                Fall(V(-55,0,146),Quaternion.Euler(0,-34,0),1.04f);
                Karst(V(73,0,73),29,42,true);
                Karst(V(-1,0,148),17,15,true);
                TeaHouse(V(-1,14,148),.86f);
                Ropeway(V(10,0,171),Q,.7f);
                FernBank(V(55,0,76),Quaternion.Euler(0,31,0),1.123f);
                Yacht(V(25,0,71),.71f,-105,0xf34729);
                Birds(V(8,9,59),.87f,6);
            }
            else
            {
                for(int j=-7;j<=7;j++)
                    Tower(V(36*j,0,R(220,295)),R(16,32),R(27,106),j+7);
                Beacon(V(-13,0,248),Q,.58f);
                Wheel(V(33,0,138),Quaternion.Euler(0,19,0),.48f);
                Metro(V(0,0,173),Quaternion.Euler(0,-8,0),.63f);
                for(int k=-1;k<=1;k+=2)
                    Promenade(V(68*k,0,92),Quaternion.Euler(0,k>0?-43:146,0),.66f,false);
                Yacht(V(-12,0,60),.67f,-40,0xdd3475);
            }
        }

        /// <summary>Place signature crossings using the same arc distances as the timing lines and HUD.</summary>
        void Landmarks()
        {
            if(id<3)
            {
                var p=course.Frame(id==0?381:id==1?1_860:762);
                if(id==0) Plane(p.Pos+Up*49,1.25f,81,-1.6f);
                else if(id==1) Metro(p.Pos,p.Rotation,1);
                else
                {
                    var station=course.Frame(120,-49);
                    if(Berth(station,15,25)) Observatory(station.Pos,station.Rotation);
                }
                return;
            }
            int j=0;
            foreach(float fraction in course.Spec.Bridges)
            {
                var p=course.Frame(fraction*course.Length);
                if(id==3) CraneBridge(p,j);
                if(id==4)
                {
                    if(j%2==0) Ropeway(p.Pos,p.Rotation,1);
                    else Footbridge(p);
                }
                if(id==5)
                {
                    if(j%3==1) Metro(p.Pos,p.Rotation,1);
                    else Skywalk(p,j);
                }
                j++;
                Flush("Crossing "+j);
            }
        }

        /// <summary>Floatplane with twin pontoons, braced gull wings and a spinning propeller.</summary>
        void Plane(Vector3 centre,float scale,float direction,float phase)
        {
            var m=new Geo();
            m.Oval(V(0,0,.7f),V(.96f,.93f,4.31f),cream,12,7);
            m.Oval(V(0,.66f,.91f),V(.78f,.71f,1.64f),glass);
            m.Tube(V(0,0,-2),V(0,.39f,-6),.76f,.22f,signal,10);
            m.Box(V(0,.49f,-5.32f),V(4.18f,.16f,1.14f),cream);
            m.Quad(V(0,.37f,-5.7f),V(0,2.32f,-6.2f),V(0,2.26f,-5.45f),V(0,.37f,-4),signal);
            for(int k=-1;k<=1;k+=2)
            {
                m.Beam(V(0,1.39f,.7f),V(8*k,1.7f,.58f),2,.223f,cream);
                m.Box(V(k*7.7f,1.72f,.6f),V(.87f,.247f,2.01f),signal);
                m.Beam(V(.57f*k,-.52f,1),V(4.8f*k,1.52f,.52f),.089f,.104f,marine);
                for(int j=-1;j<=1;j+=2)
                    m.Beam(V(.5f*k,-.31f,1.43f*j),V(1.63f*k,-1.66f,1.66f*j),.13f,.14f,slate);
                m.Oval(V(k*1.63f,-1.74f,.48f),V(.382f,.37f,3.68f),signal,8,5);
                m.Oval(V(k*8.15f,1.71f,.31f),V(.13f,.13f,.19f),k<0?barrel:mint,6,4);
            }
            m.Tube(V(0,0,3.28f),V(0,0,4.83f),.85f,.57f,signal,12);
            m.Tube(V(0,0,4.82f),V(0,0,5.41f),.33f,.05f,slate,8);
            var hull=Moving(m,"Patrol floatplane",centre,Q,scale);
            m.Clear();
            for(int j=0;j<3;j++)
            {
                var q=Quaternion.Euler(0,0,120*j);
                m.Box(q*Up*.93f,V(.15f,1.79f,.077f),slate,q);
                m.Box(q*Up*1.81f,V(.15f,.23f,.08f),gold,q);
            }
            var rotor=Moving(m,"Propeller",Vector3.zero,Q);
            rotor.SetParent(hull,false);rotor.localPosition=Fwd*4.92f;
            motion.Add(t=>{
                float a=t*.173f+phase;
                var pose=Quaternion.Euler(0,direction,0);
                var path=V(152*Sin(a),9*Sin(a*.91f),91*(1-Cos(a)));
                hull.SetPositionAndRotation(centre+pose*path*scale,pose*Quaternion.LookRotation(V(152*Cos(a),7*Cos(a),91*Sin(a)))*Quaternion.Euler(0,0,-19));
                rotor.localRotation=Quaternion.Euler(0,0,t*1_530);
            });
        }

        /// <summary>Counterweighted polar research antenna on a pile foundation.</summary>
        void Observatory(Vector3 point,Quaternion rotation)
        {
            g.At(point,rotation);
            g.Box(Up*2,V(28,7,38),rock);
            g.Box(Up*7,V(17,6,21),signal);
            g.Box(Up*9,V(18,1.41f,21.4f),glass);
            g.Box(Up*10,V(19,.83f,22),cream);
            g.Tube(Up*10,Up*20,4,2.3f,slate);
            var m=new Geo();
            for(int j=0;j<24;j++)
            {
                var a=Compass(j*Tau/24); var b=Compass((j+1)*Tau/24);
                m.Tri(Vector3.zero,a*5+Up,b*5+Up,cream);
                m.Quad(a*5+Up,b*5+Up,b*11+Up*4,a*11+Up*4,j%2==0?cream:rock);
                m.Beam(a*11+Up*4,b*11+Up*4,.23f,.23f,mint);
                if(j%6==0) m.Beam(a*11+Up*4,Up*10,.16f,.16f,slate);
            }
            m.Tube(Up*9.36f,Up*10.65f,.88f,.86f,barrel);
            var dish=Moving(m,"Radio observatory",point+Up*20,rotation);
            motion.Add(t=>dish.rotation=rotation*Quaternion.Euler(0,115+64*Sin(t*.27f),0)*Quaternion.Euler(44,0,0));
        }
    }
}
