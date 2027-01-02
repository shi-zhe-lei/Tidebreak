using UnityEngine;

namespace Tidebreak
{
    /// <summary>Record times and racing lines have separate lifetimes. A pre-1.5 PB may have no line at all.</summary>
    internal class GhostRecords
    {
        internal static readonly GhostRecords Local=new();
        internal static bool Allowed(Mode mode)=>mode==Mode.Sprint || mode==Mode.Cup || mode==Mode.TimeTrial;

        /// <summary>Keep records for the original Ember and Polar routes intact but out of the new races.</summary>
        internal static string LayoutKey(int id)=>id==1 || id==2?id+".r2":id.ToString();

        // Times and recordings share a layout revision. Cups use the sprint pool.
        internal static string Key(Mode mode,int id)=>(mode==Mode.TimeTrial?"tb.ghost.v1.":"tb.ghost.race.v1.")+LayoutKey(id);
        protected virtual string ReadLine(string key)=>PlayerPrefs.GetString(key,"");
        protected virtual float ReadTime(string key)=>PlayerPrefs.GetFloat(key,0);
        protected virtual void WriteLine(string key,string line)=>PlayerPrefs.SetString(key,line);
        protected virtual void WriteTime(string key,float seconds)=>PlayerPrefs.SetFloat(key,seconds);
        protected virtual void Flush()=>PlayerPrefs.Save();

        /// <summary>Use the exact finish when available, falling back to a compatible legacy time.</summary>
        internal Replay Load(Mode mode,Course track)
        {
            if(!Allowed(mode)) return null;
            string key=Key(mode,track.Id);
            var tape=Replay.Unpack(ReadLine(key),track.Length);
            if(tape==null) return null;
            if(!tape.BindFinish(ReadTime(key+".time")))
                tape.BindFinish(ReadTime(RegattaRun.RecordKey(mode,track.Id)));
            return tape;
        }

        /// <summary>Save the fastest usable line independently of the numeric record and the visibility setting.</summary>
        internal bool Post(Race race,out bool updated)
        {
            updated=false;
            if(!Allowed(race.Mode) || !race.Finished || race.Assisted || !(race.Me.Finish>0)) return false;
            int id=race.Track.Id;
            float time=race.Me.Finish;
            string score=RegattaRun.RecordKey(race.Mode,id);
            float best=ReadTime(score);
            bool record=!(best>0) || time<best;
            var old=Load(race.Mode,race.Track);
            if(record) WriteTime(score,time);
            if((old==null || time<old.Finish) && race.Tape.Count<=15_000)
            {
                string data=race.Tape.Pack();
                // Never replace a readable ghost with an invalid recording, even after a very long heat.
                var check=Replay.Unpack(data,race.Track.Length);
                if(check!=null && check.BindFinish(time))
                {
                    string key=Key(race.Mode,id);
                    try
                    {
                        WriteLine(key,data);
                        WriteTime(key+".time",time);
                        updated=true;
                    }
                    catch(PlayerPrefsException)
                    {
                        // Web player storage may be full. Keep the small numeric record and the rest of the profile.
                        Debug.LogWarning("Tidebreak could not store this ghost in local preferences.");
                    }
                }
            }
            if(record || updated) Flush();
            return record;
        }
    }
}
