using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        public static string Timecode(float seconds)
        {
            int ms=RoundToInt(Max(0,seconds)*1_000);
            return $"{ms/60_000:00}:{ms/1_000%60:00}.{ms%1_000:000}";
        }

        static readonly string[] HumanLabels={"P1","P2","P3","P4","P5","P6"};
        static readonly string[] BotLabels={"AI1","AI2","AI3","AI4","AI5","AI6"};

        /// <summary>Preserve the lobby's physical seat number, even across vacant pairs.</summary>
        internal static string SeatLabel(Race race,int index,bool brief=false)
        {
            int seat=race.Grid.Slot(index);
            return race.ComputerControlled(index)?BotLabels[seat]:race.Roster?.Label(seat,brief)??HumanLabels[seat];
        }

        string PilotLabel(Race race,Pilot p,bool brief=false)=>race.Network?SeatLabel(race,p.Id,brief):p==race.Me?T("你","YOU"):Race.Names[p.Id];

        string PairLabel(Race race,int pilot)
        {
            string letter=CrewLetter(race.Grid.Team(pilot));
            return En?"TEAM "+letter:letter+" 队";
        }

        // The compact chips show each pair's own gate count without displacing the navigation prompts.
        void CrewProgress(Race race)
        {
            float step=Tall?(ui.TouchUI?47:55):86,mid=Tall?(ui.TouchUI?Min(M-76,243):M-76):M;
            float y=Tall?54:24;
            for(int i=0;i<race.TeamCount;i++)
            {
                int team=race.Grid.Team(i*2);
                float cx=mid+(i-(race.TeamCount-1)*.5f)*step;
                bool mine=i==race.TeamOf(race.LocalId);
                var accent=CrewInk(team);
                float width=step-8;
                ui.Rect(cx-width*.5f-2,y-13,width,26,mine?accent:A(Ink,172),4);
                ui.Text(CrewLetter(team),cx-width*.26f,y,18,mine?Ink:accent,true,.5f);
                ui.Text(race.TeamLinks[i].ToString(),cx+width*.18f,y,19,mine?Ink:Milk,true,.5f,0,width*.49f);
                if(race.TeamLinks[i]>=race.LinkTarget) ui.Rect(cx-width*.5f-2,y+13,width,3,Lime);
            }
        }

        /// <summary>Visual warnings make every important audio cue playable while muted.</summary>
        string SignalText(RegattaRun game)
        {
            var kind=game.Cue;
            string label=kind switch {
                Signal.Gate=>T("穿门","GATE"),Signal.Perfect=>T("正中","PERFECT"),
                Signal.Air=>T("高空穿门","SKY GATE"),Signal.Skim=>T("擦身而过","NEAR MISS"),
                Signal.Vault=>T("越障","VAULT"),Signal.Ramp=>T("飞跃","TAKEOFF"),
                Signal.Impact=>T("撞上拦杆","IMPACT"), Signal.Rail=>T("触碰浮标","RAIL HIT"),
                Signal.LastLap=>T("最后一圈","FINAL LAP"), Signal.Linked=>T("同步成功","LINKED"),
                _=>""
            };
            if(label.Length>0 && game.SignalValue>0 && kind is not (Signal.LastLap or Signal.Linked or Signal.Impact or Signal.Rail)) label+="   +"+(int)game.SignalValue;
            return label;
        }

        // Narrow screens share the upper corners with telemetry and the race clock.
        float CueSpace(float y,float available)=>ui.TouchUI && Tall && y<500 && options.Stats==2?
            Min(available,W-2*(TelemetryWidth+28)):available;

        void Banner(string text,float y,Color32 color,float size=23)
        {
            if(string.IsNullOrEmpty(text)) return;
            float w=Min(W-46,ui.Measure(text,size,false,.62f)+46);
            w=CueSpace(y,w);
            ui.Rect(M-w*.5f-4,y-24,w,48,C(0x02142a,206),9);
            ui.Text(text,M,y,size,color,false,.5f,.62f,w-20);
        }

        /// <summary>Bow-mount guidance always takes priority over the move list and transient combo text.</summary>
        void Prompts(RegattaRun game,bool touch)
        {
            var race=game.Race; var p=race.Me;
            if(p.Finish>0)
            {
                Banner(T("已抵达，等待其他船手","FINISHED   /   WAITING FOR CREW"),H*.28f,Lime);
                return;
            }
            if(game.Countdown>0 || race.Time<.74f)
            {
                string n=game.Countdown>0?CeilToInt(game.Countdown).ToString():"GO";
                float space=CueSpace(H*.38f,W-46);
                ui.Text(n,M,H*.38f+6,192,C(0x001d30,170),true,.5f,0,space);
                ui.Text(n,M,H*.38f,192,game.Countdown>0?Milk:Lime,true,.5f,0,space);
                if(game.Countdown>0)
                    Banner(T(race.Track.Spec.Chinese,race.Track.Spec.English.ToUpperInvariant()),H*.219f,Milk);
                return;
            }
            var line=race.Ahead(p,out float gap);
            float y=Tall?H*.244f:170;
            var story=game.Story;
            if(story!=null && p.S>story.Start-280 && (p.S<story.End+180 || story.Remaining>0))
            {
                if(story.Remaining>0)
                {
                    string words=story.Chapter==0?T("叮，叮。搪瓷杯响了两声。","Ting, ting. An enamel cup."):
                        story.Chapter==1?T("船壳上，三下敲击声。","Three knocks on the hull."):T("咔嗒。录音停了。","Click. The tape stops.");
                    Banner(words,y,Lime);return;
                }
                if(!story.Heard && p.S<story.End)
                {
                    string how=touch && options.AutoGas?
                        (p.S<story.Start?T("前方黄帆  ·  按住刹车","YELLOW SAILS   /   HOLD BRAKE"):T("按住刹车  ·  听海","HOLD BRAKE AND LISTEN")):
                        p.S<story.Start?T("前方黄帆  ·  松开油门听一听","YELLOW SAILS   /   RELEASE THROTTLE"):
                        T("松开油门  ·  听海","COAST AND LISTEN");
                    Banner(how,y,Lime);
                    float lineWidth=CueSpace(y,272),left=M-lineWidth*.5f;
                    ui.Rect(left,y+22,lineWidth,4,Ink);
                    ui.Rect(left,y+22,lineWidth*Clamp01(story.HeardTime/.94f),4,Lime);
                    return;
                }
            }
            if(story==null && !game.Auto && gap<Max(80,p.V*1.86f) && gap>1)
            {
                bool jump=line.Kind==Feature.Air || (line.Kind==Feature.Boom && Abs(line.X-p.X)<line.Radius+1.5f);
                if(jump)
                {
                    string target=line.Kind==Feature.Boom?T("红色拦杆","BARRIER"):T("高空门","SKY GATE");
                    bool now=gap<p.V*.84f && p.H<.25f;
                    if(p.H>.24f) return;
                    string jumpKey=touch?T("跳跃","JUMP"):T("空格跳跃","SPACE");
                    Banner(now?jumpKey:target+"    "+CeilToInt(gap)+" M",y,now?Lime:Milk);return;
                }
            }
            if(game.Notice>.1f)
            {
                string notice=SignalText(game);
                if(notice!="")
                    Banner(notice,y,game.Cue==Signal.Rail||game.Cue==Signal.Impact?Ember:Lime);
            }
            else if(p.Draft>.5f) Banner(T("尾流充能","DRAFT   +   ENERGY"),y,Sky,20);
            if(race.Mode==Mode.Relay && !Tall && !touch)
            {
                var mate=race.Pilots[race.MateOf(p.Id)];
                float delta=p.S-mate.S;
                if(Abs(delta)>103 && mate.Finish<=0 && race.Links<race.LinkTarget)
                {
                    string call=delta>0?T("稍等队友","EASE OFF"):T("追上队友","CLOSE THE GAP");
                    Banner(call+T("   /   航程差 ","   /   COURSE GAP ")+RoundToInt(Abs(delta))+" M",H-81,Ice,19);
                    return;
                }
            }
            if(options.Hint && !game.Auto && !touch && !Tall && race.Time<12)
            {
                string tip=race.Time<5?T("A  D  转向      W  加速      S  制动","A  D   STEER      W   THROTTLE      S   BRAKE"):
                    T("穿蓝门充能      按住 SHIFT 冲刺","BLUE GATES RECHARGE      HOLD SHIFT TO BOOST");
                Banner(tip,H-81,Milk,19);
            }
        }

        public void RaceHud(RegattaRun game,Flotilla world,Tour cup,bool touch,bool passive)
        {
            var race=game.Race;var p=race.Me;
            var layout=new TouchLayout(W,H,touch && !passive?ui.TapSize:0,options.ClassicDrive,options.AutoGas);
            float edge=layout.Edge;
            ui.ScreenFade(0,0,W,211,C(0x03132c,216),A(Ink,0),true);
            ui.ScreenFade(0,0,W,115,C(0x03132c,92),A(Ink,0),true);
            ui.ScreenFade(0,H-266,W,266,A(Ink,0),C(0x021429,157),true);
            if(game.Impact>0)
            {
                ui.ScreenFade(0,0,W*.22f,H,A(Ember,(int)((p.Strike<0?171:47)*game.Impact)),A(Ember,0));
                ui.ScreenFade(W*.78f,0,W*.22f,H,A(Ember,0),A(Ember,(int)((p.Strike>0?171:47)*game.Impact)));
            }
            if(game.Flash>0 || world.Power>.2f)
            {
                float level=Max(game.Flash*.9f,world.Power);
                ui.ScreenFade(0,0,W*.12f,H,A(Sky,(int)(75*level)),A(Sky,0));
                ui.ScreenFade(W*.88f,0,W*.12f,H,A(Sky,0),A(Sky,(int)(75*level)));
                if(!options.LessMotion)
                    for(int i=0;i<26;i++)
                    {
                        float rad=Repeat(race.Time*(1.13f+i*.025f)+i*.151f,1);
                        float a=(i+1)*2.39996f;
                        var dir=P(Cos(a)*W,Sin(a)*H);
                        var origin=P(M,H*.52f);
                        ui.Line(origin+dir*(.38f+rad*.24f),origin+dir*(.47f+rad*.28f),1.1f,A(Milk,(int)(91*level*Sin(rad*PI))));
                    }
            }
            bool pair=race.Mode==Mode.Relay;
            bool solo=race.Mode==Mode.TimeTrial||game.Story!=null;
            float top=layout.Pause.y;
            string label=pair?PairLabel(race,p.Id)+T("  同步门","  LINKS"):solo?T("航程","DISTANCE"):T("名次","POSITION");
            ui.Text(label,edge,top-33,layout.Mobile?21:19,Ice,false,0,pair?.5f:2,129);
            float w=ui.Text(solo?FloorToInt(p.S/race.Total*100)+"%":(pair?race.Links:p.Place).ToString(),
                edge-2,top+14,solo?56:79,Lime,true,0,0,pair?65:0);
            if(!solo) ui.Text("/ "+(pair?race.LinkTarget:race.Pilots.Length),edge+w+8,top+19,39,Milk,true,0,0,pair?121-w:0);
            if(pair && race.TeamCount>1) CrewProgress(race);
            if(!Tall)
            {
                ui.Rect(edge+137,top-34,2,67,A(Milk,119),7);
                string title=race.Mode==Mode.Cup?T("杯赛","CUP")+"    "+(cup.Leg+1)+" / 3":T(race.Track.Spec.Chinese,race.Track.Spec.English);
                ui.Text(title,edge+165,top-24,22,Milk,false,0,1,M-Min(191,W*.1315f)-edge-179);
                string lap=game.Story==null?T("圈数  ","LAP  ")+p.Lap+" / "+race.LapCount:T("空白六秒","SIX SECONDS");
                ui.Text(lap,edge+164,top+14,24,Ice,false,0,.8f);
            }
            float end=W-edge;
            float clock=layout.ClockEnd;
            float limit=layout.Mobile?Min(222,clock-(Tall?320:M+Min(191,W*.1315f)+13)):222;
            ui.Text(Timecode(p.Finish>0?p.Finish:race.Time),clock,top-11,46,Milk,true,1,.62f,limit);
            string sub=game.Auto?T("自动领航","AUTOPILOT"):pair?
                PilotLabel(race,p,true)+T("  /  队友 ","  /  ALLY ")+PilotLabel(race,race.Pilots[race.MateOf(p.Id)],true):
                race.Network?PilotLabel(race,p,true)+"   /   LAN":
                p.FirstLap>0?"L1   "+Timecode(p.FirstLap):T("得分  ","SCORE  ")+p.Score.ToString("00000");
            ui.Text(sub,clock-2,top+(layout.Mobile && !Tall?21:31),layout.Mobile?20:18,
                game.Auto?Lime:pair?Sky:Ice,false,1,1.1f,Min(204,limit));
            if(!passive && (!layout.Mobile || p.Finish>0))
                IconButton(layout.Pause.x,top,Mark.Pause,Op.Pause,layout.Mobile?layout.Tap*.83f:TouchLayout.PauseSize);
            if(!Tall)
            {
                float d=Min(382f,W*.263f);
                ui.Rect(M-d*.5f,52,d,4,A(Milk,124));
                ui.Rect(M-d*.5f,52,d*p.S/race.Total,4,Lime);
                if(race.LapCount>1) ui.Rect(M-1.6f,47,3.2f,14,Milk);
                if(game.Story!=null) ui.Rect(M-d*.5f+d*game.Story.Start/race.Total,47,14,14,C(0xffac20));
                ui.Dot(M-d*.5f+d*p.S/race.Total,54,6.3f,Lime);
                if(p.Chain>1) ui.Text("×"+p.Chain+"    "+T("连续穿门","GATE CHAIN"),M,86,18,Milk,false,.5f,1.3f);
            }
            else ui.Text(game.Story!=null?T("空白六秒","SIX SECONDS"):"LAP  "+p.Lap+"/"+race.LapCount,edge,top+72,21,Milk);

            if(!passive) GhostHud(game);
            Traffic(game,world,touch);
            float by=H-(touch?(Tall?388:layout.Classic?265:layout.Tap>80?321:288):106), ex=end-10;
            if(!Tall)
            {
                ui.Shade(edge+92,by-19,149,145,A(Ink,161));
                RouteMap(race.Track,race,edge+92,by-19,157,A(Milk,212));
                if(race.Track.Id!=0) Sector(race.Track,p.S,edge+92,by+60);
            }
            if(touch) by=layout.GaugeY;
            float kmh=p.V*3.6f;
            ui.Shade(ex-103,by-13,282,175,C(0x04142e,174));
            ui.Text(Mathf.RoundToInt(kmh).ToString("000"),ex-67,by-51,99,A(Ink,139),true,1,-1.7f);
            ui.Text("KM/H",ex,by-51,20,Milk,false,1,.8f);
            ui.Text(Mathf.RoundToInt(kmh).ToString("000"),ex-68,by-55,99,p.Boost?Lime:Milk,true,1,-1.7f);
            ui.Text(Clamp(RoundToInt(p.Energy),0,100)+"%",ex,by+29,20,Milk,false,1);
            float start=ex-273;
            marks.Draw(Mark.Bolt,start+6,by+27,31,p.Boost?Lime:Sky);
            for(int i=0;i<16;i++)
            {
                float u=start+28+i*11.3f;
                ui.Rect(u,by+15,8.7f,23,p.Energy/100*16>i?(p.Boost?Lime:Sky):A(Milk,71),5);
            }
            if(!passive) { VenuePrompt(game,touch); Prompts(game,touch); }
        }

        static readonly string Adapter=AdapterLabel(SystemInfo.graphicsDeviceName);

        /// <summary>Keep the identifying model number when the device name is wider than the FPS header.</summary>
        internal static string AdapterLabel(string device)
        {
            if(string.IsNullOrWhiteSpace(device)) return "--";
            if(device.StartsWith("ANGLE (",StringComparison.Ordinal)) return "WebGL 2";
            return device.Replace("NVIDIA GeForce ","").Replace(" Laptop GPU","")
                .Replace("(R)","").Replace("(TM)","").Replace(" Graphics","")
                .Replace("AMD Radeon ","Radeon ").Trim();
        }

        /// <summary>Show actual frame durations against the current display budget. No inferred cap on the web.</summary>
        void FrameGraph(Telemetry performance,float x,float bottom)
        {
            int limit=options.FrameCap;
            float budget=limit>0?1_000f/limit:Max(1,performance.Average);
            ui.Rect(x,bottom-31,208,31,C(0x1a3a57,173));
            for(int col=0;col<Telemetry.Bars;col++)
            {
                float ms=performance.Peak(col);
                if(ms<=0) continue;
                float h=Clamp(13*ms/budget,1,31);
                ui.Rect(x+col*4,bottom-h,3,h,limit>0 && ms>budget*1.5f?C(0xff9862):Sky);
            }
            if(limit>0) ui.Rect(x,bottom-13,208,1.5f,A(Lime,212));
        }

        /// <summary>Report measured scene work and submitted frames. Display refresh can be lower than either.</summary>
        internal (string primary,string secondary) FrameRates(float submitted,float rendered,bool active,bool pending)
        {
            static string Rate(float value)=>value>0 && !float.IsInfinity(value)?value.ToString("F0"):"--";
            if(active)
                return (T("基础 ","BASE ")+Rate(rendered)+" FPS",T("提交 ","SUBMIT ")+Rate(submitted)+" FPS");
            string status=pending?T("插帧等待中","FG WAITING"):T("插帧不可用","FG UNAVAILABLE");
            return (Rate(submitted)+" FPS",status);
        }

        float TelemetryWidth=>!ui.TouchUI?240:Tall?Min(242,W*.325f):ui.Tablet?253:274;

        public void Stats(Telemetry performance,Horizon horizon,int ping,bool playing)
        {
            if(options.Stats==0) return;
            // Draw in the actual gutter left by this frame's modal, without changing the saved
            // detail level. On a portrait home screen keep the title and start button clear.
            float gutter=W;
            if(!playing && ui.TouchUI)
            {
                if(panelW>0) gutter=(W-panelW)*.5f;
                else if(Tall) gutter=Min(W-Pad-482,H<1_080?171:W);
            }
            float margin=gutter<124?6:18;
            float room=gutter-margin-6;
            if(room<42) return;
            float y=playing?157:ui.TouchUI?139:118;
            bool full=options.Stats==2 && room>=224;
            bool generation=room>=224 && options.Enabled(Effect.FrameGeneration);
            float width=Min(room,full || generation?TelemetryWidth:ui.TouchUI?147:133);
            float font=ui.TouchUI && !Tall?18:16;
            float left=playing?18:W-width-margin;
            if(width<98)
            {
                ui.Rect(left,y,width,57,C(0x020c19,209));
                ui.Rect(left,y,width,2,Lime);
                ui.Text(performance.Samples<8?"--":$"{performance.Fps:F0}",left+width*.5f,y+19,23,Lime,false,.5f,0,width-8);
                ui.Text("FPS",left+width*.5f,y+41,17,Milk,false,.5f,0,width-8);
                return;
            }
            int height=full?290:43;
#if !UNITY_WEBGL || UNITY_EDITOR
            if(full) height+=23;
#endif
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(full) height+=23;
#endif
            ui.Rect(left,y,width,height,C(0x020c19,209));
            ui.Rect(left,y,3,height,Lime);
            if(generation)
            {
                bool active=horizon.FrameGenerationActive;
                var rates=FrameRates(performance.Samples<8?0:performance.Fps,horizon.BaseFps,
                    active,horizon.FrameGenerationPending);
                ui.Text(rates.primary,left+16,y+21,18,Milk,false,0,.1f,92);
                ui.Text(rates.secondary,left+width-17,y+21,18,active?Lime:Sky,false,1,.1f,108);
            }
            else
            {
                ui.Text(performance.Samples<8?"-- FPS":$"{performance.Fps:F0} FPS",left+16,y+21,ui.TouchUI?26:23,Lime,false,0,.47f,full?103:width-31);
                if(full) ui.Text(Adapter,left+width-17,y+21,font,Milk,false,1,0,width-139);
            }
            if(!full) return;
            FrameGraph(performance,left+(width-208)*.5f,y+height-11);
            string Timed(double v)=>v>0.01?v.ToString("F1")+" ms":"--";
            void Pair(int row,string title,string value)
            {
                float labelWidth=Min(row==8 && value.Length>10?84:width*.40f,ui.Measure(title,font));
                ui.Text(title,left+16,y+50+row*23,font,Soft,false,0,0,labelWidth);
                ui.Text(value,left+width-17,y+50+row*23,font,Milk,false,1,0,width-42-labelWidth);
            }
            Pair(0,"FRAME / P99",$"{performance.Average:F1} / {performance.Tail:F1} ms");
            Pair(1,"CPU / GPU",Timed(performance.Cpu)+" / "+Timed(performance.Gpu));
            Pair(2,"SCREEN",$"{Screen.width} × {Screen.height}");
            Pair(3,"RENDER",$"{horizon.RenderScale*100:F0}%  /  "+Preset(options.Quality));
            Pair(4,"URP / DISPLAY",horizon.HdrInternal ?
                (horizon.OutputHdr?"HDR / HDR":"HDR / SDR"):"-- / SDR");
            Pair(5,"UNITY MEM",performance.Memory>0?performance.Memory+" MB":"--");
            Pair(6,ping>=0?"LAN RTT":"CLOCK",ping>=0?ping+" ms":"120 Hz");
            Pair(7,generation?Adapter:"API",SystemInfo.graphicsDeviceType.ToString());
            Pair(8,"AA / UPSCALE",horizon.Mode);
#if !UNITY_WEBGL || UNITY_EDITOR
            Pair(9,"HZ / CAP",options.Refresh>0?$"{options.Refresh} Hz / {options.FrameCap} FPS":"--");
#endif
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var display=WindowsDisplay.Current;
            Pair(10,"WINDOWS",display.Output==WindowsDisplay.Mode.Unknown?"--":
                (display.Output==WindowsDisplay.Mode.Hdr?"HDR":"SDR")+"  /  "+display.Bits+" BIT");
#endif
        }
    }
}
