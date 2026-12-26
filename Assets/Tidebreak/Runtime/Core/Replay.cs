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

        public void Record(Pilot p) => samples.Add(new Vector4(p.S,p.X,p.H,p.Steer));

        /// <summary>Interpolate in unwrapped course coordinates so the lap seam is continuous.</summary>
        public bool Sample(float seconds,out Vector4 pose)
        {
            float frame=seconds*10;
            int i=Mathf.FloorToInt(frame);
            if(i<0 || i+1>=Count) { pose=default; return false; }
            pose=Vector4.LerpUnclamped(samples[i],samples[i+1],frame-i);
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
                if(p.x<last || p.x-last>14 || Mathf.Abs(p.y)>17 || Mathf.Abs(p.w)>1) return null;
                replay.samples.Add(p);
                last=p.x;
            }
            return Mathf.Abs(last-Race.Laps*courseMetres)<.2f ? replay : null;
        }
    }
}
