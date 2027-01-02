using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using NUnit.Framework;
using Tidebreak.Net;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class DisconnectChecks
    {
        const string Code="012345",Key="0123456789abcdef0123456789abcdef",Other="aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        static readonly string Watch=WatchSnapshot.Request(Code)+"|";
        const string Phone=Key+"|"+Code+"|";

        static string Post(Harbour service,string path,string body,string origin=null)
        {
            using var client=new TcpClient { ReceiveTimeout=3_000,SendTimeout=3_000 };
            client.Connect(IPAddress.Loopback,service.Port);
            using var stream=client.GetStream();
            var host=new Uri(service.Url).Authority;
            origin??="http://"+host;
            var request=Encoding.ASCII.GetBytes($"POST {path} HTTP/1.1\r\nHost: {host}\r\nOrigin: {origin}\r\n"+
                $"Content-Type: text/plain\r\nContent-Length: {body.Length}\r\n\r\n{body}");
            stream.Write(request,0,request.Length);
            using var reader=new StreamReader(stream);
            return reader.ReadToEnd();
        }

        static Room Lobby()=>new Room(Code,Mode.Versus,new Course(0),0);
        static string Packet(string id,bool leave=false)=>JsonUtility.ToJson(new Request {
            code=Code,peer=id,serial=leave?2:1,join=!leave,leave=leave
        });

        [Test]
        public void AStaleReleaseCannotEvictTheCurrentGuest()
        {
            var room=Lobby();
            room.Dispatch(Packet(Key),0);
            var old=Packet(Key,true).Replace(Wire.Release,"1.0.0");
            Assert.AreEqual(Wire.Fail("version"),room.Dispatch(old,.1));
            Assert.AreEqual(2,room.Seats);
            Assert.AreEqual(Wire.Fail("left"),room.Dispatch(Packet(Key,true),.2));
            Assert.AreEqual(1,room.Seats);
        }

        [Test]
        public void NoCancelledJoinCanReoccupyTheSeatDuringGrace()
        {
            var room=Lobby();
            room.Dispatch(Packet(Key,true),1);
            Assert.AreEqual(Wire.Fail("left"),room.Dispatch(Packet(Key),1.1));
            Assert.IsFalse(room.HasGuests);
            Assert.AreEqual("",room.Alert);
            room.Dispatch(Packet(Other),1.2);
            Assert.AreEqual(2,room.Seats);
            room.Dispatch(Packet(Key),10);
            Assert.AreEqual(3,room.Seats);
            room.Dispatch(Packet(Key,true),11);
            Assert.AreEqual("departed",room.Alert);
            var state=JsonUtility.FromJson<Snapshot>(room.Dispatch(Packet(Other),11.1));
            Assert.IsTrue(state.departed);
            Assert.IsFalse(state.aborted);
            room.Update(14.1,0,default);
            Assert.AreEqual("",room.Alert);
        }

        [Test]
        public void PhoneByeCannotResurrectOrEvictAnotherSession()
        {
            var link=new MobileChannel(()=>1);
            link.Exchange(Phone+"bye|0|");
            Assert.AreEqual("gone|0|0|",link.Exchange(Phone+"hello|0|"));
            Assert.IsFalse(link.Pending);
            string next=Other+"|"+Code+"|";
            link.Exchange(next+"hello|0|");
            int first=link.Epoch;
            Assert.IsTrue(link.Allow(first));
            link.Exchange(Phone+"bye|0|");
            Assert.AreEqual(first,link.Epoch);
            Assert.AreEqual(0,link.DepartedEpoch);
            link.Exchange(next+"bye|0|");
            Assert.AreEqual(first,link.DepartedEpoch);
            Assert.AreEqual(0,link.Epoch);
            Assert.AreEqual("gone|0|0|",link.Exchange(next+"hello|0|"));
        }

        [Test]
        public void PresenceCountsSessionsAndIgnoresDelayedPollsAfterBye()
        {
            double now=0;
            var feed=new WatchServer(Code,()=>now);
            byte[] Read(string body)=>feed.Read(IPAddress.Loopback,body);
            Read(WatchSnapshot.Request(Code));
            Assert.AreEqual(0,feed.Viewers);
            Read(Watch+Key);
            Read(Watch+Key);
            Read(Watch+Other);
            Assert.AreEqual(2,feed.Viewers);
            foreach(string bad in new[]{Watch+Key+"|bad",Watch+Key.ToUpperInvariant(),Watch+Key+"|bye|"})
                Assert.AreEqual(Wire.Fail("malformed"),Encoding.ASCII.GetString(Read(bad)));
            Assert.AreEqual(2,feed.Viewers);
            Assert.AreEqual(Wire.Fail("left"),Encoding.ASCII.GetString(Read(Watch+Key+"|bye")));
            Read(Watch+Key);
            Assert.AreEqual(1,feed.Viewers);
            now=9;
            Assert.AreEqual(0,feed.Viewers);
            for(int i=0;i<35;i++) Read(Watch+i.ToString("x32"));
            Assert.AreEqual(32,feed.Viewers);
        }

        [Test]
        public void ClosingBroadcastAnnouncesTheEndAndReleasesItsListener()
        {
            using var service=Harbour.ServeWatch(LanAdapter.Loopback,null,Code);
            string Call(string body)=>Post(service,"/watch",body);
            service.Publish(null,new Course(0),1,false,0);
            Assert.AreEqual("",Post(service,"/watch",Watch+Key,"null"));
            Assert.AreEqual("",Post(service,"/watch",Watch+Key,"https://other.invalid"));
            var reply=Call(Watch+Key);
            StringAssert.Contains("Referrer-Policy: strict-origin\r\n",reply);
            StringAssert.DoesNotContain(Key,reply);
            Assert.AreEqual(1,service.Viewers);
            StringAssert.EndsWith(Wire.Fail("left"),Call(Watch+Key+"|bye"));
            Assert.AreEqual(0,service.Viewers);
            Call(Watch+Other);
            service.Shutdown();
            service.Shutdown();
            Assert.IsTrue(Harbour.Draining);
            Assert.AreEqual(0,service.Viewers);
            StringAssert.EndsWith(Wire.Fail("closed"),Call(Watch+Other));
            StringAssert.EndsWith(Wire.Fail("closed"),Call("1|"+Code));
            using var next=Harbour.ServeWatch(LanAdapter.Loopback,null,"654321");
            Assert.AreNotEqual(service.Port,next.Port);
            Assert.IsTrue(SpinWait.SpinUntil(()=>!Harbour.Draining,3_000));
            using var reused=Harbour.ServeWatch(LanAdapter.Loopback,null,"654322");
            Assert.AreEqual(service.Port,reused.Port);
        }

        [Test]
        public void ClosingRoomNeedsNoFurtherUnityFrames()
        {
            var room=Lobby();
            room.Dispatch(Packet(Key),0);
            using var service=new Harbour(room,LanAdapter.Loopback,null);
            service.Shutdown();
            StringAssert.EndsWith(Wire.Fail("closed"),Post(service,"/sync",Packet(Key)));
            StringAssert.EndsWith(Wire.Fail("closed"),Post(service,"/sync",Packet(Other)));
            Assert.AreEqual(2,room.Seats);
        }

        [Test]
        public void ClosingMobileStopsFramesAndNotifiesPairedPhone()
        {
            var folder=Path.Combine(Path.GetTempPath(),"Tidebreak-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(folder,"Build"));
            try
            {
                File.WriteAllText(Path.Combine(folder,"index.html"),"test");
                foreach(var suffix in new[]{"loader.js","framework.js","wasm","data"})
                    File.WriteAllText(Path.Combine(folder,"Build","Tidebreak."+suffix),"test");
                using var service=Harbour.ServeSolo(LanAdapter.Loopback,folder);
                Post(service,"/mobile",Wire.Prefix+Phone+"hello|0|");
                var link=service.Channel;
                Assert.IsTrue(link.Allow(link.Epoch));
                link.Preview=true;
                service.Shutdown();
                Assert.IsFalse(link.Preview);
                Assert.AreEqual(0,link.FrameTicket(Key));
                StringAssert.EndsWith("closed|0|0|",Post(service,"/mobile",Wire.Prefix+Phone+"poll|0|"));
            }
            finally { Directory.Delete(folder,true); }
        }
    }
}
