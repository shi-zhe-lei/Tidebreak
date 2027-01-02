using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;
using Tidebreak.Net;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class DiscoveryChecks
    {
        static LanAdapter Subnet(string mask="255.255.255.0")=>
            new LanAdapter(IPAddress.Parse("10.23.5.84"),IPAddress.Parse(mask));

        static Room Lobby(Mode mode=Mode.Versus,string code="027152")=>
            new Room(code,mode,new Course(CourseSpec.Count-1),0);

        [Test]
        public void AndroidLinkPrefixesMustPreserveTheActualLanBoundary()
        {
            Assert.IsTrue(LanAdapter.TryLink("10.23.5.84",22,out var wifi));
            Assert.AreEqual(IPAddress.Parse("255.255.252.0"),wifi.Mask);
            Assert.AreEqual(IPAddress.Parse("10.23.7.255"),Discovery.Broadcast(wifi));
            Assert.IsTrue(wifi.Accept(IPAddress.Parse("10.23.7.11")));
            Assert.IsFalse(wifi.Accept(IPAddress.Parse("10.23.8.11")));
            foreach(string unavailable in new[]{null,"","127.0.0.1","::1","192.0.2.33"})
                Assert.IsFalse(LanAdapter.TryLink(unavailable,24,out _));
            foreach(int invalid in new[]{-1,0,15,31,32,64})
                Assert.IsFalse(LanAdapter.TryLink("10.23.5.84",invalid,out _));
            Assert.IsTrue(Wire.Address("10.23.5.84:37691/027152",out var endpoint,out var code));
            Assert.AreEqual("http://10.23.5.84:37691/sync",endpoint);
            Assert.AreEqual("027152",code);
        }

        [Test]
        public void OldOrMismatchedRoomIsListedWithoutOfferingAJoin()
        {
            var board=new RoomBoard(LanAdapter.Loopback);
            var packet=RoomBoard.Encode(Lobby(),Wire.DefaultPort);
            board.Receive(packet,packet.Length,IPAddress.Loopback,0);
            Assert.AreEqual(Wire.Release,board.Rooms[0].Release);
            Assert.IsTrue(board.Rooms[0].Compatible);
            packet[23]^=1;
            board.Receive(packet,packet.Length,IPAddress.Loopback,1);
            Assert.AreEqual(1,board.Rooms.Count);
            Assert.IsFalse(board.Rooms[0].Compatible);
            packet[10]=5;
            board.Receive(packet,21,IPAddress.Loopback,2);
            Assert.IsFalse(board.Rooms[0].Compatible);
            Assert.AreEqual("",board.Rooms[0].Release);
        }

        [Test]
        public void MatchingProtocolAloneCannotReserveASeatOrStartARace()
        {
            Assert.AreEqual(Application.version,Wire.Release);
            var room=Lobby();
            var action=new Request{code=room.Code,peer=Guid.NewGuid().ToString("N"),
                courseCount=CourseSpec.Count,probe=true};
            string Send()=>room.Dispatch(JsonUtility.ToJson(action),0);
            using var follower=new Follower("127.0.0.1:37691/"+room.Code,0);
            follower.Accept(Send(),0);
            Assert.IsNull(follower.Error);
            Assert.IsFalse(follower.Connected);
            Assert.AreEqual(1,room.Seats);
            action.probe=false;action.join=true;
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
            follower.Accept(JsonUtility.ToJson(packet),.1);
            Assert.AreEqual("version",follower.Error);
            Assert.AreEqual("1.0.0",follower.RemoteRelease);
            Assert.IsNull(follower.Last);
            Assert.IsNull(follower.Run);
            Assert.AreEqual("",Wire.DisplayRelease("invalid\ntext"));
        }

        [Test]
        public void BroadcastUsesOnlyTheSelectedLan()
        {
            Assert.AreEqual(IPAddress.Loopback,Discovery.Broadcast(LanAdapter.Loopback));
            Assert.AreEqual(IPAddress.Parse("10.23.5.255"),Discovery.Broadcast(Subnet()));
            Assert.AreEqual(IPAddress.Parse("10.23.7.255"),Discovery.Broadcast(Subnet("255.255.252.0")));
            Assert.AreEqual(IPAddress.Parse("10.23.255.255"),Discovery.Broadcast(Subnet("255.255.0.0")));
            foreach(string invalid in new[]{"255.255.255.254","255.255.255.255","255.255.252.240"})
                Assert.Throws<SocketException>(()=>Discovery.Broadcast(Subnet(invalid)));
        }

        [Test]
        public void IncompatibleMalformedAndNonLocalOffersStayHidden()
        {
            var board=new RoomBoard(Subnet());
            var packet=RoomBoard.Encode(Lobby(),Wire.DefaultPort);
            var source=IPAddress.Parse("10.23.5.3");
            foreach(string foreign in new[]{"10.23.6.3","10.23.5.255","10.23.5.0","127.0.0.1","::1","192.0.2.1"})
                board.Receive(packet,packet.Length,IPAddress.Parse(foreign),0);
            board.Receive(packet,packet.Length-1,source,0);
            board.Receive(packet,packet.Length+1,source,0);
            foreach(var (index,value) in new[]{(0,0),(9,0),(10,Wire.Version+1),(11,10),
                (10,3),(10,4),(12,CourseSpec.Count),(13,2),(14,6),(14,8),(14,9),(14,18),(14,65),(15,47),(20,58)})
            {
                var bad=(byte[])packet.Clone();
                bad[index]=(byte)value;
                board.Receive(bad,bad.Length,source,0);
            }
            var full=RoomBoard.Encode(Lobby(Mode.Relay),Wire.DefaultPort);
            full[14]=6;
            board.Receive(full,full.Length,source,0);
            Assert.IsEmpty(board.Rooms);
            board.Receive(packet,packet.Length,source,0);
            var listing=board.Rooms[0];
            Assert.AreEqual("10.23.5.3",listing.Host);
            Assert.AreEqual(CourseSpec.Count-1,listing.Course);
            Assert.IsTrue(Wire.Address(listing.Url,out var address,out var code));
            Assert.AreEqual("http://10.23.5.3:37691/sync",address);
            Assert.AreEqual("027152",code);
        }

        [Test]
        public void RefreshPreservesOrderAndStaleGoodbyeCannotRemoveANewRoom()
        {
            var board=new RoomBoard(Subnet());
            var a=IPAddress.Parse("10.23.5.17");var b=IPAddress.Parse("10.23.5.11");
            var first=RoomBoard.Encode(Lobby(),Wire.DefaultPort);
            var extra=RoomBoard.Encode(Lobby(Mode.Relay),Wire.DefaultPort+9);
            board.Receive(first,first.Length,a,0);
            board.Receive(first,first.Length,b,0);
            board.Receive(extra,extra.Length,a,0);
            first[14]=3;
            board.Receive(first,first.Length,a,1);
            Assert.AreEqual(3,board.Rooms.Count);
            Assert.AreEqual(3,board.Rooms[0].Seats);
            Assert.AreEqual(1,board.Rooms[1].Seats);
            Assert.AreEqual(Wire.DefaultPort+9,board.Rooms[2].Port);
            var replacement=RoomBoard.Encode(Lobby(Mode.Relay,"087194"),Wire.DefaultPort);
            board.Receive(replacement,replacement.Length,a,2);
            first[14]=0;
            board.Receive(first,first.Length,a,2);
            board.Expire(RoomBoard.Lifetime);
            Assert.AreEqual(1,board.Rooms.Count);
            Assert.AreEqual("087194",board.Rooms[0].Code);
            Assert.AreEqual(6,board.Rooms[0].Capacity);
            board.Expire(2+RoomBoard.Lifetime);
            Assert.IsEmpty(board.Rooms);
        }

        [Test]
        public void FullListAllowsRefreshAndReclaimsExpiredRows()
        {
            var board=new RoomBoard(Subnet());
            var packet=RoomBoard.Encode(Lobby(),Wire.DefaultPort);
            for(int i=1;i<=RoomBoard.Limit+4;i++)
                board.Receive(packet,packet.Length,IPAddress.Parse("10.23.5."+i),0);
            Assert.AreEqual(RoomBoard.Limit,board.Rooms.Count);
            board.Receive(packet,packet.Length,IPAddress.Parse("10.23.5.2"),1);
            board.Expire(RoomBoard.Lifetime);
            Assert.AreEqual(1,board.Rooms.Count);
            board.Receive(packet,packet.Length,IPAddress.Parse("10.23.5.240"),RoomBoard.Lifetime);
            Assert.AreEqual(2,board.Rooms.Count);
        }

        /// <summary>Use real loopback sockets but a fixed lobby clock so expiry cannot mask a missing goodbye.</summary>
        [TestCase(Mode.Relay)]
        [TestCase(Mode.Versus)]
        public void LoopbackAdvertisesOnlyWhileJoinableAndWithdrawsOnDispose(Mode mode)
        {
            var room=Lobby(mode);
            var local=LanAdapter.Loopback;
            using var harbour=new Harbour(room,local,null);
            using var guest=new Discovery(local,false);
            using var host=new Discovery(local,true);
            void WaitFor(int seats)
            {
                Assert.IsTrue(SpinWait.SpinUntil(()=>
                {
                    guest.Poll(0);
                    return seats==0?guest.Rooms.Count==0:guest.Rooms.Count==1 && guest.Rooms[0].Seats==seats;
                },1_000),"Expected advertised occupancy "+seats);
            }
            host.Announce(room,harbour.Port,0);
            WaitFor(1);
            Assert.AreEqual(harbour.Url,guest.Rooms[0].Url);
            Assert.AreEqual(mode==Mode.Relay,guest.Rooms[0].Relay);
            Assert.AreEqual(room.MaxSeats,guest.Rooms[0].Capacity);
            Assert.AreEqual(1,room.Seats);
            var command=new Request {code=room.Code,peer=Guid.NewGuid().ToString("N"),serial=1,
                courseCount=CourseSpec.Count,join=true};
            room.Dispatch(JsonUtility.ToJson(command),0);
            Assert.AreEqual(2,room.Seats);
            host.Announce(room,harbour.Port,0);
            WaitFor(2);
            Assert.AreEqual(0,guest.Rooms[0].Bots);
            // Changing just the composition must not wait for the next heartbeat.
            command.leave=true;
            room.Dispatch(JsonUtility.ToJson(command),0);
            Assert.IsTrue(room.ToggleBot(1));
            host.Announce(room,harbour.Port,0);
            Assert.IsTrue(SpinWait.SpinUntil(()=>
            {
                guest.Poll(0);
                return guest.Rooms.Count==1 && guest.Rooms[0].Seats==2 && guest.Rooms[0].Bots==1;
            },1_000));
            Assert.IsTrue(room.FillBots());
            host.Announce(room,harbour.Port,0);
            WaitFor(0);
            Assert.IsTrue(room.ClearBots());
            command.leave=false;
            command.peer=Guid.NewGuid().ToString("N"); // A fresh connection has its own identity.
            room.Dispatch(JsonUtility.ToJson(command),0);
            host.Announce(room,harbour.Port,0);
            WaitFor(2);
            Assert.IsTrue(room.Start());
            host.Announce(room,harbour.Port,0);
            WaitFor(0);
            command.leave=true;
            room.Dispatch(JsonUtility.ToJson(command),0);
            host.Announce(room,harbour.Port,0);
            if(mode==Mode.Relay)
            {
                WaitFor(0);
                Assert.IsTrue(room.Run.Race.ComputerControlled(1));
                room.Run.Countdown=0;
                var race=room.Run.Race;
                foreach(var boat in race.Pilots)
                {
                    boat.Lap=Race.Laps;boat.Next=room.Course.Lines.Length*Race.Laps;
                    boat.S=race.Total-.1f;boat.V=54;
                }
                room.Update(1,Race.Step,default);
                Assert.IsTrue(room.ReturnToLobby());
                host.Announce(room,harbour.Port,0);
            }
            WaitFor(1);
            host.Dispose();
            WaitFor(0);
        }
    }
}
