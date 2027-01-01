using System;
using System.Net;
using NUnit.Framework;
using UnityEngine;
using Tidebreak.Net;

namespace Tidebreak.Tests
{
    public class RoomChecks
    {
        Room room;
        readonly string code="482751";

        [SetUp]
        public void SetUp()=>room=new Room(code,Mode.Versus,new Course(0),1);

        Request Guest()=>new Request{code=code,peer=Guid.NewGuid().ToString("N"),serial=1,join=true};
        Snapshot Send(Request command,double time=0)=>JsonUtility.FromJson<Snapshot>(room.Dispatch(JsonUtility.ToJson(command),time));

        [TestCase("http://127.0.0.1:37691/?join=482751",true)]
        [TestCase("127.0.0.1:37700/482751",true)]
        [TestCase("http://example.org:37691/?join=482751",false)]
        [TestCase("http://192.0.2.42:37691/?join=482751",false)]
        [TestCase("127.0.0.1:37691/48275",false)]
        [TestCase("127.0.0.1:37701/482751",false)]
        [TestCase("127.0.0.1:37691/482751#hash",false)]
        [TestCase("https://127.0.0.1:37691/482751",false)]
        public void InviteOnlySelectsLocalGameEndpoints(string link,bool valid)
        {
            Assert.AreEqual(valid,Wire.Address(link,out var address,out string key));
            if(valid) {Assert.IsTrue(address.EndsWith("/sync")); Assert.AreEqual(code,key);}
        }

        [Test]
        public void DeniedPacketsDoNotCreateOrStartASeat()
        {
            Assert.IsFalse(room.Start());
            var guest=Guest();
            guest.code="000000"; Assert.AreEqual("code",Send(guest).error);
            guest.code=code;guest.version=-1;Assert.AreEqual("version",Send(guest).error);
            Assert.IsTrue(room.Dispatch(new string('a',1_025),0).Contains("malformed"));
            Assert.AreEqual(1,room.Seats);
        }

        [Test]
        public void LongCourseRejectsLegacyJoinAndSynchronisesTheLastKilometre()
        {
            var track=new Course(5);
            room=new Room(code,Mode.Versus,track,0);
            var guest=Guest();
            Assert.AreEqual("version",Send(guest).error);
            Assert.AreEqual(1,room.Seats);
            guest.courseCount=CourseSpec.Count;
            Assert.AreEqual(1,Send(guest).seat);
            Assert.IsTrue(room.Start());
            room.Run.Race.Me.S=room.Run.Race.Total-500;
            var snapshot=Send(guest);
            Assert.IsTrue(Follower.Valid(snapshot));
            Assert.AreEqual(22_236,snapshot.boats[0].S);
            snapshot.course=CourseSpec.Count;
            Assert.IsFalse(Follower.Valid(snapshot));
        }

        [TestCase(Mode.Versus,6)]
        [TestCase(Mode.Relay,6)]
        public void CapacityAndRepeatedJoins(Mode mode,int count)
        {
            room=new Room(code,mode,new Course(1),2);
            var first=Guest(); Assert.AreEqual(1,Send(first).seat);Assert.AreEqual(1,Send(first).seat);
            for(int i=2;i<count;i++) Assert.AreEqual(i,Send(Guest()).seat);
            Assert.AreEqual(count,room.Seats);
            Assert.AreEqual("full",Send(Guest()).error);
            Assert.IsTrue(room.Start());Assert.IsFalse(room.Start());
            Assert.AreEqual("started",Send(Guest()).error);
            Assert.IsTrue(Follower.Valid(Send(first)));
        }

        [Test]
        public void LostGuestReturnsTheWholeCrewToTheLobby()
        {
            var first=Guest(); var second=Guest();
            Send(first);Send(second);room.Start();
            Send(second,9);
            room.Update(Room.Timeout+.1,.04f,default);
            Assert.AreEqual(2,room.Seats);
            Assert.IsNull(room.Run); Assert.AreEqual("left",room.Alert);
            first.join=false; Assert.AreEqual("expired",Send(first,17).error);
            Assert.AreEqual(1,Send(second,17).seat);
            Assert.IsTrue(room.Start()); Assert.Greater(room.Heat,1);
            second.leave=true; Send(second,18);
            Assert.IsNull(room.Run);Assert.IsFalse(room.Start());
        }

        [Test]
        public void HostTapBetweenSimulationTicksSurvivesOnceWithBotRivals()
        {
            Assert.IsTrue(room.ToggleBot(5));
            Assert.IsTrue(room.Start());
            var host=room.Run.Race.Me;
            host.V=54;
            room.Update(.002,.002f,new Controls {Jump=true});
            room.Run.Countdown=0;
            room.Update(.012,.01f,default);
            Assert.AreEqual(0,host.Jumps);
            room.Update(.013,.001f,new Controls {Jump=true});
            Assert.AreEqual(0,host.Jumps);
            room.Update(.023,.01f,default);
            Assert.AreEqual(1,host.Jumps);
            room.Update(2,1.9f,default);
            Assert.AreEqual(1,host.Jumps);
        }

        [Test]
        public void PendingJumpSurvivesMultiplePacketsAndIsNotDuplicated()
        {
            var player=Guest(); Send(player);room.Start();room.Run.Countdown=0;
            var boat=room.Run.Race.Pilots[1];boat.V=54;
            player.heat=room.Heat;player.join=false; player.jumps=1;
            player.serial=2;Send(player);
            player.serial=3;Send(player);
            room.Update(.01,.001f,default);
            Assert.AreEqual(0,boat.Jumps);
            room.Update(.02,.01f,default);
            Assert.AreEqual(1,boat.Jumps);
            room.Update(.06,1.6f,default);
            player.serial=4;Send(player,.06);
            room.Update(.07,.2f,default);
            Assert.AreEqual(1,boat.Jumps);
        }

        [Test]
        public void ObsoleteHeatAndOutOfOrderControlsCannotRewriteAnInput()
        {
            var player=Guest();Send(player);room.Start();room.Run.Countdown=0;
            player.heat=room.Heat;player.serial=3;player.buttons=1;player.axis=-180;Send(player);
            player.serial=2;player.axis=100;Send(player);
            player.serial=4;player.heat=0;Send(player);
            room.Update(.1f,.15f,default);
            var pilot=room.Run.Race.Pilots[1];
            Assert.Less(pilot.Steer,-.5f);
            room.Update(.8,.23f,default);
            Assert.Greater(pilot.Steer,-.1f);
        }

        [TestCase(Mode.Versus,0,true,false)]
        [TestCase(Mode.Versus,1,true,true)]
        [TestCase(Mode.Relay,5,true,true)]
        [TestCase(Mode.Relay,5,false,false)]
        public void RoomOwnsChallengesAcrossLobbyRaceAndRematch(Mode mode,int course,bool enabled,bool expected)
        {
            room=new Room(code,mode,new Course(course),0,challenges:enabled);
            var guest=Guest();
            // A peer with no declared course count can still select the original cup on the current protocol.
            if(course>=3) guest.courseCount=CourseSpec.Count;
            using var peer=new Follower("127.0.0.1:37691/"+code,0);
            void Sync(int now)
            {
                guest.heat=room.Heat;
                peer.Accept(room.Dispatch(JsonUtility.ToJson(guest),now),now);
                Assert.IsNull(peer.Error);
                Assert.AreEqual(expected,peer.Last.challenges);
                guest.join=false;guest.serial++;
            }

            Sync(0);
            Assert.IsNull(peer.Run);
            Assert.IsTrue(room.Start());
            var race=room.Run.Race;
            Assert.AreEqual(expected,race.Challenges);
            room.Run.Countdown=0;
            if(expected)
            {
                race.Me.Stamps=1;
                race.Pilots[1].Stamps=0x82;
                race.Pilots[1].ChallengeFill=.75f;
            }
            Sync(1);
            var first=peer.Run.Race;
            first.SetChallenges(!expected); // Guest preferences must not rewrite the room's rules.
            Assert.AreEqual(expected,first.Challenges);
            Assert.AreEqual(race.Me.Stamps,first.Pilots[0].Stamps);
            Assert.AreEqual(race.Pilots[1].Stamps,first.Me.Stamps);
            Assert.AreEqual(race.Pilots[1].ChallengeFill,first.Me.ChallengeFill);

            foreach(var boat in race.Pilots)
            {
                boat.Lap=Race.Laps;boat.Next=room.Course.Lines.Length*Race.Laps;
                boat.S=race.Total-.1f;boat.V=54;
            }
            room.Update(2,Race.Step,default);
            Sync(2);
            Assert.IsTrue(first.Finished);
            Assert.IsTrue(room.Start());
            Sync(3);
            Assert.AreNotSame(first,peer.Run.Race);
            Assert.AreEqual(expected,peer.Run.Race.Challenges);
            foreach(var boat in peer.Run.Race.Pilots)
            {
                Assert.AreEqual(0,boat.Stamps);
                Assert.AreEqual(0f,boat.ChallengeFill);
            }
        }

        [Test]
        public void VersionThreeCannotReserveASeatOrSupplyANewRoomSnapshot()
        {
            const string oldHeat="{\"version\":3,\"seat\":1,\"course\":1,\"slots\":2,\"mode\":3,"+
                "\"heat\":1,\"started\":true,\"boats\":[{\"Id\":0},{\"Id\":1}]}";
            using var peer=new Follower("127.0.0.1:37691/"+code,0);
            peer.Accept(oldHeat,0);
            Assert.AreEqual("version",peer.Error);
            Assert.IsNull(peer.Last);
            Assert.IsNull(peer.Run);
            var guest=Guest();
            guest.version=3;
            Assert.AreEqual("version",Send(guest).error);
            Assert.AreEqual(1,room.Seats);
        }

        [TestCase(1,Mode.Versus)]
        [TestCase(2,Mode.Relay)]
        public void RebuiltCoursesRejectThePreviousLayoutOnBothEnds(int id,Mode mode)
        {
            room=new Room(code,mode,new Course(id),0);
            var guest=Guest();
            guest.courseCount=CourseSpec.Count;
            guest.version=4;
            Assert.AreEqual("version",Send(guest).error);
            Assert.AreEqual(1,room.Seats);

            guest.version=Wire.Version;
            Assert.AreEqual(1,Send(guest).seat);
            Assert.IsTrue(room.Start());
            var heat=Send(guest);
            Assert.IsTrue(Follower.Valid(heat));
            using var peer=new Follower("127.0.0.1:37691/"+code,0);
            heat.version=4;
            peer.Accept(JsonUtility.ToJson(heat),0);
            Assert.AreEqual("version",peer.Error);
            Assert.IsNull(peer.Last);
            Assert.IsNull(peer.Run);
        }

        [Test]
        public void InconsistentRoomRuleDoesNotReplaceTheLastSnapshot()
        {
            room=new Room(code,Mode.Versus,new Course(1),0);
            var guest=Guest();
            using var peer=new Follower("127.0.0.1:37691/"+code,0);
            peer.Accept(JsonUtility.ToJson(Send(guest)),0);
            Assert.IsNull(peer.Error);
            Assert.IsTrue(room.Start());
            var changed=Send(guest);
            changed.challenges=false;
            Assert.IsTrue(Follower.Valid(changed));
            peer.Accept(JsonUtility.ToJson(changed),1);
            Assert.AreEqual("malformed",peer.Error);
            Assert.IsTrue(peer.Last.challenges);
            Assert.IsNull(peer.Run);
        }

        [Test]
        public void RejectInvalidStampMasksFillAndDisabledProgress()
        {
            room=new Room(code,Mode.Versus,new Course(1),0);
            var guest=Guest();
            Assert.IsTrue(Send(guest).challenges);
            Assert.IsTrue(room.Start());
            var snap=Send(guest);
            var boat=snap.boats[1];
            boat.Stamps=255;boat.ChallengeFill=1;
            Assert.IsTrue(Follower.Valid(snap));
            foreach(int mask in new[]{-1,256,int.MaxValue})
            {
                boat.Stamps=mask;
                Assert.IsFalse(Follower.Valid(snap));
            }
            boat.Stamps=0;
            foreach(float fill in new[]{-.01f,1.01f,float.NaN,float.PositiveInfinity,float.NegativeInfinity})
            {
                boat.ChallengeFill=fill;
                Assert.IsFalse(Follower.Valid(snap));
            }
            boat.ChallengeFill=0;
            snap.course=0;
            Assert.IsFalse(Follower.Valid(snap));
            snap.course=1;snap.challenges=false;
            Assert.IsTrue(Follower.Valid(snap));
            boat.Stamps=1;
            Assert.IsFalse(Follower.Valid(snap));
            boat.Stamps=0;boat.ChallengeFill=.5f;
            Assert.IsFalse(Follower.Valid(snap));
        }

        [Test]
        public void IncomingSnapshotsHaveBoundedValues()
        {
            var player=Guest();Send(player);room.Start();
            var snapshot=Send(player); Assert.IsTrue(Follower.Valid(snapshot));
            snapshot.seat=12; Assert.IsFalse(Follower.Valid(snapshot));snapshot.seat=1;
            snapshot.boats[1].X=float.PositiveInfinity;Assert.IsFalse(Follower.Valid(snapshot));
            snapshot.boats[1].X=0;snapshot.boats[1].Next=-9;Assert.IsFalse(Follower.Valid(snapshot));
        }

        [Test]
        public void LoopbackIsIsolatedAndListenerCanReopenTheSamePort()
        {
            var local=LanAdapter.Loopback;
            Assert.IsTrue(local.Accept(IPAddress.Loopback));
            Assert.IsFalse(local.Accept(IPAddress.Parse("192.0.2.4")));
            int port;
            using(var a=new Harbour(room,local,null))
            {
                port=a.Port;Assert.IsFalse(a.WebReady);
                using var b=new Harbour(room,local,null);
                Assert.AreNotEqual(a.Port,b.Port);
            }
            using var c=new Harbour(room,local,null);
            Assert.AreEqual(port,c.Port);
        }
    }
}
