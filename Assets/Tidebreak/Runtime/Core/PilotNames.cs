using System;
using System.Text;

namespace Tidebreak
{
    /// <summary>Display names only. Authorization, seat ownership and scoring never depend on a label.</summary>
    internal sealed class PilotNames
    {
        internal readonly string[] Slots=new string[SeatGrid.Capacity];
        readonly string[] labels=new string[SeatGrid.Capacity];
        readonly string[] compact=new string[SeatGrid.Capacity];

        /// <summary>Drop domain and email suffixes, control/bidi characters and markup. Bound the wire size.</summary>
        internal static string Clean(string value)
        {
            if(string.IsNullOrEmpty(value) || value.Length>256) return "";
            int start=Math.Max(value.LastIndexOf('\\'),value.LastIndexOf('/'))+1;
            var text=new StringBuilder(16);
            bool space=false;
            for(int i=start;i<value.Length && text.Length<16;i++)
            {
                char c=value[i];
                if(c=='@') break;
                if(char.IsWhiteSpace(c)) {space=text.Length>0;continue;}
                if(!(char.IsLetterOrDigit(c) || c=='-' || c=='_' || c=='.' || c=='\'' || c=='·')) continue;
                if(space)
                {
                    if(text.Length>=15) break;
                    text.Append(' ');space=false;
                }
                text.Append(c);
            }
            string result=text.ToString();
            // Reserve the physical fallback and computer labels, including case variants.
            if(result.Length is 2 or 3 && result[result.Length-1] is >= '1' and <= '6' &&
                (result.Length==2?result.StartsWith("P",StringComparison.OrdinalIgnoreCase):
                    result.StartsWith("AI",StringComparison.OrdinalIgnoreCase))) return "";
            return result;
        }

        /// <summary>Index by physical seat even on sparse team grids. Keep the finish lineup across departures.</summary>
        internal PilotNames(SeatGrid grid,string[] slots)
        {
            for(int i=0;i<Slots.Length;i++)
                Slots[i]=grid.Occupied(i) && !grid.Cpu(i) && i<(slots?.Length??0)?Clean(slots[i]):"";
            for(int i=0;i<Slots.Length;i++)
            {
                string name=Slots[i];
                if(name=="") continue;
                string suffix=" #"+(i+1);
                bool duplicate=false;
                for(int j=0;j<Slots.Length;j++)
                    if(j!=i && string.Equals(name,Slots[j],StringComparison.OrdinalIgnoreCase)) duplicate=true;
                labels[i]=duplicate?name+suffix:name;
                int units=0,length=0;
                while(length<name.Length && (units+=name[length]>127?2:1)<=8) length++;
                compact[i]=length<name.Length?name.Substring(0,length)+"…"+(i+1):labels[i];
            }
        }

        internal string Label(int slot,bool brief=false)=>brief?compact[slot]:labels[slot];
    }
}
