using System;
using UnityEngine;

namespace Tidebreak
{
    internal enum NameIssue { None, Length, Symbols, Reserved, MissingGlyph }

    /// <summary>Names belong to the local pilot, never to portable settings or a shared phone profile.</summary>
    internal sealed class LanNickname
    {
        internal const int Limit=16;
        const int BufferLimit=64;
        readonly string key;
        public string Value {get;private set;}="";
        public string Draft {get;private set;}="";
        public int Caret {get;private set;}
        public bool Selected {get;private set;}
        public bool Editing {get;private set;}
        public bool Chosen {get;private set;}

        // A null key keeps diagnostics and tests entirely separate from player data.
        public LanNickname(string key="tb.lan.nickname.v1")
        {
            this.key=key;
            if(key==null || !PlayerPrefs.HasKey(key)) return;
            if(Check(PlayerPrefs.GetString(key),out string value)!=NameIssue.None) return;
            Value=value;Chosen=true;
        }

        /// <summary>Reject unsupported input instead of silently sending a different or default name.</summary>
        internal static NameIssue Check(string input,out string name)
        {
            name="";
            if(string.IsNullOrEmpty(input)) return NameIssue.None;
            if(input.Length>BufferLimit) return NameIssue.Length;
            var text=input.Trim(' ');
            if(text.Length==0) return NameIssue.None;
            if(text.Length>Limit) return NameIssue.Length;
            bool hasLetter=false;
            foreach(char ch in text)
            {
                if(char.IsLetterOrDigit(ch)) hasLetter=true;
                else if(" _-.'·".IndexOf(ch)<0) return NameIssue.Symbols;
            }
            if(!hasLetter) return NameIssue.Symbols;
            name=PilotNames.Clean(text);
            return name.Length==0?NameIssue.Reserved:NameIssue.None;
        }

        public void Begin()
        {
            Editing=true;
            Replace(Value);
            SelectAll();
        }

        public void SelectAll() { Selected=Draft.Length>0;Caret=Draft.Length; }
        public void Move(int index) { Selected=false;Caret=Math.Clamp(index,0,Draft.Length); }
        public void Replace(string text)
        {
            Draft=text??"";
            if(Draft.Length>BufferLimit) Draft=Draft.Substring(0,BufferLimit);
            Move(Draft.Length);
        }

        public void Insert(string text)
        {
            if(string.IsNullOrEmpty(text)) return;
            if(Selected) Replace("");
            int length=Math.Min(text.Length,BufferLimit-Draft.Length);
            Draft=Draft.Insert(Caret,text.Substring(0,length));
            Move(Caret+length);
        }

        public void Erase(bool backward)
        {
            if(Selected) { Replace("");return; }
            int at=Caret-(backward?1:0);
            if(at<0 || at>=Draft.Length) return;
            int count=1;
            if(char.IsLowSurrogate(Draft[at]) && at>0 && char.IsHighSurrogate(Draft[at-1])) {at--;count=2;}
            else if(char.IsSurrogatePair(Draft,at)) count=2;
            Draft=Draft.Remove(at,count);
            Move(at);
        }

        public void Cancel()
        {
            Editing=false;
            Replace("");
        }

        public bool Commit()
        {
            if(!Editing || Check(Draft,out string next)!=NameIssue.None) return false;
            if(key!=null)
            {
                // An explicitly empty choice also remembers that the first Web invitation was acknowledged.
                PlayerPrefs.SetString(key,next);
                PlayerPrefs.Save();
            }
            Value=next;Chosen=true;
            Cancel();
            return true;
        }
    }
}
