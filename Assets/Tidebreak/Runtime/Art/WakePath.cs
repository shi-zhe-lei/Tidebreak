using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>One boat's water contacts. Fixed time samples keep old crests in place as the boat banks.</summary>
    internal sealed class WakePath
    {
        public const float Step=1f/48;
        const int Capacity=64;
        readonly Point[] history=new Point[Capacity];
        int latest,ticks;
        float start,lastWet=float.NegativeInfinity;
        public bool Active=>Count>0 && Head.Time-lastWet<=1.10f;
        public int Count {get;private set;}
        public Point Head {get;private set;}

        public struct Point
        {
            public Vector3 Center,Across;
            public Vector2 Contact;
            public float Time,Metres,Drive;
        }

        public void Clear() { Count=0; Head=default; }

        static Point Between(Point a,Point b,float time)
        {
            float u=InverseLerp(a.Time,b.Time,time);
            return new Point {
                Time=time,Center=Vector3.LerpUnclamped(a.Center,b.Center,u),
                Across=Vector3.LerpUnclamped(a.Across,b.Across,u).normalized,
                Contact=Vector2.LerpUnclamped(a.Contact,b.Contact,u),
                Drive=LerpUnclamped(a.Drive,b.Drive,u),Metres=LerpUnclamped(a.Metres,b.Metres,u)
            };
        }

        /// <summary>A seek, teleport or new heat cannot draw a connecting streak. Pausing adds no samples.</summary>
        public void Observe(float time,Vector3 center,Vector3 across,Vector2 contact,float drive)
        {
            var next=new Point {Time=time,Center=center,Across=across,Contact=contact,Drive=drive};
            float dt=time-Head.Time,delta=Vector3.Distance(center,Head.Center);
            if(Count==0 || dt<-.01f || dt>.25f || delta>4+145*Max(0,dt))
            {
                latest=ticks=0; Count=1; start=time;
                lastWet=contact.sqrMagnitude>0?time:float.NegativeInfinity;
                history[0]=Head=next;
                return;
            }
            if(dt<=0) return;
            if(contact.sqrMagnitude>0) lastWet=time;
            next.Metres=Head.Metres+delta;
            while(start+(ticks+1)*Step<=time)
            {
                latest=(latest+1)%Capacity;
                history[latest]=Between(Head,next,start+(++ticks)*Step);
                Count=Min(Count+1,Capacity);
            }
            Head=next;
        }

        /// <summary>Read backwards from the last completed tick, independent of display refresh rate.</summary>
        internal Point Tick(int back)=>history[(latest-back+Capacity)%Capacity];

        /// <summary>15 poses at 32 Hz cover the longest spray flight. Missing history carries zero contact.</summary>
        internal void SpraySamples(Vector3 travel,Vector4[] positions,Vector4[] contacts)
        {
            for(int i=0;i<positions.Length;i++)
            {
                bool valid=TrySample(i/32f,out var p);
                if(!valid && Count>0) p=Tick(Count-1);
                positions[i]=new Vector4(p.Center.x-travel.x,p.Center.z-travel.z,p.Across.x,p.Across.z);
                contacts[i]=valid?new Vector4(p.Contact.x,p.Contact.y,p.Drive,1):Vector4.zero;
            }
        }

        /// <summary>Airborne droplets originate from the contact at emission time, including on a bend.</summary>
        public bool TrySample(float age,out Point point)
        {
            point=default;
            float time=Head.Time-age;
            if(Count==0 || age<0 || time<Tick(Count-1).Time) return false;
            var recent=Tick(0);
            if(time>=recent.Time)
                point=age==0?Head:Between(recent,Head,time);
            else
            {
                int i=Min(FloorToInt((recent.Time-time)/Step),Count-2);
                point=Between(Tick(i+1),Tick(i),time);
            }
            return true;
        }
    }
}
