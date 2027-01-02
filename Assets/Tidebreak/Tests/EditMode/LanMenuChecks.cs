using NUnit.Framework;
using Tidebreak.Net;
using UnityEngine;

namespace Tidebreak.Tests
{
    /// <summary>Use the same safe-area projection as a phone or tablet, including asymmetric insets.</summary>
    internal sealed class TouchNetworkPanel : System.IDisposable
    {
        readonly GameObject owner=new GameObject("Touch LAN");
        readonly Canvas2D ui;
        readonly int width,height;
        readonly bool tablet;
        readonly Rect safe;
        internal readonly Deck Deck;
        internal float Tap=>ui.TapSize;
        internal float Width(float limit)=>Mathf.Min(width-ui.Pad*1.48f,limit);

        internal TouchNetworkPanel(int width,int height,bool tablet,int language)
        {
            this.width=width;this.height=height;this.tablet=tablet;
            safe=new Rect(33,17,width,height);
            ui=new Canvas2D(owner.transform);
            Deck=new Deck(ui,new Preferences{Language=language},android:true);
            Begin(-1,-1);
        }

        internal void Begin(float x,float y)
        {
            Deck.Begin(Vector2.zero,false);
            ui.SetTouchLayout(true,tablet);
            ui.Begin(width+48,height+30,new Vector2(x+safe.x,height-y+safe.y),x>=0,safe);
            Assert.AreEqual(1,ui.Scale);
            ui.Postcard(3,0,0,width,height);
        }

        internal Op End(string file=null)
        {
            ui.End();
            string output=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_TOUCH_LAN");
            if(file!=null && !string.IsNullOrEmpty(output))
                GhostHudChecks.Preview(System.IO.Path.ChangeExtension(output,width+"."+file+".png"),
                    ui.InkMaterial,ui.Batch,width+48,height+30);
            return Deck.Command;
        }

        public void Dispose()
        {
            Object.DestroyImmediate(ui.InkMaterial);
            Object.DestroyImmediate(ui.Batch);
            Object.DestroyImmediate(owner);
        }
    }

    public class LanMenuChecks
    {
        [TestCase(1_920,900,false,0)]
        [TestCase(1_260,945,true,1)]
        [TestCase(700,1_210,false,1)]
        public void TouchLobbiesKeepRoomSelectionTypingAndPagingSeparate(int width,int height,bool tablet,int language)
        {
            using var view=new TouchNetworkPanel(width,height,tablet,language);
            var track=new Course(3);
            var rooms=new[]{
                new Listing("127.0.0.1",37_691,"084196",4,3,true,1),
                new Listing("127.0.0.1",37_692,"061703",1,2,false),
                new Listing("127.0.0.1",37_693,"014527",3,3,true,0,"1.0.0"),
                new Listing("127.0.0.1",37_694,"164597",2,1,false)
            };
            float b=view.Tap,m=width*.5f,pad=width<840?26:42;
            float row=tablet?86:100,first=174+b,nav=first+3*(row+11),entry=nav+b+13;
            float hostTop=188+(tablet?106:121);
            Op Draw(LanRole role,float x,float y,bool pending=false,string file=null)
            {
                float sheet=role==LanRole.Choose?(width<840?854:762):role==LanRole.Host?
                    tablet?790:878:role==LanRole.Watch?662:entry+b+56;
                view.Begin(x,(height-sheet)*.5f+y);
                view.Deck.Local(track,"192.0.2.22",true,"","",pending,"",rooms,false,false,false,role);
                return view.End(file);
            }
            Assert.AreEqual(Op.LanHost,Draw(LanRole.Choose,m-190,270));
            Assert.AreEqual(Op.LanJoin,Draw(LanRole.Choose,m+190,width<840?442:270));
            Assert.AreEqual(Op.Spectate,Draw(LanRole.Choose,m,width<840?638:552,false,"roles"));

            float hostW=view.Width(1_206)-2*pad,right=m+hostW*.5f;
            float network=hostTop+b*.5f;
            Assert.AreEqual(Op.LanPrev,Draw(LanRole.Host,right-2.5f*b-14-Mathf.Min(246,hostW*.32f),network));
            Assert.AreEqual(Op.LanNext,Draw(LanRole.Host,right-1.5f*b-14,network));
            Assert.AreEqual(Op.RefreshRooms,Draw(LanRole.Host,right-5,network,false,"host"));
            Assert.AreEqual(Op.None,Draw(LanRole.Host,right-b-7,network));
            Assert.AreEqual(Op.Visibility,Draw(LanRole.Host,right-13,hostTop+b+22));
            Assert.AreEqual(Op.HostDuel,Draw(LanRole.Host,m-180,hostTop+2*b+159));
            Assert.AreEqual(Op.HostRelay,Draw(LanRole.Host,m+180,hostTop+2*b+159));

            right=m+view.Width(1_222)*.5f-pad;
            Assert.AreEqual(Op.None,Draw(LanRole.Join,m,first+7));
            Assert.AreEqual(Op.PickRoom,Draw(LanRole.Join,m,first+row-4,false,"rooms"));
            Assert.AreEqual(0,view.Deck.Value);
            Assert.AreEqual(Op.None,Draw(LanRole.Join,m,first+row+5));
            Assert.AreEqual(Op.PickRoom,Draw(LanRole.Join,m,first+row+15));
            Assert.AreEqual(1,view.Deck.Value);
            rooms[0]=rooms[3];
            Assert.AreEqual(Op.None,Draw(LanRole.Join,m,first+22),"A changed room cannot steal a tap.");
            Assert.AreEqual(Op.RoomPage,Draw(LanRole.Join,right-10,nav+9));
            Assert.AreEqual(1,view.Deck.Value);
            Assert.AreEqual(Op.EditInvite,Draw(LanRole.Join,m-116,entry+b-6));
            Assert.AreEqual(Op.Join,Draw(LanRole.Join,right-51,entry+9));
            Assert.AreEqual(Op.None,Draw(LanRole.Join,m-116,entry+b-6,true));
            Assert.AreEqual(Op.Back,Draw(LanRole.Join,width-right+62,nav+9,true));
            Assert.AreEqual(Op.EditInvite,Draw(LanRole.Watch,m,306+b-5));
            Assert.AreEqual(Op.None,Draw(LanRole.Watch,m,306+b-5,true));
            Assert.AreEqual(Op.WatchConnect,Draw(LanRole.Watch,m+100,529+b-5,false,"invite"));
        }

        [Test]
        public void KeyboardAndGamepadSelectARoleBeforeAnyRoomCommand()
        {
            int focus=0;
            Op Select(LanRole role,int delta=0,bool accept=true,bool web=false)=>
                Regatta.LanCommand(role,web,delta,accept,ref focus);
            Assert.AreEqual(Op.LanHost,Select(LanRole.Choose));
            Assert.AreEqual(Op.HostDuel,Select(LanRole.Host));
            Assert.AreEqual(Op.None,Select(LanRole.Host,1,false));
            Assert.AreEqual(Op.HostRelay,Select(LanRole.Host));
            Assert.AreEqual(Op.LanJoin,Select(LanRole.Choose));
            Assert.AreEqual(Op.Join,Select(LanRole.Join));
            Assert.AreEqual(Op.LanHost,Select(LanRole.Choose,-1));
            Assert.AreEqual(Op.Spectate,Select(LanRole.Choose,-1));
            Assert.AreEqual(Op.WatchConnect,Select(LanRole.Watch));
            Assert.AreEqual(Op.Mobile,Select(LanRole.Choose,-1));
            Assert.AreEqual(Op.Spectate,Select(LanRole.Choose,1));
            Assert.AreEqual(Op.LanHost,Select(LanRole.Choose,1));
            Assert.AreEqual(Op.LanJoin,Select(LanRole.Choose,web:true));
            Assert.AreEqual(Op.LanJoin,Select(LanRole.Choose,-1,web:true));
            Assert.AreEqual(Op.None,Select(LanRole.Host,web:true));
            Assert.AreEqual(Op.Join,Select(LanRole.Join,web:true));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void AndroidMenuKeepsNativeRoomsAndUsesTheFullSafeTouchArea(int language)
        {
            int focus=0;
            Op Next()=>Regatta.LanCommand(LanRole.Choose,false,1,true,ref focus,android:true);
            Assert.AreEqual(Op.LanJoin,Next());
            Assert.AreEqual(Op.Spectate,Next());
            Assert.AreEqual(Op.LanHost,Next());

            var owner=new GameObject("Android touch area");
            var ui=new Canvas2D(owner.transform);
            var deck=new Deck(ui,new Preferences{Language=language,Refresh=120},android:true);
            var track=new Course(1);
            var safe=new Rect(120,60,2_150,900);
            try
            {
                void Click(float x,float y,float height)
                {
                    deck.Begin(Vector2.zero,false);
                    ui.SetTouchLayout(false,false);
                    var point=new Vector2(safe.center.x+x,safe.center.y+height*.5f-y);
                    ui.Begin(2_400,1_080,point,true,safe);
                }
                Op Draw(LanRole role,float x,float y,bool pending=false)
                {
                    Click(x,y,role==LanRole.Choose?710:role==LanRole.Watch?579:849);
                    deck.Local(track,"127.0.0.1",false,"","",pending,"",System.Array.Empty<Listing>(),false,false,false,role);
                    return deck.Command;
                }
                Assert.AreEqual(Op.LanHost,Draw(LanRole.Choose,-240,260));
                Assert.AreEqual(Op.LanJoin,Draw(LanRole.Choose,240,260));
                Assert.AreEqual(Op.Spectate,Draw(LanRole.Choose,-240,548),"Desktop browser hosting is absent.");
                Assert.AreEqual(Op.Spectate,Draw(LanRole.Choose,240,548));
                Assert.AreEqual(Op.None,Draw(LanRole.Choose,240,654),"A mobile seat does not advertise a login.");
                Assert.AreEqual(Op.EditInvite,Draw(LanRole.Join,-150,627));
                Assert.AreEqual(Op.EditInvite,Draw(LanRole.Watch,0,318));
                Assert.AreEqual(Op.None,Draw(LanRole.Join,-150,627,true));
                Assert.AreEqual(Op.None,Draw(LanRole.Watch,0,318,true));

                Click(0,381,734);
                deck.Settings();
                Assert.AreEqual(Op.Tune,deck.Command);
                Assert.AreEqual(3,deck.Value);
                Click(0,561,734);
                deck.Settings();
                Assert.AreEqual(Op.None,deck.Command,"The old fullscreen row must not remain active.");

                ui.Begin(2_400,1_080,safe.center,false,safe);
                Assert.AreEqual(safe.min,ui.Origin);
                Assert.AreEqual(new Vector2(ui.W*.5f,ui.H*.5f),ui.Pointer);
                ui.Rect(0,0,ui.W,ui.H,Canvas2D.Milk);
                ui.End();
                var vertices=ui.Batch.vertices;
                Assert.AreEqual(safe.xMin/2_400,vertices[0].x,.00001f);
                Assert.AreEqual(1-safe.yMax/1_080,vertices[0].y,.00001f);
                Assert.AreEqual(safe.xMax/2_400,vertices[2].x,.00001f);
                Assert.AreEqual(1-safe.yMin/1_080,vertices[2].y,.00001f);
                var centre=ui.SafeViewport(new Vector3(safe.center.x/2_400,safe.center.y/1_080,44));
                Assert.AreEqual(.5f,centre.x,.00001f);
                Assert.AreEqual(.5f,centre.y,.00001f);
                Assert.AreEqual(44,centre.z);
            }
            finally
            {
                Object.DestroyImmediate(ui.InkMaterial);
                Object.DestroyImmediate(ui.Batch);
                Object.DestroyImmediate(owner);
            }
        }

        [TestCase(1_260,900,0)]
        [TestCase(1_600,900,1)]
        [TestCase(700,1_000,0)]
        [TestCase(700,1_244,1)]
        public void OnlyTheVisibleBranchOwnsPointerActions(int width,int height,int language)
        {
            var owner=new GameObject("LAN role menu");
            var ui=new Canvas2D(owner.transform);
            var deck=new Deck(ui,new Preferences{Language=language});
            var renderer=owner.GetComponentInChildren<MeshRenderer>();
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            var track=new Course(4);
            var rooms=new[]{
                new Listing("127.0.0.1",37_691,"084196",4,3,true,1),
                new Listing("127.0.0.1",37_692,"061703",1,2,false)
            };
            string preview=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_LAN");
            try
            {
                ui.Begin(width,height,Vector2.zero,false);
                bool stack=width<840;
                float w=Mathf.Min(width-ui.Pad*1.48f,1_020)-90;
                Op Draw(LanRole role,float x=-1,float y=-1,bool pending=false,string save=null)
                {
                    float size=role==LanRole.Choose?(stack?802:710):role==LanRole.Host?759:849;
                    deck.Begin(Vector2.zero,false);
                    ui.Begin(width,height,new Vector2((width-w)*.5f+x,(height+size)*.5f-y),x>=0);
                    ui.Postcard(track.Id,0,0,ui.W,ui.H);
                    deck.Local(track,"127.0.0.1",true,"","",pending,"",rooms,false,false,false,role);
                    ui.End();
                    if(width==1_260 && save!=null && !string.IsNullOrEmpty(preview))
                        GhostHudChecks.Preview(save==""?preview:System.IO.Path.ChangeExtension(preview,save+".png"),
                            renderer.sharedMaterial,mesh);
                    return deck.Command;
                }
                const LanRole menu=LanRole.Choose,host=LanRole.Host,join=LanRole.Join;
                Assert.AreEqual(Op.None,Draw(menu,save:""));
                Assert.AreEqual(Op.LanHost,Draw(menu,w*.25f,260));
                Assert.AreEqual(Op.LanJoin,Draw(menu,w*.75f,stack?440:260));
                Assert.AreEqual(Op.Mobile,Draw(menu,w*.25f,stack?645:548));
                Assert.AreEqual(Op.Spectate,Draw(menu,w*.75f,stack?645:548));
                Assert.AreEqual(Op.Back,Draw(menu,55,stack?746:654));
                Assert.AreEqual(Op.None,Draw(host,save:"host"));
                Assert.AreEqual(Op.Visibility,Draw(host,w-35,412));
                Assert.AreEqual(Op.RefreshRooms,Draw(host,w-22,339));
                Assert.AreEqual(Op.LanPrev,Draw(host,w-271,339));
                Assert.AreEqual(Op.HostDuel,Draw(host,w*.25f,580));
                Assert.AreEqual(Op.HostRelay,Draw(host,w*.75f,580));
                Assert.AreEqual(Op.Back,Draw(host,50,697));
                Assert.AreEqual(Op.None,Draw(join,w*.5f,265));
                Assert.AreEqual(Op.None,Draw(join,save:"join"));
                Assert.AreEqual(Op.PickRoom,Draw(join,w*.5f,265));
                Assert.AreEqual(0,deck.Value);
                Assert.AreEqual(Op.PickRoom,Draw(join,w*.5f,345));
                Assert.AreEqual(1,deck.Value);
                Assert.AreEqual(Op.RefreshRooms,Draw(join,w-22,189));
                Assert.AreEqual(Op.Join,Draw(join,w-66,627));
                Assert.AreEqual(Op.None,Draw(join,w*.5f,265,true));
                Assert.AreEqual(Op.None,Draw(join,w-66,627,true));
                Assert.AreEqual(Op.Back,Draw(join,55,782,true));
                Assert.AreEqual(Op.Back,Draw(join,55,782));
            }
            finally
            {
                Object.DestroyImmediate(renderer.sharedMaterial);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(owner);
            }
        }
    }
}
