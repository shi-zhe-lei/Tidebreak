using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tidebreak
{
    /// <summary>One optional listening passage per coast. Missing it changes the transcript, never access to the next chapter.</summary>
    public sealed class Story
    {
        public const float Duration=6f;
        public readonly float Start,End;
        public readonly int Chapter;
        public float HeardTime {get;private set;}
        public bool Heard {get;private set;}
        public float Remaining {get;private set;}
        public static readonly float[] Position={.35f,.51f,.67f};

        public Story(Course course)
        {
            Chapter=course.Id;
            Start=course.Length*Position[Chapter];
            End=Start+235;
        }

        /// <summary>Coast by releasing the accelerator anywhere in the marked corridor.</summary>
        public bool Listen(Pilot p,Controls input)
        {
            if(Heard) return false;
            if(p.S>=Start && p.S<=End && !input.Throttle && !input.Boost && p.H<.6f)
                HeardTime+=Race.Step;
            if(HeardTime<.94f) return false;
            Heard=true; Remaining=5.5f;
            return true;
        }

        public void Advance(float dt)=>Remaining=Mathf.Max(0,Remaining-dt);

        public static string Title(int part,bool en)=>part switch
        {
            0=>en?"A DENTED CUP":"缺口杯",
            1=>en?"TABLE FOR TWO":"多留两份",
            _=>en?"ON AIR":"正在播出"
        };

        public static string[] Intro(int part,bool en)=>part switch {
            0=>en?new[]{"Six seconds are missing from the first race tape.","The timekeeper left a note. “Don't fix it.","Go listen at the cape.”"}:
                new[]{"首届比赛的录音，正好缺了六秒。","老计时员寄来一张便条。","「别补。你去晴岬听听。」"},
            1=>en?new[]{"The mechanic knows that sound.","“The shop across the strait used to ask","if we wanted lunch. Listen for our answer.”"}:
                new[]{"修船师傅一听就笑了。","「小卖部敲杯子，是问我们留不留饭。","你去海峡那头，听听我们怎么回。」"},
            _=>en?new[]{"“Everybody wanted a turn on the race radio.","I kept the broadcast live and stopped the tape.","Six seconds, just for us.”  — The timekeeper"}:
                new[]{"「后来，岛上人人都想借赛场的喇叭捎句话。","我没关广播，只把录音停了六秒。","那是我们岛上的私事。」  —— 老计时员"}
        };

        public static string[] Clue(int part,bool heard,bool en)=>part switch {
            0=>en?new[]{heard?"Two taps on enamel. Then the gulls.":"The shopkeeper plays back the two taps.","A cup with a chip in its rim."}:
                new[]{heard?"叮，叮。两声搪瓷杯响，接着是海鸥。":"回到岸上，店主又敲了两下给你听。","小卖部的窗台上，放着一只缺口杯。"},
            1=>en?new[]{heard?"Three knocks on a steel hull.":"At the pier, the mechanic knocks three times.","“Save us two. One with no onions.”"}:
                new[]{heard?"扳手敲了三下船壳。":"师傅在码头补敲了三下船壳。","「留两份。有一份不放葱。」"},
            _=>en?new[]{heard?"The switch clicks. The channel is yours.":"The timekeeper hands you the microphone.","Leave a rhythm, or leave the silence."}:
                new[]{heard?"咔嗒。老计时员按下了开关。":"靠岸时，老计时员把话筒递给你。","「今年这六秒，给你。」"}
        };
    }

    /// <summary>A six-second tap pattern. Stores timing only, never microphone data.</summary>
    public sealed class Reply
    {
        public readonly List<float> Beats=new();
        public float Clock {get;private set;}
        public bool Complete=>Clock>=Story.Duration;
        public bool Tap()
        {
            if(Complete || (Beats.Count>0 && Clock-Beats[Beats.Count-1]<.1f)) return false;
            Beats.Add(Clock); return true;
        }
        public void Tick(float dt)=>Clock=Mathf.Min(Story.Duration,Clock+dt);
        public string Save()=>string.Join(",",Beats.ConvertAll(t=>Mathf.Clamp(Mathf.RoundToInt(t*1_000),0,5_999).ToString()));
        public static float[] Read(string text)
        {
            if(string.IsNullOrWhiteSpace(text)||text.Length>420) return Array.Empty<float>();
            var result=new List<float>();
            foreach(var item in text.Split(','))
                if(int.TryParse(item,out int t) && t>=0 && t<6_000 && result.Count<60) result.Add(t*.001f);
            return result.ToArray();
        }
    }
}
