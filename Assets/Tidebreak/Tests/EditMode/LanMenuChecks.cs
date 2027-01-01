using NUnit.Framework;
using Tidebreak.Net;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class LanMenuChecks
    {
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
