#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Tidebreak
{
    public sealed partial class Regatta
    {
        bool recording;
        float inspectionDrift;

        /// <summary>
        /// Record a deterministic reel of real play at 60 fps. Every shot passes through
        /// the regular 120 Hz controller and camera. Leave real-time performance counters out of the film.
        /// </summary>
        IEnumerator RecordPreview(string folder)
        {
            var path=Path.Combine(folder,"frames.rgb");
            using var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.Read,262_144);
            using var sound=new StreamWriter(Path.Combine(folder,"cues.csv"));
            sound.WriteLine("frame,view,speed,height,boost,signal");
            AudioListener.pause=true;
            Time.captureFramerate=60;
            int width=surface.width,height=surface.height;
            var buffer=new Texture2D(width,height,TextureFormat.RGB24,false);
            var pixels=new byte[width*height*3];
            prefs.Quality=3;prefs.Hint=false;prefs.Stats=0;
            world.Ocean.SetQuality(prefs.Quality);
            testPilot=recording=true;
            var end=new WaitForEndOfFrame();
            string cue="";
            void Bind()
            {
                run.Event+=effect=>cue=effect.ToString();
                run.Beep+=n=>cue=n>0?"Tick":"Start";
            }
            void Cut(int course,float time,int camera)
            {
                prefs.View=camera;
                Launch(Mode.Sprint,course);Seek(time);
                Bind();cue="";
            }
            var reel=Option("-tideextras");
            bool shortFilm=reel=="1" || reel=="3";
            int length=shortFilm?840:1_800;
            int serial=-1;
            for(int frame=0;frame<length;frame++)
            {
                if(reel=="2")
                {
                    switch(frame)
                    {
                        case 0: Cut(3,1.32f,0); break;
                        case 250: Cut(3,40.92f,2); break;
                        case 500: Cut(4,4.27f,0); break;
                        case 750: Cut(4,11.88f,2); break;
                        case 1_000: Cut(5,1.03f,0); break;
                        case 1_200: Cut(5,18.91f,3); break;
                        case 1_500: Cut(5,124.46f,0); break;
                    }
                }
                else if(reel=="3")
                {
                    switch(frame)
                    {
                        case 0: Act(Op.SelectCourse,0);Act(Op.Hangar);break;
                        case 145: Act(Op.Inspect,1);inspectionDrift=.199f;cue="Click";break;
                        case 290: Act(Op.Inspect,2);inspectionDrift=.115f;cue="Click";break;
                        case 416: Act(Op.Inspect,3);inspectionDrift=.248f;cue="Click";break;
                        case 563: inspectionDrift=0;Act(Op.SelectCourse,5);Act(Op.Hangar);Act(Op.Pick,5);cue="Click";break;
                        case 682: Cut(5,4.17f,3);break;
                    }
                }
                else if(shortFilm)
                {
                    switch(frame)
                    {
                        case 0: GoHome();Act(Op.Hangar);break;
                        case 100: Act(Op.Pick,1);cue="Click";break;
                        case 200: Act(Op.Pick,3);cue="Click";break;
                        case 300: GoHome();Act(Op.Start);Seek(300);Finish();cue="Finish";break;
                        case 390: Act(Op.Watch);cue="Click";break;
                    }
                }
                else switch(frame)
                {
                    case 0: GoHome();break;
                    case 225: Act(Op.Start);run.Countdown=1.84f;Bind();cue="Tick";break;
                    case 450: Cut(0,3.17f,0);break;
                    case 787: Cut(1,4.85f,0);break;
                    case 1_125: Cut(2,6.27f,2);break;
                    case 1_462: prefs.View=1;break;
                    case 1_575: GoHome();Act(Op.Story);cue="Cup";break;
                }
                // The UI, spray and animated helm must advance once between successive frame reads.
                yield return null;
                yield return end;
                Render();
                var previous=RenderTexture.active;
                RenderTexture.active=surface;
                buffer.ReadPixels(new Rect(0,0,width,height),0,0,false);
                RenderTexture.active=previous;
                buffer.GetRawTextureData<byte>().CopyTo(pixels);
                stream.Write(pixels,0,pixels.Length);
                var p=page==Page.Replay?run.Race.Recap.Me:run?.Race.Me;
                if(page==Page.Replay && p!=null)
                {
                    if(serial>=0 && serial!=p.EventSerial) cue=p.LastEvent.ToString();
                    serial=p.EventSerial;
                }
                sound.WriteLine(FormattableString.Invariant($"{frame},{page},{p?.V??0:F3},{p?.H??0:F3},{(p?.Boost==true?1:0)},{cue}"));
                cue="";
                if(frame%225==0) Debug.Log($"TIDEBREAK_FILM {frame} {width}x{height} {page}");
            }
            Destroy(buffer);
            Debug.Log($"TIDEBREAK_FILM complete frames={length} bytes={stream.Length}");
        }
    }
}
#endif
