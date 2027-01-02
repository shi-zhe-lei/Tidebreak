using System;
using System.Net;
using System.Text;
using NUnit.Framework;
using Tidebreak.Net;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class IdentityChecks
    {
        const string Code="013579",Origin="http://127.0.0.1:37691/";
        static Request Join(string name)=>new Request {
            code=Code,peer=Guid.NewGuid().ToString("N"),nickname=name,join=true,courseCount=CourseSpec.Count
        };

        [TestCase("OFFICE\\Orca_02","Orca_02")]
        [TestCase("暮帆@intranet.example","暮帆")]
        [TestCase("  Blue\t  Sea\u202e!","Blue Sea")]
        [TestCase("abcdefghijklmnopqr","abcdefghijklmnop")]
        [TestCase("\u200b\u202e","")]
        [TestCase("ai3","")]
        [TestCase(null,"")]
        public void NamesAreBoundedAndDoNotRevealTheDomain(string input,string expected)
        {
            Assert.AreEqual(expected,PilotNames.Clean(input));
        }

        [Test]
        public void SeatMovementBotsAndViewersShareOneFrozenLineup()
        {
            var room=new Room(Code,Mode.Relay,new Course(1),0,hostName:"潮汐");
            var a=Join("Orca");
            var b=Join("orca");
            string Send(Request p)=>room.Dispatch(JsonUtility.ToJson(p),0);
            using var peer=new Follower(Origin+"?join="+Code,0);
            Send(a);Send(b);
            Assert.IsTrue(room.Swap(1,4));
            Assert.IsTrue(room.Swap(2,1));
            Assert.IsTrue(room.ToggleBot(5));
            a.nickname="Changed";
            peer.Accept(Send(a),.1);
            Assert.IsNull(peer.Error);
            Assert.AreEqual("Orca #5",peer.Roster.Label(4));
            Assert.AreEqual("orca #2",peer.Roster.Label(1));
            Assert.AreEqual("",peer.Roster.Slots[5]);
            Assert.IsTrue(room.Start());
            peer.Accept(Send(a),.2);
            Assert.IsNull(peer.Error);
            Assert.AreEqual(2,peer.Run.Race.LocalId);
            using var feed=new WatchFeed(Origin+"?watch="+Code,0);
            string picture=JsonUtility.ToJson(WatchSnapshot.Capture(peer.Run,1,room.Heat,false));
            StringAssert.DoesNotContain(a.peer,picture);
            feed.Accept(picture,.3);
            Assert.IsNull(feed.Error);
            foreach(var race in new[]{room.Run.Race,peer.Run.Race,feed.Race})
            {
                Assert.AreEqual("潮汐",Deck.SeatLabel(race,0));
                Assert.AreEqual("Orca #5",Deck.SeatLabel(race,2));
                Assert.AreEqual("AI6",Deck.SeatLabel(race,3));
            }
            var frozen=room.Run.Race;
            a.leave=true;
            Send(a);
            Assert.IsNull(room.Roster.Label(4));
            Assert.AreEqual("orca",room.Roster.Label(1));
            Assert.AreEqual("Orca #5",frozen.Roster.Label(4));
            Assert.AreEqual("AI5",Deck.SeatLabel(frozen,2),"A stand-in is labelled as AI.");
        }

        [Test]
        public void ProbeChecksReleaseBeforeAdmissionOrNameDisclosure()
        {
            Assert.AreEqual(Application.version,Wire.Release);
            var room=new Room(Code,Mode.Versus,new Course(0),0,hostName:"Mariner");
            var action=Join("");
            action.probe=true;
            string Send()=>room.Dispatch(JsonUtility.ToJson(action),0);
            var reply=Send();
            StringAssert.DoesNotContain("Mariner",reply);
            Assert.IsTrue(JsonUtility.FromJson<Snapshot>(reply).ready);
            Assert.AreEqual(1,room.Seats);
            action.probe=false;
            foreach(var wrong in new[]{"1.0.0","",null})
            {
                action.release=wrong;
                Assert.AreEqual(Wire.Fail("version"),Send());
                Assert.AreEqual(1,room.Seats);
            }
            Assert.AreEqual(Wire.Fail("version"),room.Dispatch("{\"version\":"+Wire.Version+"}",0));
            action.release=Wire.Release;
            var packet=JsonUtility.FromJson<Snapshot>(Send());
            Assert.AreEqual(2,room.Seats);
            packet.release="1.0.0";
            using var follower=new Follower(Origin+"?join="+Code,0);
            follower.Accept(JsonUtility.ToJson(packet),0);
            Assert.AreEqual("version",follower.Error);
            Assert.AreEqual("1.0.0",follower.RemoteRelease);
            Assert.IsNull(follower.Run);
            Assert.IsNull(follower.Last);
            Assert.AreEqual("",Wire.DisplayRelease("invalid\ntext"));
        }

        [Test]
        public void DiscoveryShowsOldRoomsAsUnavailableAndNeverIncludesNames()
        {
            var room=new Room(Code,Mode.Versus,new Course(0),0,hostName:"Mariner");
            var board=new RoomBoard(LanAdapter.Loopback);
            var packet=RoomBoard.Encode(room,Wire.DefaultPort);
            StringAssert.DoesNotContain("Mariner",Encoding.ASCII.GetString(packet));
            board.Receive(packet,packet.Length,IPAddress.Loopback,0);
            Assert.IsTrue(board.Rooms[0].Compatible);
            packet[23]^=1;
            board.Receive(packet,packet.Length,IPAddress.Loopback,1);
            Assert.IsFalse(board.Rooms[0].Compatible);
            packet[10]=5;
            board.Receive(packet,21,IPAddress.Loopback,2);
            Assert.IsFalse(board.Rooms[0].Compatible);
            Assert.AreEqual("",board.Rooms[0].Release);
        }

    }
}
