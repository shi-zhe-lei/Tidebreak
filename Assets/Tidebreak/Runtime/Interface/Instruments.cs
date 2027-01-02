using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    /// <summary>All views use unwrapped metres for the right-hand rail, including the lap seam.</summary>
    internal readonly struct CourseRail
    {
        internal const float Gutter=82;
        internal readonly float X,Top,Bottom;
        public CourseRail(float width,float bottom)
        {
            X=width-44;
            Bottom=bottom;
            Top=Max(width<1_260?266:216,bottom-Min(356,bottom*.57f));
        }

        internal float At(float fraction)=>Lerp(Bottom,Top,Clamp01(fraction));
        internal float At(float metres,float total)=>At(total>0?metres/total:0);
    }

    /// <summary>Use the safe-area coordinates of the position chip. Leave the lower left
    /// free for the steering hand regardless of which driving layout is selected.</summary>
    internal readonly struct RaceMap
    {
        internal const float Size=157;
        const float TouchY=222,TouchCaption=TouchY+113;
        internal const float StatsTop=TouchCaption+28;
        internal readonly float X,Y,Caption;
        internal readonly Rect Reserved;

        internal RaceMap(float edge,float height,bool mobile)
        {
            X=edge+(mobile?80:92);
            Y=mobile?TouchY:height-125;
            Caption=mobile?TouchCaption:Y+79;
            // Include the arrow at both extremes and the full sector strip, even on the
            // first course. Overlays stay still as the route or driving mode changes.
            Reserved=mobile?Rect.MinMaxRect(X-113,Y-91,X+113,Caption+16):default;
        }
    }

    internal sealed partial class Deck
    {
        /// <summary>A fixed three-digit readout keeps the helm axis stable when speed changes.</summary>
        internal void SpeedMeter(Pilot pilot)
        {
            float scale=Tall?.78f:1;
            float size=82*scale,numberX=M-8*scale;
            var tint=pilot.Boost?Lime:Milk;
            var charge=pilot.Boost?Lime:Sky;
            string speed=RoundToInt(Max(0,pilot.V)*3.6f).ToString("000");
            ui.Text(speed,numberX+1,43,size,A(Ink,166),true,.5f,-1.3f,136*scale);
            ui.Text(speed,numberX,40,size,tint,true,.5f,-1.3f,136*scale);
            ui.Text("KM/H",M+63*scale,51,19*scale,Ice,false,0,.55f,55*scale);

            float level=Clamp01(pilot.Energy*.01f);
            float y=Tall?78:86;
            // Keep empty cells and the charge number legible over white spray and bright sky.
            ui.Rect(M-141*scale,y-13,277*scale,26,A(Ink,149),5*scale);
            marks.Draw(Mark.Bolt,M-119*scale,y,26*scale,charge);
            float step=11.6f*scale,bar=9.1f*scale;
            for(int i=0;i<16;i++)
            {
                float x=M-103*scale+i*step;
                float fill=Clamp01(level*16-i);
                ui.Rect(x,y-8,bar,16,A(Ice,65),3.5f);
                if(fill>0) ui.Rect(x,y-8,bar*fill,16,charge,3.5f);
            }
            ui.Text(RoundToInt(level*100)+"%",M+132*scale,y,19*scale,Milk,false,1,.2f,46*scale);
        }

        /// <summary>The chequered flag is the finish. Gold marks the listening zone, cyan the ghost.</summary>
        internal void DistanceMeter(CourseRail rail,Race race,Pilot boat,Story story=null)
        {
            float x=rail.X,top=rail.Top,bottom=rail.Bottom;
            float portion=boat.Finish>0?1:Clamp01(boat.S/race.Total);
            float dot=rail.At(portion);
            ui.Rect(x-5,top-2,10,bottom-top+4,A(Ink,172));
            ui.Rect(x-2,top,4,bottom-top,A(Ice,130));
            if(dot<bottom) ui.Rect(x-2.5f,dot,5,bottom-dot,Lime);
            for(int lap=1;lap<race.LapCount;lap++)
            {
                float y=rail.At((float)lap/race.LapCount);
                ui.Rect(x-11,y-2.5f,22,5,A(Ink,210));
                ui.Rect(x-10,y-1.5f,20,3,Milk);
            }
            if(story!=null)
            {
                float start=rail.At(story.Start,race.Total),end=rail.At(story.End,race.Total);
                var gold=C(0xffc543);
                ui.Rect(x-11,end,4,Max(4,start-end),gold);
                ui.Tri(P(x-14,start),P(x-26,start),P(x-14,start-18),gold);
            }
            marks.Draw(Mark.Race,x+1,top-24,28,A(Ink,217));
            marks.Draw(Mark.Race,x,top-26,28,Milk);
            ui.Dot(x,dot,10,Ink,24);
            ui.Dot(x,dot,7,Lime,24);
            string percent=(portion>=1?100:FloorToInt(portion*100))+"%";
            ui.Text(percent,x+1,bottom+28,22,A(Ink,205),true,.5f,.45f,60);
            ui.Text(percent,x,bottom+26,22,Milk,true,.5f,.45f,60);
        }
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
        void CrewProgress(Race race,float edge)
        {
            float step=Tall?55:78;
            float mid=Tall?M:edge+165+step*race.TeamCount*.5f;
            float y=Tall?125:91;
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
                    Banner(T(race.Track.Spec.Chinese,race.Track.Spec.English.ToUpperInvariant()),Tall?Max(257,H*.219f):H*.219f,Milk);
                return;
            }
            var line=race.Ahead(p,out float gap);
            float y=Tall?Max(263,H*.244f):179;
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
            if(pair && race.TeamCount>1) CrewProgress(race,edge);
            if(!Tall)
            {
                ui.Rect(edge+137,top-34,2,67,A(Milk,119),7);
                string title=race.Mode==Mode.Cup?T("杯赛","CUP")+"    "+(cup.Leg+1)+" / 3":T(race.Track.Spec.Chinese,race.Track.Spec.English);
                ui.Text(title,edge+165,27,22,Milk,false,0,1,M-Min(191,W*.1315f)-edge-179);
                string lap=game.Story==null?T("圈数  ","LAP  ")+p.Lap+" / "+race.LapCount:T("空白六秒","SIX SECONDS");
                ui.Text(lap,edge+164,58,24,Ice,false,0,.8f);
            }
            SpeedMeter(p);
            float clock=Tall?W-edge:layout.ClockEnd;
            float limit=Tall?Min(183,M-edge-103):Min(222,clock-M-150);
            ui.Text(Timecode(p.Finish>0?p.Finish:race.Time),clock,Tall?120:31,Tall?36:44,Milk,true,1,.62f,limit);
            string sub=game.Auto?T("自动领航","AUTOPILOT"):pair?
                PilotLabel(race,p,true)+T("  /  队友 ","  /  ALLY ")+PilotLabel(race,race.Pilots[race.MateOf(p.Id)],true):
                race.Network?PilotLabel(race,p,true)+"   /   LAN":
                p.FirstLap>0?"L1   "+Timecode(p.FirstLap):T("得分  ","SCORE  ")+p.Score.ToString("00000");
            ui.Text(sub,clock-2,Tall?153:66,layout.Mobile?20:18,
                game.Auto?Lime:pair?Sky:Ice,false,1,1.1f,Min(204,limit));
            if(!passive && (!layout.Mobile || p.Finish>0))
                IconButton(layout.Pause.x,top,Mark.Pause,Op.Pause,layout.Mobile?layout.Tap*.83f:TouchLayout.PauseSize);
            if(!Tall && p.Chain>1)
                ui.Text("×"+p.Chain+"    "+T("连续穿门","GATE CHAIN"),clock-2,94,18,Milk,false,1,1.1f,limit);
            if(Tall) ui.Text(game.Story!=null?T("空白六秒","SIX SECONDS"):"LAP  "+p.Lap+"/"+race.LapCount,
                edge,130,21,Milk,false,0,.4f,144);

            var rail=new CourseRail(W,touch?layout.RailBase:H-76);

            var map=new RaceMap(edge,H,ui.TouchUI && !Tall);
            Traffic(game,world,touch,MapBounds(map));
            if(!Tall) DrawRaceMap(race,map);
            DistanceMeter(rail,race,p,game.Story);
            if(!passive) GhostHud(game,rail,edge);
            if(!passive) { VenuePrompt(game,touch); Prompts(game,touch); }
        }

        /// <summary>Keep tags and the floating rudder clear of the same upper-left instruments.</summary>
        internal Rect MapBounds(RaceMap map)
        {
            var reserved=map.Reserved;
            if(reserved.width>0 && options.Stats!=0)
            {
                reserved.xMax=Max(reserved.xMax,18+(options.Stats==2?TelemetryWidth:147));
                reserved.yMax=RaceMap.StatsTop+StatsHeight(options.Stats==2,true);
            }
            return reserved;
        }

        internal void DrawRaceMap(Race race,RaceMap map)
        {
            ui.Shade(map.X,map.Y,ui.TouchUI?122:149,ui.TouchUI?115:145,A(Ink,161));
            RouteMap(race.Track,race,map.X,map.Y,RaceMap.Size,A(Milk,212));
            if(race.Track.Id!=0) Sector(race.Track,race.Me.S,map.X,map.Caption);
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

        // Compress the row pitch only on the race screen so the graph clears manual steering.
        static int StatsLine(bool underMap)=>underMap?20:23;
        static int StatsHeight(bool full,bool underMap)
        {
            if(!full) return 43;
            int lastRow=8;
#if !UNITY_WEBGL || UNITY_EDITOR
            lastRow++;
#endif
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            lastRow++;
#endif
            return 106+lastRow*StatsLine(underMap);
        }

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
            bool underMap=playing && ui.TouchUI && !Tall;
            float y=underMap?RaceMap.StatsTop:playing?(Tall?234:157):ui.TouchUI?139:118;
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
            int height=StatsHeight(full,underMap);
            int step=StatsLine(underMap);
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
                ui.Text(title,left+16,y+50+row*step,font,Soft,false,0,0,labelWidth);
                ui.Text(value,left+width-17,y+50+row*step,font,Milk,false,1,0,width-42-labelWidth);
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
