using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class WatchPanelChecks
    {
        [TestCase(1_920,900,false,0)]
        [TestCase(1_260,945,true,1)]
        [TestCase(700,1_210,false,1)]
        public void TouchSelectorsKeepBoatCameraAndFollowIndependent(int width,int height,bool tablet,int language)
        {
            using var view=new TouchNetworkPanel(width,height,tablet,language);
            var race=new Race(new Course(3),Mode.Versus);
            var solo=new Race(race.Track,Mode.TimeTrial);
            float edge=Mathf.Min(Canvas2D.Padding(width),72),b=view.Tap,bar=b+12;
            float w=Mathf.Min(width-2*edge,1_424),x=(width-w)*.5f,y=height-25-bar*.5f;
            bool stack=width<1_160;
            float cell=stack?w:(w-268)*.5f,boat=stack?y-bar-13:y;
            float followX=stack?x+w-101:width*.5f,followY=stack?boat-bar-13:y;
            Op Hud(float left,float top,int lens=0,bool trial=false,string file=null)
            {
                view.Begin(left,top);
                view.Deck.WatchHud(trial?solo:race,0,lens,0,false,false,13,true);
                return view.End(file);
            }
            Assert.AreEqual(Op.WatchPilot,Hud(x+b-6,boat));
            Assert.AreEqual(-1,view.Deck.Value);
            Assert.AreEqual(Op.WatchPilot,Hud(x+cell-12,boat));
            Assert.AreEqual(1,view.Deck.Value);
            Assert.AreEqual(Op.None,Hud(x+cell*.5f,boat,file:"viewer"));
            Assert.AreEqual(Op.None,Hud(x+cell*.5f,boat-bar*.5f-5));
            Assert.AreEqual(Op.None,Hud(x+11,boat,trial:true));
            Assert.AreEqual(Op.WatchView,Hud(x+w-cell+b-5,y));
            Assert.AreEqual(-1,view.Deck.Value);
            for(int i=0;i<6;i++)
            {
                Assert.AreEqual(Op.WatchView,Hud(x+w-11,y,i));
                Assert.AreEqual(1,view.Deck.Value);
            }
            Assert.AreEqual(Op.WatchLead,Hud(followX,followY));
            Assert.AreEqual(Op.None,Hud(followX,followY,trial:true));
            Assert.AreEqual(Op.Back,Hud(width-edge-b+6,56));
            Assert.AreEqual(0,race.Ticks);
        }

        [TestCase(1_260,900,0)]
        [TestCase(1_920,1_080,1)]
        [TestCase(700,1_000,0)]
        [TestCase(874,1_431,1)]
        [TestCase(997,713,0)]
        public void BroadcastAndShareUseOnlyTheVisibleSpectatorControls(int width,int height,int language)
        {
            var owner=new GameObject("Watch panel");
            var ui=new Canvas2D(owner.transform);
            var deck=new Deck(ui,new Preferences {Language=language});
            var track=new Course(2);
            var crew=new Race(track,Mode.Relay,grid:new SeatGrid(0b11_00_11,0b11_00_00));
            var trial=new Race(track,Mode.TimeTrial);
            var solo=new Race(track);
            const string url="http://192.0.2.108:37691/?watch=052841";
            var qr=LocalQr.Watch(url);
            string preview=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_WATCH");
            try
            {
                ui.Begin(width,height,Vector2.zero,false);
                float scale=ui.Scale,edge=Mathf.Min(ui.Pad,72),right=ui.W-edge;
                bool stack=ui.W<1_160;
                float w=Mathf.Min(right-edge,1_116),x=ui.Mid-w*.5f,y=ui.H-87;
                float cell=(w-(stack?14:240))*.5f;
                void Begin(float px,float py)
                {
                    deck.Begin(Vector2.zero,false);
                    ui.Begin(width,height,new Vector2(px*scale,height-py*scale),px>=0);
                    ui.Postcard(track.Id,0,0,ui.W,ui.H);
                }
                Op End(string save)
                {
                    deck.End();
                    if(save!=null && !string.IsNullOrEmpty(preview))
                        GhostHudChecks.Preview(System.IO.Path.ChangeExtension(preview,$"{width}.{save}.png"),
                            ui.InkMaterial,ui.Batch,width,height);
                    return deck.Command;
                }
                Op Hud(float px=-1,float py=-1,Race race=null,int view=5,string save=null)
                {
                    Begin(px,py);
                    deck.WatchHud(race??crew,2,view,0,false,false,37,true);
                    return End(save);
                }

                // The watched pair is C, despite holding the second compact team slot.
                crew.Pilots[2].V=72;
                crew.Pilots[2].S=388;
                crew.Receive(crew.Pilots,1_200,0,false,new[]{1,4});
                Assert.AreEqual(Op.None,Hud(save:"live"));
                Assert.AreEqual(Op.WatchPilot,Hud(x+32,y));
                Assert.AreEqual(-1,deck.Value);
                Assert.AreEqual(Op.WatchPilot,Hud(x+cell-32,y));
                Assert.AreEqual(1,deck.Value);
                Assert.AreEqual(Op.WatchView,Hud(x+w-cell+32,y));
                Assert.AreEqual(-1,deck.Value);
                Assert.AreEqual(Op.WatchView,Hud(x+w-32,y));
                Assert.AreEqual(1,deck.Value);
                float leadX=stack?x+w-95:ui.Mid,leadY=stack?y-99:y;
                Assert.AreEqual(Op.WatchLead,Hud(leadX,leadY));
                Assert.AreEqual(Op.None,Hud(ui.Mid,ui.H*.5f));
                Assert.AreEqual(Op.Back,Hud(right-31,56));
                Assert.AreEqual(Op.None,Hud(x+32,y,trial));
                Assert.AreEqual(Op.None,Hud(leadX,leadY,trial));
                for(int i=0;i<6;i++)
                    Assert.AreEqual(Op.WatchView,Hud(x+w-32,y,trial,i));
                Assert.AreEqual(Op.WatchPilot,Hud(x+cell-32,y,solo));
                Assert.AreEqual(1_200,crew.Ticks);
                Assert.AreEqual(4,crew.TeamLinks[1]);
                Assert.IsFalse(crew.Finished);

                for(int i=0;i<crew.Pilots.Length;i++) crew.Pilots[i].Finish=140+i*.4f;
                crew.Receive(crew.Pilots,17_000,0,true,new[]{7,10});
                Assert.AreEqual(Op.None,Hud(save:"finish"));
                Assert.AreEqual(Op.WatchPilot,Hud(x+32,y));
                Assert.AreEqual(Op.WatchView,Hud(x+w-32,y));
                Assert.AreEqual(Op.WatchLead,Hud(leadX,leadY));
                Assert.AreEqual(Op.Back,Hud(right-31,56));
                Assert.IsTrue(crew.Finished);

                Begin(ui.Mid,(ui.H-661)*.5f+625);
                deck.WatchWaiting(track,false,26);
                Assert.AreEqual(Op.Back,End("waiting"));
                Begin(ui.Mid,ui.H*.5f);
                deck.WatchWaiting(null,true,-1);
                Assert.AreEqual(Op.None,End(null));

                float modalW=Mathf.Min(ui.W-ui.Pad*1.48f,1_026),mx=ui.Mid-modalW*.5f+45;
                float mr=ui.Mid+modalW*.5f-45;
                Op Share(bool live,float px=-1,float py=-1,bool web=true,string save=null)
                {
                    Begin(px,py);
                    deck.WatchShare("192.0.2.108",true,live?url:"",live?qr:null,"",false,web);
                    return End(save);
                }
                float setup=(ui.H-568)*.5f,adapter=setup+212;
                Assert.AreEqual(Op.None,Share(false,save:"setup"));
                Assert.AreEqual(Op.LanPrev,Share(false,mr-271,adapter));
                Assert.AreEqual(Op.LanNext,Share(false,mr-75,adapter));
                Assert.AreEqual(Op.RefreshRooms,Share(false,mr-22,adapter));
                Assert.AreEqual(Op.Back,Share(false,mx+43,setup+503));
                Assert.AreEqual(Op.WatchStart,Share(false,mr-152,setup+503));
                float sheet=stack?865:661,top=(ui.H-sheet)*.5f;
                float footer=top+sheet-65,copy=top+(stack?690:438);
                Assert.AreEqual(Op.None,Share(true,save:"sharing"));
                Assert.AreEqual(Op.None,Share(true,mr-271,top+212));
                Assert.AreEqual(Op.Copy,Share(true,mr-142,copy));
                Assert.AreEqual(Op.WatchStop,Share(true,mr-118,footer));
                Assert.AreEqual(Op.Back,Share(true,mx+43,footer));
                Assert.AreEqual(Op.Back,Share(true,mr-8,top+57));
                Assert.AreEqual(Op.Copy,Share(true,mr-142,copy,false));
                Assert.AreEqual(Op.WatchStop,Share(true,mr-118,footer,false));
                Assert.AreEqual(Op.Back,Share(true,mx+43,footer,false));
            }
            finally
            {
                Object.DestroyImmediate(ui.InkMaterial);
                Object.DestroyImmediate(ui.Batch);
                Object.DestroyImmediate(owner);
            }
        }
    }
}
