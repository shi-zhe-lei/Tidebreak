#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Tidebreak
{
    /// <summary>Windows standalone preferences live under the publisher name. Import only this game's known keys.</summary>
    internal static class LegacyPrefs
    {
        const string OldLocation=@"Software\Tideline Team\TIDEBREAK";
        const string Imported="tb.settings.publisher.v1";
        const int Binary=3,ReadValue=1;

        [DllImport("advapi32.dll",CharSet=CharSet.Unicode)]
        static extern int RegOpenKeyEx(IntPtr root,string path,int reserved,int access,out IntPtr handle);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode)]
        static extern int RegQueryValueEx(IntPtr key,string name,IntPtr reserved,out int type,[Out] byte[] data,ref int size);
        [DllImport("advapi32.dll")]
        static extern int RegCloseKey(IntPtr handle);

        internal static string WindowsKey(string name)
        {
            uint suffix=5381;
            foreach(char c in name) suffix=unchecked(suffix*33)^c;
            return name+"_h"+suffix;
        }

        internal static bool Time(byte[] bytes,out float seconds)
        {
            seconds=bytes.Length==8?(float)BitConverter.ToDouble(bytes,0):
                bytes.Length==4?BitConverter.ToSingle(bytes,0):0;
            return seconds>0 && !float.IsInfinity(seconds);
        }

        /// <summary>Never modify the old profile or replace an entry already saved under the new byline.</summary>
        internal static void Import()
        {
            if(Application.isEditor || Application.isBatchMode || PlayerPrefs.HasKey(Imported)) return;
            int status=RegOpenKeyEx(new IntPtr(unchecked((int)0x80000001)),OldLocation,0,ReadValue,out var handle);
            if(status==0)
            {
                try
                {
                    void Copy(string name,bool clock=false)
                    {
                        if(PlayerPrefs.HasKey(name)) return;
                        string key=WindowsKey(name);
                        int size=0;
                        if(RegQueryValueEx(handle,key,IntPtr.Zero,out int type,null,ref size)!=0 ||
                           size<=0 || size>1_048_576 || (clock?type!=4 && type!=11:type!=Binary)) return;
                        var bytes=new byte[size];
                        if(RegQueryValueEx(handle,key,IntPtr.Zero,out _,bytes,ref size)!=0 || size!=bytes.Length) return;
                        if(!clock) PlayerPrefs.SetString(name,Encoding.UTF8.GetString(bytes).TrimEnd('\0'));
                        else if(Time(bytes,out float seconds)) PlayerPrefs.SetFloat(name,seconds);
                    }
                    Copy(Preferences.Key);
                    for(int n=0;n<3;n++) Copy(MobileProfile.SlotPrefix+n);
                    foreach(var pool in new[]{Mode.TimeTrial,Mode.Sprint})
                        for(int course=0;course<CourseSpec.Count;course++)
                        {
                            Copy(RegattaRun.RecordKey(pool,course),true);
                            string tape=GhostRecords.Key(pool,course);
                            Copy(tape);
                            Copy(tape+".time",true);
                        }
                }
                finally { RegCloseKey(handle); }
            }
            else if(status!=2) { Debug.LogWarning("Cannot read prior game preferences. Will retry on next start.");return; }
            PlayerPrefs.SetInt(Imported,1);
            PlayerPrefs.Save();
        }
    }
}
#endif
