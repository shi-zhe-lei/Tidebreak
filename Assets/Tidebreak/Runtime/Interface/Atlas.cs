using UnityEngine;
using static UnityEngine.Mathf;
using static Tidebreak.Canvas2D;

namespace Tidebreak
{
    internal sealed partial class Deck
    {
        public int ChartColumns=>Tall?1:CourseSpec.CupSize;
        string CupName(int id)=>id<CourseSpec.CupSize ? T("经典杯","CLASSIC CUP") : T("远航杯","VOYAGE CUP");

        /// <summary>Show the current stretch and remaining length of the lap below the navigation chart.</summary>
        void Sector(Course track,float distance,float x,float y)
        {
            float s=Repeat(distance,track.Length);
            string sector=track.Id switch
            {
                1=>s<480?T("地热港","STEAM PORT"):s<1_475?T("柱岩峡","BASALT CUT"):
                    s<2_155?T("向阳湾","SUN BAY"):s<2_920?T("熔瀑","LAVA FALLS"):
                    s<3_962?T("回火弯","CINDER S"):s<4_862?T("日轮直道","SUN RING"):T("地热港","STEAM PORT"),
                2=>s<495?T("科考港","POLAR BASE"):s<1_115?T("观星台","STAR DOME"):
                    s<2_420?T("碎冰湾","FLOE BAY"):s<3_277?T("蓝冰洞","ICE VAULT"):
                    s<4_480?T("冰架弯","ICE SHELF"):s<5_802?T("极光湾","AURORA BAY"):T("科考港","POLAR BASE"),
                3=>s<1_378?T("东码头","EAST QUAY"):s<2_142?T("风电湾","WIND FARM"):
                    s<3_189?T("装卸区","CARGO YARD"):s<4_245?T("外锚地","ROADSTEAD"):
                    s<5_442?T("造船厂","SHIPYARD"):T("归港线","HOME REACH"),
                4=>s<1_584?T("白练滩","WHITE FALLS"):s<2_804?T("石门","STONE GATE"):
                    s<4_657?T("云梯","SKY LIFT"):s<6_277?T("双桥","TWIN SPAN"):
                    s<7_682?T("茶山","TEA HILLS"):T("穿山峡","THE NARROWS"),
                _=>s<1_199?T("月轮湾","MOON BAY"):s<2_551?T("光廊","LIGHT ARCADE"):
                    s<4_613?T("西站","WEST STATION"):s<6_162?T("下城","OLD TOWN"):
                    s<7_751?T("银轨","SILVER LINE"):s<9_856?T("塔影","TOWER BEND"):T("夜市","NIGHT MARKET")
            };
            ui.Rect(x-110,y-16,220,32,C(0x04152d,171),5);
            string remaining=$"{(track.Length-s)*.001f:F2} KM";
            ui.Text(sector,x-97,y,17,Milk,false,0,.6f,110);
            ui.Text(remaining,x+101,y,16,Lime,false,1,.6f,80);
        }

        /// <summary>Match each preview to its real spline. A cup always stays in the selected row.</summary>
        public void Atlas(Course[] tracks)
        {
            Modal(T("航海图   /   06","CHART   /   06"),T("选择赛道","COURSE SELECT"),ui.TouchUI?1_375:1_156,Tall?946:ui.TouchUI?832:778);
            float left=px+43,gap=15,span=panelW-86;
            float w=Tall?span:(span-gap*2)/3,h=Tall?99:ui.TouchUI?243:224;
            for(int row=0;row<2;row++)
            {
                float top=py+184+row*(Tall?373:ui.TouchUI?304:282);
                int first=row*CourseSpec.CupSize;
                int distance=0;
                for(int j=0;j<3;j++) distance+=Race.Laps*tracks[first+j].Length;
                ui.Text(CupName(first),left,top,ui.TouchUI?25:En?23:20,Lime,En,0,1.4f);
                ui.Text(T("三站    /    ","3 RACES    /    ")+$"{distance*.001f:F2} KM",left+span,top,ui.TouchUI?21:17,Ice,false,1,1.1f);
                for(int j=0;j<3;j++)
                {
                    int id=first+j;
                    var track=tracks[id];
                    float x=left+(Tall?0:j*(w+gap)),y=top+25+(Tall?j*(h+8):0);
                    bool hot=ui.Hot(x,y,w,h),selected=id==ChartFocus;
                    Color32 ink=selected?Lime:hot?Milk:A(Ice,66);
                    float rim=selected?3:hot?2:1;
                    ui.Rect(x-rim,y-rim,w+2*rim,h+2*rim,ink);
                    ui.Rect(x,y,w,h,Ink);
                    float photo=Tall?Min(w*.38f,258):w;
                    ui.Postcard(id,x,y,photo,h);
                    if(Tall) ui.Fade(x+photo-55,y,56,h,A(Ink,0),Ink);
                    else ui.Fade(x,y+48,w,h-48,A(Ink,0),C(0x020f25,253),true);
                    ui.Rect(x,y,55,35,selected?Lime:Panel);
                    ui.Text(Index(id+1),x+27,y+17,23,selected?Ink:Milk,true,.5f,.8f);
                    if(id!=0 && !options.ChallengesOff) VenueBadge(id,x+55,y,Min(photo-55,194));
                    float label=Tall?x+photo+11:x+17;
                    float available=x+w-label-(Tall?134:121);
                    float baseline=y+h-(Tall?63:60);
                    ui.Text(T(track.Spec.Chinese,track.Spec.English.ToUpperInvariant()),label,baseline,ui.TouchUI?32:En?32:26,Milk,En,0,.75f,available,.04f);
                    string details=$"{track.Length*.001f:F3} KM   /   "+track.Lines.Length+T(" 处挑战"," MARKS");
                    ui.Text(details,label,baseline+34,ui.TouchUI?21:17,Ice,false,0,.7f,available);
                    float mx=x+w-(Tall?64:60),my=y+h-(Tall?50:55);
                    if(!Tall) ui.Shade(mx,my,77,75,A(Ink,203));
                    RouteMap(track,null,mx,my,Tall?85:90,selected?Lime:Milk);
                    if(ui.Click(x,y,w,h)) Choose(Op.SelectCourse,id);
                }
            }
            if(!Tall)
                ui.Text(ui.TouchUI || android?T("点击赛道即可选择","TAP A COURSE TO SELECT"):T("点击赛道即可选择，方向键移动，回车确认","SELECT A CARD   /   ARROWS TO MOVE   /   ENTER TO SELECT"),M,py+(ui.TouchUI?795:750),ui.TouchUI?22:16,Soft,false,.5f,1.1f);
        }
    }
}
