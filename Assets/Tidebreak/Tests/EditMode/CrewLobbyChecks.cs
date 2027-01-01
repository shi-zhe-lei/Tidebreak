using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class CrewLobbyChecks
    {
        [Test]
        public void EveryLegalRosterPreservesPhysicalNumbersAndPairBoundaries()
        {
            int legal=0;
            for(int filled=0;filled<=SeatGrid.All;filled++)
            for(int bots=0;bots<=SeatGrid.All;bots++)
            {
                var grid=new SeatGrid(filled,bots);
                if(!grid.Valid)
                {
                    Assert.IsFalse(grid.Ready(false) || grid.Ready(true));
                    continue;
                }
                legal++;
                int index=0,missing=0;
                for(int slot=0;slot<6;slot++)
                {
                    if(!grid.Occupied(slot))
                    {
                        Assert.AreEqual(-1,grid.Index(slot));
                        continue;
                    }
                    if(!grid.Occupied(slot^1)) missing|=1<<(slot^1);
                    Assert.AreEqual(index,grid.Index(slot));
                    Assert.AreEqual(slot,grid.Slot(index));
                    Assert.AreEqual(slot/2,grid.Team(index));
                    Assert.AreEqual(grid.Cpu(slot),grid.IsBot(index));
                    index++;
                }
                Assert.AreEqual(index,grid.Count);
                Assert.AreEqual(-1,grid.Slot(index));
                Assert.AreEqual(missing,grid.Missing);
                Assert.AreEqual(index>=2,grid.Ready(false));
                Assert.AreEqual(missing==0,grid.Ready(true));
            }
            Assert.AreEqual(243,legal);
        }

        [TestCase(1_260,900,0)]
        [TestCase(1_600,900,1)]
        [TestCase(700,1_000,0)]
        [TestCase(700,1_244,1)]
        public void OnlyHostsCanEditStableSeatsAndStartCompleteTeams(int width,int height,int language)
        {
            var owner=new GameObject("Crew controls");
            var ui=new Canvas2D(owner.transform);
            var renderer=owner.GetComponentInChildren<MeshRenderer>();
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            var deck=new Deck(ui,new Preferences{Language=language});
            var track=new Course(4);
            var full=new SeatGrid(63,56);
            var sparse=new SeatGrid(7,0);
            string path=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_CREWS");
            try
            {
                ui.Begin(width,height,Vector2.zero,false);
                float w=Mathf.Min(width-ui.Pad*1.48f,1_030)-94, pitch=(w+15)/3;
                float left=(width-w)/2,top=(height-852)/2;
                void Draw(SeatGrid grid,float x=-1,float y=-1,bool host=true,bool pair=true)
                {
                    deck.Begin(Vector2.zero,false);
                    ui.Begin(width,height,new Vector2(left+x,height-top-y),x>=0);
                    ui.Postcard(4,0,0,ui.W,ui.H);
                    deck.Lobby(track,host,pair,grid,host?0:2,1,"http://host.local:37691/?join=042108","",true,12,challenges:true);
                    ui.End();
                }
                Draw(full,80,780);
                Assert.IsFalse(deck.ReadyToLaunch);
                Assert.AreEqual(Op.None,deck.Command);
                Draw(full);
                Assert.IsTrue(deck.ReadyToLaunch);
                if(width==1_260 && !string.IsNullOrEmpty(path))
                    GhostHudChecks.Preview(path,renderer.sharedMaterial,mesh);
                Draw(full,80,780);
                Assert.AreEqual(Op.BeginRoom,deck.Command);
                Draw(full,60,379);
                Assert.IsTrue(deck.MovingSeat);
                Assert.IsFalse(deck.ReadyToLaunch);
                Draw(full,pitch*2+60,379);
                Assert.AreEqual(Op.MoveSeat,deck.Command);
                Assert.AreEqual(11,deck.Value);
                Draw(full,pitch*2+60,379);
                Assert.AreEqual(Op.ToggleBot,deck.Command);
                Assert.AreEqual(5,deck.Value);
                Draw(full,w*.36f,453);
                Assert.AreEqual(Op.ClearBots,deck.Command);
                Draw(full,w-21,453);
                Assert.AreEqual(Op.BotSkill,deck.Command);
                Assert.AreEqual(1,deck.Value);
                Draw(full,60,379);
                Draw(sparse,pitch+60,379);
                Assert.IsFalse(deck.MovingSeat);
                Assert.AreEqual(Op.None,deck.Command);
                Draw(sparse,80,780);
                Assert.AreEqual(Op.None,deck.Command);
                Draw(sparse,pitch+60,379);
                Assert.AreEqual(Op.ToggleBot,deck.Command);
                Assert.AreEqual(3,deck.Value);
                Draw(sparse,w*.12f,453);
                Assert.AreEqual(Op.FillBots,deck.Command);
                Draw(sparse,80,780,pair:false);
                Assert.AreEqual(Op.BeginRoom,deck.Command);
                Draw(sparse,pitch+60,379,false);
                Assert.AreEqual(Op.None,deck.Command);
                Assert.IsFalse(deck.ReadyToLaunch);
                Draw(full);
                Draw(full,80,780,false);
                Assert.AreEqual(Op.None,deck.Command);

                var race=new Race(track,Mode.Relay,grid:full);
                for(int i=0;i<6;i++) race.Pilots[i].Finish=156.212f+i*.972f;
                race.TeamLinks[0]=17;race.TeamLinks[1]=12;race.TeamLinks[2]=16;
                deck.Begin(Vector2.zero,false);
                ui.Begin(width,height,new Vector2(width*.5f,height*.5f-303),true);
                deck.Result(new RegattaRun(race,false),new Tour(),true,waitingForResults:true);
                ui.End();
                Assert.AreEqual(Op.None,deck.Command);
                deck.Begin(Vector2.zero,false);
                ui.Begin(width,height,new Vector2(width*.5f,height*.5f-303),true);
                ui.Postcard(4,0,0,ui.W,ui.H);
                deck.Result(new RegattaRun(race,false),new Tour(),true);
                ui.End();
                Assert.AreEqual(Op.EditCrews,deck.Command);
                if(width==1_260 && !string.IsNullOrEmpty(path))
                    GhostHudChecks.Preview(System.IO.Path.ChangeExtension(path,"results.png"),renderer.sharedMaterial,mesh);
            }
            finally
            {
                Object.DestroyImmediate(renderer.sharedMaterial);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(owner);
            }
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void TwoMixedTeamsAndOneComputerPairCanRaceEveryCourse(int id)
        {
            var race=new Race(new Course(id),Mode.Relay,difficulty:1,grid:new SeatGrid(63,58));
            var crew=new Controls[6];
            while(!race.Finished && race.Ticks<600*Race.Frequency)
            {
                for(int i=0;i<=2;i+=2)
                {
                    crew[i]=race.Guide(race.Pilots[i],true);
                    crew[i].Boost=false;
                }
                race.Tick(crew:crew);
            }
            TestContext.WriteLine($"Course {id}, links {string.Join(",",race.TeamLinks)}, target {race.LinkTarget}");
            Assert.IsTrue(race.Finished);
            foreach(var boat in race.Pilots) Assert.Greater(boat.Finish,0);
            foreach(int links in race.TeamLinks) Assert.GreaterOrEqual(links,race.LinkTarget);
        }
    }
}
