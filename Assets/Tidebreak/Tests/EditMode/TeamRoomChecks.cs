using System;
using NUnit.Framework;
using Tidebreak.Net;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class TeamRoomChecks
    {
        const string Code="324572";
        static Room Lobby(Mode mode=Mode.Relay)=>new Room(Code,mode,new Course(0),0);
        static Request Guest()=>new Request {code=Code,peer=Guid.NewGuid().ToString("N"),join=true,courseCount=CourseSpec.Count};
        static Follower Peer()=>new Follower("127.0.0.1:37691/"+Code,0);

        static string Send(Room room,Request guest,double now=0)
        {
            guest.heat=room.Heat;
            guest.serial++;
            var reply=room.Dispatch(JsonUtility.ToJson(guest),now);
            guest.join=false;
            return reply;
        }

        static void Sync(Room room,Request guest,Follower peer,double now=0)
        {
            peer.Accept(Send(room,guest,now),now);
            Assert.IsNull(peer.Error);
        }

        static void Finish(Room room)
        {
            room.Run.Countdown=0;
            var race=room.Run.Race;
            foreach(var boat in race.Pilots)
            {
                boat.Lap=Race.Laps;boat.Next=room.Course.Lines.Length*Race.Laps;
                boat.S=race.Total-.1f;boat.V=54;
            }
            room.Update(1,Race.Step,default);
            Assert.IsTrue(race.Finished);
        }

        // Use the real HTTP endpoints inside EditMode. Only the test clock and the finish approach are synthetic.
        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator LoopbackGuestReceivesItsOwnTeamFromLobbyToFinishAndBack()
        {
            var room=Lobby();
            using var server=new Harbour(room,LanAdapter.Loopback,null);
            using var guest=new Follower(server.Url,0);
            var watch=System.Diagnostics.Stopwatch.StartNew();
            double now=0;
            void Poll()
            {
                now=watch.Elapsed.TotalSeconds;
                Assert.Less(now,8,"Loopback session timed out.");
                server.Pump(now);
                Assert.IsNull(server.Fault);
                guest.Poll(now,.01f,new Controls {Throttle=true,Steer=.5f});
                Assert.IsNull(guest.Error);
            }

            while(!guest.Connected) { Poll();yield return null; }
            Assert.AreEqual(1,guest.Last.seat);
            Assert.IsTrue(room.Swap(1,2));
            Assert.IsTrue(room.FillBots());
            Assert.IsTrue(room.FillBots());
            while(guest.Last.slots!=6) { Poll();yield return null; }
            Assert.AreEqual(2,guest.Last.seat);
            Assert.AreEqual(58,guest.Last.bots);
            Assert.IsTrue(room.Start());
            room.Run.Countdown=0;
            while(guest.Run==null || guest.Run.Race.Me.Steer<=0)
            {
                // Editor batch frames can run much faster than the HTTP poll interval.
                double before=now;
                Poll();
                room.Update(now,(float)(now-before),new Controls {Throttle=true});
                yield return null;
            }
            Assert.IsTrue(guest.Run.Race.IsAlly(3));
            Assert.Greater(guest.Run.Race.Pilots[5].S,0);
            Assert.IsFalse(room.Run.Race.Finished);
            var scores=room.Run.Race.TeamLinks;
            scores[0]=6;scores[1]=9;scores[2]=5;
            Finish(room);
            while(!guest.Run.Race.Finished) { Poll();yield return null; }
            TestContext.WriteLine($"Loopback host {room.Run.Race.Ticks}, remote {guest.Run.Race.Ticks}, seat {guest.Last.seat}, links {string.Join(",",guest.Last.teamLinks)}");
            Assert.AreEqual(9,guest.Run.Race.Links);
            CollectionAssert.AreEqual(scores,guest.Run.Race.TeamLinks);
            Assert.AreEqual(room.Run.Race.Ticks,guest.Run.Race.Ticks);
            Assert.IsTrue(room.ReturnToLobby());
            while(guest.Run!=null) { Poll();yield return null; }
            Assert.IsFalse(guest.Last.aborted);
            Assert.AreEqual(58,guest.Last.bots);
            Assert.AreEqual(2,guest.Last.seat);
        }

        [Test]
        public void CompleteOnlyHalfTeamsBeforeAddingFullComputerCrews()
        {
            var room=Lobby();
            Assert.AreEqual(1,room.Difficulty);
            Assert.IsFalse(room.CanStart);
            foreach(int slot in new[]{-1,0,6})
            {
                Assert.IsFalse(room.ToggleBot(slot));
                Assert.IsFalse(room.Swap(1,slot));
            }
            Assert.IsTrue(room.ToggleBot(4));
            Assert.IsFalse(room.Start());
            Assert.IsTrue(room.FillBots());
            Assert.AreEqual(0b110011,room.Grid.Filled);
            Assert.AreEqual(0b110010,room.Grid.Bots);
            Assert.IsTrue(room.CanStart);
            Assert.IsTrue(room.FillBots());
            Assert.AreEqual(SeatGrid.All,room.Grid.Filled);
            Assert.IsFalse(room.FillBots());
            Assert.IsTrue(room.ClearBots());
            Assert.AreEqual(1,room.Seats);
            Assert.IsFalse(room.ClearBots());
            Assert.IsTrue(room.FillBots());
            Assert.AreEqual(2,room.Seats);
            room.SetDifficulty(-1);
            Assert.AreEqual(0,room.Difficulty);
            Assert.IsTrue(room.Start());
            room.Update(Room.Timeout+1,.1f,default);
            Assert.AreEqual(2,room.Seats);
            Assert.IsFalse(room.ToggleBot(1));
            Assert.IsFalse(room.ClearBots());
            Assert.IsFalse(room.FillBots());
            Assert.IsFalse(room.Swap(1,2));
            Assert.IsFalse(room.ReturnToLobby());
            room.SetDifficulty(2);
            Assert.AreEqual(0,room.Difficulty);

            room=Lobby(Mode.Versus);
            Assert.IsTrue(room.FillBots());
            Assert.AreEqual(5,room.Grid.BotCount);
            Assert.AreEqual(Wire.Fail("full"),Send(room,Guest()));
        }

        [Test]
        public void SwappingHumansWithUnchangedMasksUpdatesSeatAndRoutesSteeringAcrossGaps()
        {
            var room=Lobby(Mode.Versus);
            using var peer=Peer();
            var a=Guest();var b=Guest();
            Send(room,a);Send(room,b);
            Sync(room,a,peer);
            Assert.AreEqual(1,peer.Last.seat);
            Assert.IsTrue(room.Swap(1,2));
            Sync(room,a,peer);
            Assert.AreEqual(2,peer.Last.seat);
            Assert.IsFalse(room.ToggleBot(1));
            Assert.IsTrue(room.ToggleBot(5));
            Assert.IsTrue(room.Swap(2,5));
            room.SetDifficulty(99);
            Assert.AreEqual(Race.Master,room.Difficulty);
            Sync(room,a,peer);
            Assert.AreEqual(3,peer.Last.seat);
            Assert.AreEqual(5,peer.Last.Grid.Slot(peer.Last.seat));
            Assert.IsTrue(peer.Last.Grid.Cpu(2));
            Assert.AreEqual(2,peer.Last.difficulty); // Compatible with r5 and earlier.
            Assert.AreEqual(Race.Master,peer.Last.Skill);
            Assert.IsTrue(room.Start());
            a.axis=100;b.axis=-100;
            Send(room,a);Send(room,b);
            room.Run.Countdown=0;
            room.Update(.1,.12f,default);
            Sync(room,a,peer,.1);
            Assert.AreEqual(3,peer.Run.Race.LocalId);
            Assert.AreEqual(Race.Master,peer.Run.Race.Difficulty);
            Assert.Greater(peer.Run.Race.Me.Steer,.5f);
            Assert.Less(peer.Run.Race.Pilots[1].Steer,-.5f);
            Assert.AreEqual(0,peer.Run.Race.TeamLinks.Length);
        }

        [Test]
        public void ThreeCrewScoresStaySeparateAndRematchPreservesMixedLineupUntilExplicitLobbyReturn()
        {
            var room=Lobby();
            using var first=Peer();using var second=Peer();
            var a=Guest();var b=Guest();
            Send(room,a);Send(room,b);
            room.FillBots();room.FillBots();
            Assert.AreEqual(0b111000,room.Grid.Bots);
            Assert.IsTrue(room.Start());
            var links=room.Run.Race.TeamLinks;
            links[0]=1;links[1]=3;links[2]=2;
            Sync(room,a,first);Sync(room,b,second);
            Assert.AreEqual(1,first.Last.links);
            Assert.AreEqual(3,second.Last.links);
            CollectionAssert.AreEqual(links,second.Run.Race.TeamLinks);
            var previous=second.Run.Race;
            Finish(room);
            Assert.IsFalse(room.CanReconfigure);
            Assert.IsFalse(room.CanStart);
            Assert.IsFalse(room.Start());
            Assert.IsFalse(room.ReturnToLobby());
            Sync(room,b,second,1);
            Assert.IsTrue(second.Run.Race.Finished);
            Sync(room,b,second,1);
            Assert.IsFalse(room.CanReconfigure);
            Sync(room,a,first,1);
            Assert.IsTrue(first.Run.Race.Finished);
            Assert.IsTrue(room.CanReconfigure);
            Assert.IsFalse(room.ClearBots());
            Assert.IsTrue(room.Start());
            Sync(room,b,second,1);
            Assert.AreNotSame(previous,second.Run.Race);
            Assert.AreEqual(0b111000,second.Last.bots);
            CollectionAssert.AreEqual(new int[3],second.Run.Race.TeamLinks);

            Finish(room);
            int heat=room.Heat;
            Assert.IsFalse(room.CanReconfigure);
            Sync(room,a,first,1);
            Assert.IsFalse(room.ReturnToLobby());
            Sync(room,b,second,1);
            Assert.IsTrue(room.CanReconfigure);
            Assert.IsTrue(room.ReturnToLobby());
            Assert.AreEqual(heat+1,room.Heat);
            Assert.IsFalse(room.ReturnToLobby());
            Sync(room,b,second,1);
            Assert.IsNull(second.Run);
            Assert.IsFalse(second.Last.aborted);
            Assert.AreEqual(0b111000,second.Last.bots);
            Assert.IsTrue(room.ClearBots());
            Assert.AreEqual(3,room.Seats);
            Assert.IsFalse(room.CanStart);
        }

        [Test]
        public void ResultsDoNotWaitForBotsOrBlockForeverOnASilentGuest()
        {
            var room=Lobby(Mode.Versus);
            var guest=Guest();
            Send(room,guest);
            Assert.IsTrue(room.Swap(1,5));
            Assert.IsTrue(room.ToggleBot(3));
            Assert.IsTrue(room.Start());
            Finish(room);
            int heat=room.Heat;
            room.Update(1+Room.ResultGrace-.01,0,default);
            Assert.IsFalse(room.CanReconfigure);
            Assert.IsFalse(room.Start());
            Assert.AreEqual(heat,room.Heat);
            room.Update(1+Room.ResultGrace,0,default);
            Assert.IsTrue(room.CanReconfigure);
            Assert.IsTrue(room.ReturnToLobby());
            Assert.AreEqual(3,room.Seats);

            var hostOnly=Lobby();
            hostOnly.FillBots();
            Assert.IsTrue(hostOnly.Start());
            Finish(hostOnly);
            Assert.IsTrue(hostOnly.CanReconfigure);
            Assert.IsTrue(hostOnly.Start());
        }

        [Test]
        public void LeavingAfterFinishPreservesTheFrozenSeatsUntilEverySurvivorGetsResults()
        {
            var room=Lobby(Mode.Versus);
            var a=Guest();var b=Guest();
            Send(room,a);Send(room,b);
            Assert.IsTrue(room.Swap(2,5));
            using var peer=Peer();
            Assert.IsTrue(room.Start());
            Sync(room,b,peer);
            int heat=room.Heat;
            Finish(room);
            a.leave=true;
            Assert.AreEqual(Wire.Fail("left"),Send(room,a,1));
            room.Update(1.1,0,default);
            Assert.AreEqual(heat,room.Heat);
            Assert.IsFalse(room.CanReconfigure);
            Sync(room,b,peer,1.2);
            Assert.IsTrue(peer.Run.Race.Finished);
            Assert.AreEqual(2,peer.Last.seat);
            Assert.AreEqual(5,peer.Last.Grid.Slot(peer.Last.seat));
            Assert.IsFalse(room.CanStart);
            room.Update(1.3,0,default);
            Sync(room,b,peer,1.3);
            Assert.IsNull(peer.Run);
            Assert.AreEqual(heat+1,room.Heat);
            Assert.IsFalse(peer.Last.aborted);
            Assert.AreEqual(1,peer.Last.seat);
            Assert.AreEqual(5,peer.Last.Grid.Slot(peer.Last.seat));
        }

        [Test]
        public void TimeoutDuringCountdownPreservesTheHeatAndCanRematchOrReleaseTheSubstitute()
        {
            var room=Lobby();
            using var peer=Peer();
            var a=Guest();var b=Guest();
            Send(room,a);Send(room,b);
            room.FillBots();
            Assert.IsTrue(room.Start());
            Sync(room,b,peer,9);
            var run=room.Run;
            var remote=peer.Run;
            int heat=room.Heat;
            room.Update(17,.01f,default);
            Sync(room,b,peer,17);
            Assert.AreSame(run,room.Run);
            Assert.AreSame(remote,peer.Run);
            Assert.AreEqual(heat,room.Heat);
            Assert.Greater(run.Countdown,0);
            Assert.IsFalse(peer.Last.aborted);
            Assert.AreEqual(2,peer.Last.seat);
            Assert.AreEqual(2,peer.Last.Grid.Slot(peer.Last.seat));
            Assert.IsTrue(peer.Last.Grid.Cpu(3));
            Assert.IsFalse(peer.Last.Grid.Cpu(1));
            Assert.IsTrue(peer.Run.Race.ComputerControlled(1));
            Assert.IsTrue(room.Grid.Cpu(1));
            Assert.IsFalse(room.CanStart);
            Assert.AreEqual(Wire.Fail("expired"),Send(room,a,17));
            a.join=true;
            Assert.AreEqual(Wire.Fail("started"),Send(room,a,17));
            Finish(room);
            Sync(room,b,peer,17.1);
            Assert.IsTrue(room.CanReconfigure);
            Assert.IsTrue(room.Start());
            Sync(room,b,peer,18);
            Assert.IsFalse(peer.Last.aborted);
            Assert.IsTrue(peer.Last.Grid.Cpu(1));
            Assert.AreEqual(2,peer.Run.Race.LocalId);
            Finish(room);
            Sync(room,b,peer,18.1);
            Assert.IsTrue(room.ReturnToLobby());
            Assert.IsFalse(room.Grid.Occupied(1));
            Assert.IsTrue(room.Grid.Cpu(3));
            Assert.IsFalse(room.CanStart);
            Send(room,Guest(),19);
            Assert.IsTrue(room.CanStart);
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator TwoLoopbackGuestsKeepSparseRelayRunningAfterOneLeaves()
        {
            var room=Lobby();
            using var server=new Harbour(room,LanAdapter.Loopback,null);
            using var leaving=new Follower(server.Url,0);
            using var staying=new Follower(server.Url,0);
            var clock=System.Diagnostics.Stopwatch.StartNew();
            double now=0;
            void Poll(bool first,bool second)
            {
                now=clock.Elapsed.TotalSeconds;
                Assert.Less(now,10,"Waiting for the real loopback peers.");
                server.Pump(now);
                Assert.IsNull(server.Fault);
                if(first) leaving.Poll(now,.01f,new Controls {Brake=true,Steer=1});
                if(second) staying.Poll(now,.01f,new Controls {Throttle=true});
                Assert.IsNull(leaving.Error);
                Assert.IsNull(staying.Error);
            }
            while(!leaving.Connected) { Poll(true,false);yield return null; }
            while(!staying.Connected) { Poll(true,true);yield return null; }
            Assert.IsTrue(room.Swap(1,5));
            Assert.IsTrue(room.Swap(2,4));
            Assert.IsTrue(room.FillBots());
            Assert.AreEqual(0b110011,room.Grid.Filled);
            Assert.IsTrue(room.Start());
            var run=room.Run;
            run.Countdown=0;
            room.Update(now,.25f,default);
            while(leaving.Run==null || staying.Run==null) { Poll(true,true);yield return null; }
            var original=staying.Run;
            var boat=run.Race.Pilots[3];
            var before=boat.S;
            int heat=room.Heat;
            run.Race.TeamLinks[1]=2;
            var bye=leaving.Leave();
            while(bye.MoveNext()) { Poll(false,true);yield return null; }
            Assert.AreSame(run,room.Run);
            Assert.AreSame(boat,run.Race.Pilots[3]);
            Assert.AreEqual(before,boat.S);
            Assert.IsTrue(boat.StandIn);
            Assert.AreEqual(heat,room.Heat);
            Assert.AreEqual(0b100010,room.Grid.Bots);
            Assert.AreEqual(0b000010,run.Race.Grid.Bots);
            room.Update(now,7,default);
            while(staying.Last.tick<run.Race.Ticks) { Poll(false,true);yield return null; }
            Assert.AreSame(original,staying.Run);
            Assert.AreEqual(2,staying.Last.seat);
            Assert.IsTrue(staying.Run.Race.IsAlly(3));
            Assert.IsTrue(staying.Run.Race.ComputerControlled(3));
            Assert.Greater(boat.S,before);
            Assert.GreaterOrEqual(staying.Last.links,2);
            Assert.AreEqual(run.Race.Links,staying.Last.teamLinks[0]);
            var snapshot=WatchSnapshot.Capture(run,0,heat,false);
            Assert.IsTrue(snapshot.Valid(room.Course));
            Assert.IsTrue(snapshot.boats[3].standIn);
            Finish(room);
            while(!staying.Run.Race.Finished) { Poll(false,true);yield return null; }
            Assert.IsTrue(staying.Run.Race.Recap.Ready);
            Assert.IsTrue(room.CanReconfigure);
            Assert.IsTrue(room.ReturnToLobby());
            while(staying.Run!=null) { Poll(false,true);yield return null; }
            Assert.IsFalse(staying.Last.aborted);
            Assert.AreEqual(0b010011,staying.Last.filled);
            Assert.AreEqual(2,staying.Last.bots);
            Assert.IsFalse(room.CanStart);
        }

        [Test]
        public void BothOpponentsCanLeaveWithoutBlockingTheHostOrReusingOldCommands()
        {
            var room=Lobby();
            Assert.IsTrue(room.ToggleBot(1));
            var a=Guest();var b=Guest();
            Send(room,a);Send(room,b);
            Assert.IsTrue(room.Start());
            var run=room.Run;
            run.Countdown=0;
            a.buttons=b.buttons=2;
            Send(room,a);Send(room,b);
            a.leave=b.leave=true;
            Send(room,a);Send(room,b);
            a.leave=false;
            Assert.AreEqual(Wire.Fail("left"),Send(room,a,.2));
            Assert.IsFalse(room.HasGuests);
            Assert.IsTrue(run.Race.ComputerControlled(2));
            Assert.IsTrue(run.Race.ComputerControlled(3));
            for(int i=0;i<240 && !run.Race.Finished;i++)
                room.Update(i,1,run.Race.Guide(run.Race.Me,true));
            Assert.IsTrue(run.Race.Finished);
            foreach(var p in run.Race.Pilots) Assert.Greater(p.Finish,0);
            Assert.IsTrue(run.Race.Recap.Ready);
            Assert.IsTrue(room.CanReconfigure);
            Assert.IsTrue(room.ReturnToLobby());
            Assert.AreEqual(3,room.Grid.Filled);
            Assert.AreEqual(2,room.Grid.Bots);
        }

        [Test]
        public void FinishedBoatKeepsItsCrossingAndCreditAfterLeavingDuringTheHeat()
        {
            var room=Lobby();
            var guest=Guest();
            Send(room,guest);
            Assert.IsTrue(room.Start());
            room.Run.Countdown=0;
            var race=room.Run.Race;
            var first=race.Pilots[1];
            first.Lap=Race.Laps;first.Next=room.Course.Lines.Length*Race.Laps;
            first.S=race.Total-.1f;first.V=54;
            room.Update(1,Race.Step,default);
            float crossing=first.Finish;
            Assert.Greater(crossing,0);
            guest.leave=true;
            Send(room,guest,1);
            Assert.AreSame(race,room.Run.Race);
            Assert.IsFalse(first.StandIn);
            Finish(room);
            Assert.AreEqual(crossing,first.Finish);
            Assert.IsTrue(room.CanReconfigure);
        }

        [Test]
        public void InvalidSeatDeclarationsAndMidHeatRuleChangesCannotReplaceAnAcceptedFrame()
        {
            var room=Lobby();
            var guest=Guest();
            using var peer=Peer();
            Send(room,guest);
            room.FillBots();room.Start();
            Sync(room,guest,peer);
            var accepted=peer.Last;
            Snapshot Packet()=>JsonUtility.FromJson<Snapshot>(Send(room,guest));
            foreach(var mutate in new Action<Snapshot>[] {
                s=>s.filled=0b1111111,s=>s.bots=1,s=>s.bots=2,s=>s.slots=4,
                s=>s.boats[0].StandIn=true,s=>s.boats[1].StandIn=true,s=>s.boats[2].StandIn=true,
                s=>s.difficulty=3,s=>s.master=true,s=>s.aborted=true,s=>s.teamLinks=null,
                s=>s.teamLinks=new int[2],s=>s.links=2,s=>s.teamLinks[2]=-1,s=>s.teamLinks[1]=int.MaxValue
            })
            {
                var packet=Packet();mutate(packet);
                Assert.IsFalse(Follower.Valid(packet));
            }
            foreach(var mutate in new Action<Snapshot>[] {s=>s.difficulty=2,s=>s.bots=0})
            {
                var packet=Packet();mutate(packet);
                Assert.IsTrue(Follower.Valid(packet));
                peer.Accept(JsonUtility.ToJson(packet),1);
                Assert.AreEqual("malformed",peer.Error);
                Assert.AreSame(accepted,peer.Last);
            }
        }
    }
}
