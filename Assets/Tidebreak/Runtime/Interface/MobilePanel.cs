using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        /// <summary>Use only the overlay batch in the idle service. The caller owns the listener and cached QR.</summary>
        public void MobilePanel(string adapter,bool canCycle,string url,bool[,] qr,string problem,
                                int transfers,long bytes,bool copied,bool stopping)
        {
            bool live=!string.IsNullOrEmpty(url);
            bool stack=W<1_160;
            bool local=adapter=="127.0.0.1";
            float w=Min(W-2*Pad,1_096),h=stack?875:655;
            float x=M-w*.5f,y=(H-h)*.5f+23,right=x+w;
            var accent=stopping?Ember:live?Lime:Sky;
            MobileBackdrop();
            Emblem(x,y-44);
            marks.Draw(Mark.Bolt,right-152,y-44,24,Lime);
            ui.Text(T("低功耗模式","LOW POWER"),right,y-44,19,Ice,En,1,1.9f,130);

            ui.Rect(x,y+12,7,67,Lime,11);
            ui.Text(T("手机单机","MOBILE SOLO"),x+40,y+46,En?62:49,Milk,En,0,1.5f,w-270,.06f);
            string state=stopping?T("确认停止","STOP SERVICE?"):live?
                transfers>0?T("正在传输","SENDING"):T("服务已开启","SERVING"):T("准备分享","SETUP");
            ui.Rect(right-196,y+23,188,46,A(accent,25),8);
            ui.Dot(right-171,y+46,5,accent);
            ui.Text(state,right-88,y+46,21,accent,En,.5f,.6f,139);

            float artW=stack?w:398,artH=stack?286:398,artY=y+120;
            ui.Fade(x,artY,artW,artH,C(0x103855),C(0x071b32),true);
            float cx=x+artW*.5f,cy=artY+artH*.5f;
            if(live && qr!=null) ScanSquare(cx,cy,artH-12,qr);
            else PhoneIllustration(cx,cy);
            float u=stack?x:x+artW+48,v=y+(stack?442:159),span=right-u;
            float gap=stack?37:44;
            string option=T("可选配对，在手机主菜单点「连接电脑」。","To pair, tap CONNECT TO PC in the phone menu (optional).");
            if(!live)
            {
                ui.Text(T("选择电脑的网络","COMPUTER NETWORK"),u,v,22,Ice,En,0,.6f,span-317);
                AdapterPicker(adapter,canCycle,right,v);
                ui.Rect(u,v+36,span,1,A(Sky,61));
                ui.Text(T("用手机浏览器玩","PLAY IN YOUR PHONE BROWSER"),u,v+81,En?36:33,
                    Milk,En,0,1,span);
                MobileStep(1,u,v+137,span,T("手机和电脑连入同一局域网。","Connect your phone and computer to the same LAN."));
                MobileStep(2,u,v+137+gap,span,T("开启服务，手机扫码或输入网址。","Start sharing and scan the code or type the URL."));
                MobileStep(3,u,v+137+2*gap,span,T("电脑只发送游戏文件，比赛由手机运行。","The PC only sends files. Your phone runs the race."));
                MobileStep(4,u,v+137+3*gap,span,option);
                string note=problem switch
                {
                    "files"=>T("未找到完整的 Web 文件夹，请重新解压游戏包。","Missing Web files. Extract the complete game package."),
                    "host"=>T("服务启动失败，请切换网络或刷新后重试。","Cannot start. Switch networks or refresh and try again."),
                    "fault"=>T("网络服务中断，请检查连接后重试。","Service interrupted. Check your connection and retry."),
                    _ when local && canCycle=>T("仅本机测试。手机访问请切换到局域网。","Local test only. Choose a LAN adapter for your phone."),
                    _ when local=>T("未找到局域网网卡。联网后请点刷新。","No LAN adapter. Connect to a network and refresh."),
                    _=>T("同网设备都能加载游戏，请使用可信网络。","Use a trusted LAN. Other devices on it can load the game.")
                };
                ui.Text(note,u,v+137+4.15f*gap,20,local || !string.IsNullOrEmpty(problem)?Lime:Ice,false,0,.35f,span);
            }
            else
            {
                ui.Text(T("手机访问地址","PHONE URL"),u,v,20,Sky,En,0,1,span);
                ui.Text(url,u,v+57,38,Milk,false,0,.1f,span);
                ui.Rect(u,v+99,span,1,A(Sky,61));
                if(stopping)
                {
                    ui.Text(T("仍在发送游戏文件","DOWNLOAD IN PROGRESS"),u,v+151,32,Milk,En,0,.5f,span);
                    ui.Text(T("现在停止会中断加载，手机需要重新打开网址。","Stopping now interrupts the download. Reload to try again."),
                        u,v+151+gap,22,Ice,false,0,.4f,span);
                }
                else
                {
                    string first=local?T("仅本机可用。请停止服务，再切换到局域网。","Local test only. Stop and choose a LAN adapter."):
                        T("手机连接同一网络后，扫码或输入上方网址。","On the same LAN, scan the code or enter the URL.");
                    MobileStep(1,u,v+142,span,first);
                    MobileStep(2,u,v+142+gap,span,T("单机进主菜单后可停止服务，刷新前需重启。","Once the menu loads, you can stop. Restart before reloading."));
                    MobileStep(3,u,v+142+2*gap,span,option);
                    MobileStep(4,u,v+142+3*gap,span,T("配对和预览时，请保持服务开启。","Keep sharing while paired or previewing."));
                }
                float info=v+137+4.15f*gap;
                string transferState=problem=="phoneleft" && transfers==0?T("手机已断开","PHONE LEFT"):
                    T("传输中","TRANSFERS")+"   "+transfers;
                ui.Text(transferState,u,info,21,accent,En,0,.65f,span*.44f);
                ui.Text(T("已发送","SENT")+"   "+(bytes/1_000_000d).ToString("F1")+" MB",
                    right,info,21,Ice,En,1,.65f,span*.53f);
            }

            float fy=y+h-58,bw=Min(412,w*.58f);
            ui.Rect(x,fy-62,w,1,A(Ice,68));
            string back=stopping?T("继续分享","KEEP SHARING"):live?T("停止服务","STOP SHARING"):T("返回","BACK");
            LabelButton(x+14,fy,back,live && !stopping?Mark.Stop:Mark.Back,Op.Back,Min(w-bw-28,239));
            string action=stopping?T("确认停止","STOP NOW"):live?copied?T("已复制","COPIED"):T("复制网址","COPY URL"):
                T("开启服务","START SHARING");
            Button(right-bw-12,fy-36,bw,72,action,stopping?Mark.Stop:live?Mark.Pin:Mark.Resume,
                live && !stopping?Op.Copy:Op.ShareMobile,true);
        }

        /// <summary>Keep pairing and remote control mutually exclusive. Only a confirmed device supplies frames.</summary>
        public void CompanionPanel(string url,string code,bool pending,bool preview,Texture2D frame,
                                   int slot,bool saved,int quality,int view,bool muted,string notice,bool slow=false)
        {
            bool stack=W<1_160;
            float w=Min(W-2*Pad,pending?1_040:1_824);
            float h=pending?808:Min(H-(stack?46:78),stack?1_308:1_044);
            float x=M-w*.5f,y=(H-h)*.5f,right=x+w;
            MobileBackdrop();
            marks.Flagship(x,y+7,42,Lime);
            ui.Text(pending?T("手机请求配对","PAIR A PHONE"):T("已连接手机","PHONE CONNECTED"),
                x+74,y+27,En?45:37,Milk,En,0,.65f,w*.52f-74,.05f);
            ui.Text(url,right,y+27,23,Ice,false,1,.3f,w*.45f);
            ui.Text(T("同网设备可访问游戏。电脑只能预览游戏画面，请在可信网络中使用。",
                "Anyone on the LAN can load the game. Only gameplay is shared. Use a trusted network."),
                x,y+77,20,Soft,false,0,.26f,w);

            if(pending)
            {
                PairRequest(x,y+126,w,code);
            }
            else
            {
                float top=y+115,bottom=y+h-143;
                float panel=stack?w:Min(410,w*.332f);
                float screenW=stack?w:w-panel-34;
                float screenH=bottom-top-(stack?267:0);
                ui.Text(T("游戏预览","GAME PREVIEW"),x,top+25,25,Sky,En,0,.7f,screenW-246);
                string toggle=preview?T("关闭预览","HIDE PREVIEW"):T("开启预览","SHOW PREVIEW");
                Button(x+screenW-219,top,208,47,toggle,preview?Mark.Pause:Mark.Resume,Op.PreviewMobile);
                float fy=top+65,fh=screenH-65;
                ui.Rect(x,fy,screenW,fh,C(0x020b15));
                if(preview && frame!=null) ui.MobileFrame(frame,x,fy,screenW,fh);
                else
                {
                    float cx=x+screenW*.5f,cy=fy+fh*.5f;
                    ui.Shade(cx,cy,Min(250,screenW*.49f),Min(148,fh*.49f),A(Sky,34));
                    marks.Flagship(cx-32,cy-51,48,preview?Sky:A(Ice,82));
                    ui.Text(preview?T("等待手机画面","WAITING FOR VIDEO"):T("预览已关闭","PREVIEW OFF"),
                        cx,cy+36,26,Ice,En,.5f,1,screenW-36);
                    if(preview && slow) ui.Text(T("请让手机游戏保持在前台，正在重试。","Keep the game visible on the phone. Retrying…"),
                        cx,cy+82,20,Lime,false,.5f,.25f,screenW-40);
                }
                CompanionControls(right-panel,stack?bottom-247:top,panel,stack,slot,saved,quality,view,muted);
            }

            float footer=y+h-55;
            ui.Rect(x,footer-65,w,1,A(Sky,69));
            ui.Text(notice,M,footer-38,20,Lime,false,.5f,.28f,w);
            LabelButton(x+14,footer+10,T("停止服务","STOP SHARING"),Mark.Stop,Op.Back,232);
            if(!pending)
                Button(right-248,footer-19,236,58,T("断开手机","DISCONNECT"),Mark.Close,Op.DropMobile);
        }

        /// <summary>Ask for deliberate approval of a matching short code before showing any remote controls.</summary>
        void PairRequest(float x,float y,float width,string code)
        {
            ui.Fade(x,y,width,515,C(0x103855),C(0x071b32),true);
            ui.Text(T("核对手机上的六位配对码","CHECK THE SIX DIGITS ON YOUR PHONE"),
                M,y+62,En?37:31,Milk,En,.5f,.52f,width-60);
            float unit=Min(107,(width-72)/6.46f);
            bool valid=code?.Length==6;
            if(valid) foreach(char digit in code) valid&=digit>='0' && digit<='9';
            for(int i=0;i<6;i++)
            {
                float at=M+(i-2.5f+(i<3?-.18f:.18f))*unit;
                ui.Rect(at-.45f*unit,y+117,unit*.9f,130,C(0x041932));
                ui.Rect(at-.45f*unit,y+244,unit*.9f,3,A(Sky,155));
                ui.Text(valid?code.Substring(i,1):"-",at,y+181,Min(108,unit*1.21f),Lime,true,.5f);
            }
            ui.Text(T("请确认这是你的手机，且两端号码相同。","Only accept if this is your phone and both codes match."),
                M,y+308,23,Milk,false,.5f,.32f,width-50);
            ui.Text(T("配对后可保存手机游戏设置，修改和恢复将直接生效。","The PC can save phone settings. Changes and restores apply automatically."),
                M,y+353,20,Ice,false,.5f,.2f,width-50);
            float cell=Min(334,(width-116)*.5f);
            Button(M-cell-26,y+405,cell,67,T("拒绝","DECLINE"),Mark.Close,Op.DropMobile);
            if(valid) Button(M+13,y+405,cell,67,T("同意配对","PAIR"),Mark.Next,Op.AllowMobile,true);
        }

        /// <summary>Show current phone values. Only update settings on the paired phone.</summary>
        void CompanionControls(float x,float y,float w,bool stack,int slot,bool saved,int quality,int view,bool muted)
        {
            string camera=view switch {0=>T("追尾","CHASE"),1=>T("艇首","BOW"),2=>T("远景","WIDE"),_=>T("座舱","COCKPIT")};
            ui.Text(T("手机设置   /   自动同步","PHONE SETTINGS   /   AUTO SYNC"),
                x,y+23,En?23:21,Sky,En,0,.46f,w);
            float tile=stack?(w-24)/3:w;
            void Setting(int index,string label,string value,Op op)
            {
                float u=x+(stack?index*(tile+12):0),v=y+54+(stack?0:index*75);
                bool hot=ui.Hot(u,v,tile,67);
                ui.Rect(u,v,tile,67,hot?Over:C(0x102d48));
                ui.Text(label,u+15,v+(stack?18:34),stack?17:21,Ice,En,0,.4f,stack?tile-52:tile*.42f);
                ui.Text(value,stack?u+15:u+tile-48,v+(stack?47:34),En?27:23,hot?Lime:Milk,
                    En,stack?0:1,.42f,stack?tile-52:tile*.45f);
                ui.Chevron(u+tile-22,v+34,16,1,hot?Lime:Sky);
                if(ui.Click(u,v,tile,67)) Choose(op);
            }
            Setting(0,T("画质","QUALITY"),Preset(quality),Op.MobileQuality);
            Setting(1,T("视角","CAMERA"),camera,Op.MobileView);
            Setting(2,T("静音","MUTE"),Toggle(muted),Op.MobileMute);

            float by=y+(stack?148:321);
            ui.Text(T("电脑备份","PC BACKUP"),x,by,21,Sky,En,0,.64f,w*.48f);
            ui.Text(saved?T("已保存","SAVED"):T("空槽位","EMPTY SLOT"),x+w,by,19,saved?Lime:Soft,En,1,.52f,w*.48f);
            float sy=by+27;
            float slotW=stack?tile:w;
            bool focus=ui.Hot(x,sy,slotW,60);
            ui.Rect(x,sy,slotW,60,focus?Over:C(0x102d48));
            ui.Text(T("槽位  ","SLOT  ")+Index(slot+1)+"  /  03",x+15,sy+30,21,focus?Lime:Milk,En,0,.7f,slotW-54);
            ui.Chevron(x+slotW-22,sy+30,16,1,focus?Lime:Sky);
            if(ui.Click(x,sy,slotW,60)) Choose(Op.MobileSlot);

            float saveX=stack?x+tile+12:x,saveY=stack?sy:sy+78,bw=stack?tile:(w-12)*.5f;
            void Action(float left,string label,Op op,bool enabled)
            {
                bool hot=enabled && ui.Hot(left,saveY,bw,60);
                ui.Rect(left,saveY,bw,60,hot?Lime:A(Sky,enabled?45:12));
                ui.Text(label,left+bw*.5f,saveY+30,En?24:21,hot?Ink:enabled?Milk:A(Ice,115),
                    En,.5f,.46f,bw-24);
                if(enabled && ui.Click(left,saveY,bw,60)) Choose(op);
            }
            Action(saveX,saved?T("覆盖备份","OVERWRITE"):T("保存设置","SAVE"),Op.SaveMobile,true);
            Action(saveX+bw+12,T("恢复到手机","RESTORE"),Op.LoadMobile,saved);
        }

        void MobileBackdrop()
        {
            ui.ScreenFade(0,0,W,H,C(0x06233b),C(0x030e20),true);
            for(int i=0;i<3;i++) ui.Rect(W*.62f+i*W*.15f,0,W*.137f,H,A(Sky,5-i),H*.29f);
        }

        void MobileStep(int index,float x,float y,float w,string text)
        {
            ui.Text(Index(index),x,y,20,Sky,true,0,1);
            ui.Text(text,x+45,y,22,Milk,false,0,.32f,w-45);
        }

        /// <summary>Align the quiet zone and every horizontal run to integer output pixels.</summary>
        void ScanSquare(float cx,float cy,float size,bool[,] code)
        {
            int n=code.GetLength(0);
            int step=Max(1,FloorToInt(size*ui.Scale/n));
            int side=n*step;
            int left=RoundToInt(cx*ui.Scale-side*.5f),top=RoundToInt(cy*ui.Scale-side*.5f);
            float unit=1/ui.Scale;
            ui.Rect(left*unit,top*unit,side*unit,side*unit,C(0xffffff));
            var dark=C(0x020d17);
            for(int j=0;j<n;j++)
            {
                int i=0;
                while(i<n)
                {
                    if(!code[i,j]) {i++;continue;}
                    int start=i++;
                    while(i<n && code[i,j]) i++;
                    ui.Rect((left+start*step)*unit,(top+j*step)*unit,(i-start)*step*unit,step*unit,dark);
                }
            }
        }

        /// <summary>Frame an existing course still inside a landscape phone using the same UI texture.</summary>
        void PhoneIllustration(float cx,float cy)
        {
            ui.Shade(cx,cy,208,141,A(Sky,38));
            for(int i=0;i<3;i++) ui.Rect(cx+62+27*i,cy-108,20,216,A(Sky,48-i*12),58);
            ui.Rect(cx-164,cy-84,328,172,C(0x041422,132),10);
            ui.Rect(cx-161,cy-87,322,168,Sky);
            ui.Rect(cx-158,cy-84,316,162,Ink);
            ui.Postcard(options.Course,cx-145,cy-76,290,146);
            ui.Fade(cx-145,cy+5,290,65,A(Ink,0),A(Ink,181),true);
            ui.Rect(cx-24,cy+74,48,3,Milk);
            ui.Arc(cx-112,cy+37,18,2,0,360,Milk);
            ui.Dot(cx-106,cy+34,7,Lime);
            for(int i=0;i<3;i++) ui.Rect(cx+91+i*10,cy+26,7,24,Lime,6);
            marks.Flagship(cx-20,cy-19,31,Milk);
        }
    }
}
