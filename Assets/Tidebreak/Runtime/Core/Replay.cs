using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Tidebreak
{
    /// <summary>Compact 10 Hz ghost independent of quality, render clock and view. No input recordings.</summary>
    public sealed class Replay
    {
        readonly List<Vector4> samples=new(2_048);
        public int Count=>samples.Count;
        float exactFinish;
        public float Finish=>exactFinish>0?exactFinish:Mathf.Max(0,Count-1)*.1f;

        /// <summary>The last recorded interval may be shorter than 100 ms. Reject a time from another recording.</summary>
        internal bool BindFinish(float seconds)
        {
            if(Count<2 || !(seconds>(Count-2)*.1f && seconds<=(Count-1)*.1f+.001f)) return false;
            exactFinish=seconds;
            return true;
        }

        /// <summary>Find when the ghost reached the same unwrapped distance, including the fractional finish.</summary>
        internal float TimeAt(float metres)
        {
            if(Count<2 || metres<=0) return 0;
            int a=0,b=Count-1;
            if(metres>=samples[b].x) return Finish;
            while(b-a>1)
            {
                int mid=(a+b)/2;
                if(samples[mid].x<metres) a=mid; else b=mid;
            }
            float fraction=Mathf.InverseLerp(samples[a].x,samples[b].x,metres);
            return Mathf.Lerp(a*.1f,b==Count-1?Finish:b*.1f,fraction);
        }

        public void Record(Pilot p) => samples.Add(new Vector4(p.S,p.X,p.H,p.Steer));

        /// <summary>Interpolate in unwrapped course coordinates so the lap seam is continuous.</summary>
        public bool Sample(float seconds,out Vector4 pose)
        {
            if(Count<2 || !(seconds>=0 && seconds<Finish)) { pose=default; return false; }
            float frame=seconds*10;
            int i=Mathf.Min(Mathf.FloorToInt(frame),Count-2);
            float f=i==Count-2?Mathf.InverseLerp(i*.1f,Finish,seconds):frame-i;
            pose=Vector4.LerpUnclamped(samples[i],samples[i+1],f);
            return true;
        }

        /// <summary>Store decimetres along the course and centimetres across it.</summary>
        public string Pack()
        {
            using var memory=new MemoryStream(Count*8);
            using var bytes=new BinaryWriter(memory);
            foreach(var point in samples)
            {
                bytes.Write(Mathf.RoundToInt(point.x*10));
                bytes.Write((short)Mathf.RoundToInt(point.y*100));
                bytes.Write((byte)Mathf.Clamp(Mathf.RoundToInt(point.z*32),0,255));
                bytes.Write((sbyte)Mathf.Clamp(Mathf.RoundToInt(point.w*120),-120,120));
            }
            return Convert.ToBase64String(memory.ToArray());
        }

        /// <summary>Ignore a damaged optional ghost without invalidating unrelated settings and times.</summary>
        public static Replay Unpack(string text,int courseMetres)
        {
            if(string.IsNullOrEmpty(text) || text.Length>160_000) return null;
            byte[] data;
            try { data=Convert.FromBase64String(text); }
            catch(FormatException) { return null; }
            if(data.Length<16 || data.Length%8!=0) return null;
            var replay=new Replay();
            using var reader=new BinaryReader(new MemoryStream(data));
            float last=0;
            for(int i=0;i<data.Length;i+=8)
            {
                var p=new Vector4(reader.ReadInt32()*.1f,reader.ReadInt16()*.01f,reader.ReadByte()/32f,reader.ReadSByte()/120f);
                if(i==0 && p.x!=0 || p.x<last || p.x-last>14 || Mathf.Abs(p.y)>17 || Mathf.Abs(p.w)>1) return null;
                replay.samples.Add(p);
                last=p.x;
            }
            return Mathf.Abs(last-Race.Laps*courseMetres)<.2f ? replay : null;
        }
    }
}
