using System.Globalization;
using UnityEngine;

namespace Tidebreak
{
    /// <summary>Each course has a pre-recorded two-lap pacer. Loading a race never has to simulate it.</summary>
    internal static class ReferenceGhost
    {
        /// <summary>Use the built-in recording only when no usable local ghost was selected.</summary>
        internal static Replay Load(Course track)
        {
            var file=Resources.Load<TextAsset>("ReferenceGhost");
            return file==null?null:Read(track,file.text);
        }

        /// <summary>Each indexed row contains the course id, lap length, finish time and packed 10 Hz tape.</summary>
        internal static Replay Read(Course track,string data)
        {
            if(track==null || string.IsNullOrEmpty(data)) return null;
            // Skip other courses without copying their Base64 payloads.
            int start=0;
            for(int i=0;i<track.Id;i++)
            {
                start=data.IndexOf('\n',start)+1;
                if(start==0) return null;
            }
            int end=data.IndexOf('\n',start);
            if(end<0) end=data.Length;
            if(end>start && data[end-1]=='\r') end--;
            if(end-start>160_064) return null;
            string[] fields=data.Substring(start,end-start).Split('|');
            var culture=CultureInfo.InvariantCulture;
            if(fields.Length!=4 ||
               !int.TryParse(fields[0],NumberStyles.None,culture,out int id) || id!=track.Id ||
               !int.TryParse(fields[1],NumberStyles.None,culture,out int length) || length!=track.Length ||
               !float.TryParse(fields[2],NumberStyles.Float,culture,out float finish) ||
               !(finish>0 && finish<1_500)) return null;
            var tape=Replay.Unpack(fields[3],length);
            return tape!=null && tape.BindFinish(finish)?tape:null;
        }
    }
}
