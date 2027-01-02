using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using NUnit.Framework;
using Tidebreak.Net;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class WatchNetworkChecks
    {
        const string Code="012345",Link="http://127.0.0.1:37691/?watch=012345";
        static string Frame(RegattaRun run,int heat=1,bool pause=false)=>
            JsonUtility.ToJson(WatchSnapshot.Capture(run,run.Race.Track.Id,heat,pause));

        static string Post(Harbour service,string path,string body)
        {
            using var client=new TcpClient {ReceiveTimeout=3_000,SendTimeout=3_000};
            client.Connect(IPAddress.Loopback,service.Port);
            using var stream=client.GetStream();
            var host=new Uri(service.Url).Authority;
            var bytes=Encoding.ASCII.GetBytes($"POST {path} HTTP/1.1\r\nHost: {host}\r\nOrigin: http://{host}\r\n"+
                $"Content-Type: text/plain\r\nContent-Length: {body.Length}\r\n\r\n{body}");
            stream.Write(bytes,0,bytes.Length);
            using var reader=new StreamReader(stream);
            return reader.ReadToEnd();
        }

        [Test]
        public void SpectatorsRecognizeMasterWithoutChangingLegacySkill()
        {
            var track=new Course(1);
            var run=new RegattaRun(new Race(track,difficulty:Race.Master),false);
            var packet=WatchSnapshot.Capture(run,track.Id,1,false);
            Assert.AreEqual(2,packet.difficulty);
            Assert.AreEqual(Race.Master,packet.Skill);
            using var feed=new WatchFeed(Link,0);
            feed.Accept(JsonUtility.ToJson(packet),.1);
            Assert.AreEqual(Race.Master,feed.Race.Difficulty);
            packet.difficulty=1;
            Assert.IsFalse(packet.Valid(track));
            packet.difficulty=2;packet.master=false;
            Assert.IsTrue(packet.Valid(track));
            feed.Accept(JsonUtility.ToJson(packet),.2);
            Assert.AreEqual("malformed",feed.Error);
        }

        [Test]
        public void InvitationsCannotCrossServices()
        {
            Assert.IsTrue(WatchFeed.Address(Link,out var endpoint,out var code));
            Assert.AreEqual("http://127.0.0.1:37691/watch",endpoint);
            Assert.AreEqual(Code,code);
            Assert.IsFalse(Wire.Address(Link,out _,out _));
            foreach(string bad in new[]{Link.Replace("watch","join"),Link.Replace("watch=012345","m"),
                Link+"0",Link+"#fragment",Link.Replace("127.0.0.1","example.invalid"),
                Link.Replace("37691","37701"),Link.Replace("http:","https:"),Link.Replace("012345","01234A")})
                Assert.IsFalse(WatchFeed.Address(bad,out _,out _),bad);
            Assert.Throws<ArgumentException>(()=>Harbour.ServeWatch(LanAdapter.Loopback,null,"12345"));
        }

        [Test]
        public void IncompatibleViewerCannotStartPresenceOrConsumeAFrame()
        {
            var server=new WatchServer(Code);
            var request=WatchSnapshot.Request(Code).Replace(Wire.Release,"1.0.0")+"|"+Guid.NewGuid().ToString("N");
            Assert.AreEqual(Wire.Fail("version"),Encoding.ASCII.GetString(server.Read(IPAddress.Loopback,request)));
            Assert.AreEqual(0,server.Viewers);
            using var feed=new WatchFeed(Link,0);
            var packet=WatchSnapshot.Capture(null,0,1,false);
            packet.release="1.0.0";
            feed.Accept(JsonUtility.ToJson(packet),0);
            Assert.AreEqual("version",feed.Error);
            Assert.AreEqual("1.0.0",feed.RemoteRelease);
            Assert.IsFalse(feed.Connected);
            Assert.IsNull(feed.Race);
        }

        [Test]
        public void SpectatorPacketCarriesOnlyBoundedImpactStrengthAndAge()
        {
            var race=new Race(new Course(0),Mode.TimeTrial);
            var run=new RegattaRun(race,false){Countdown=0};
            race.Me.Strike=-.84f;race.Me.StrikeAge=.21f;
            using var feed=new WatchFeed(Link,0);
            feed.Accept(Frame(run),.1);
            Assert.IsNull(feed.Error);
            Assert.AreEqual(race.Me.Strike,feed.Race.Me.Strike);
            Assert.AreEqual(race.Me.SmokeLoad,feed.Race.Me.SmokeLoad);
            var packet=WatchSnapshot.Capture(run,0,1,false);
            packet.boats[0].strike=-1.1f;
            Assert.IsFalse(packet.Valid(race.Track));
            packet.boats[0].strike=-1;
            packet.boats[0].age=-.01f;
            Assert.IsFalse(packet.Valid(race.Track));
        }

        [Test]
        public void SpectatorsCannotJoinOrInjectInputsEvenWhenAllBoatsAreOccupied()
        {
            var room=new Room("115577",Mode.Relay,new Course(1),3);
            // The first pass completes the host's pair, the second adds the two remaining teams.
            Assert.IsTrue(room.FillBots());
            Assert.IsTrue(room.FillBots());
            Assert.IsTrue(room.Start());
            using var service=Harbour.ServeWatch(LanAdapter.Loopback,null,Code);
            Assert.IsFalse(service.WebReady);
            Assert.IsNull(service.Match);
            Assert.IsNull(service.Channel);
            Assert.IsTrue(WatchFeed.Address(service.Url,out _,out _));
            service.Publish(room.Run,room.Course,room.Heat,false,1);
            foreach(var path in new[]{"/sync","/mobile","/frame"})
                StringAssert.StartsWith("HTTP/1.1 404",Post(service,path,"{}"));
            StringAssert.EndsWith(Wire.Fail("code"),Post(service,"/watch",WatchSnapshot.Request("111111")));
            StringAssert.EndsWith(Wire.Fail("version"),Post(service,"/watch","0|"+Code));
            StringAssert.EndsWith(Wire.Fail("malformed"),Post(service,"/watch",WatchSnapshot.Request(Code)+"|throttle"));
            string response=Post(service,"/watch",WatchSnapshot.Request(Code));
            StringAssert.StartsWith("HTTP/1.1 200",response);
            StringAssert.DoesNotContain(room.Code,response);
            foreach(var field in new[]{"peer","join","Plan","Reply","Ghost","controls","settings"})
                StringAssert.DoesNotContain("\""+field+"\"",response);
            using var view=new WatchFeed(service.Url,1);
            view.Accept(response.Substring(response.IndexOf("\r\n\r\n",StringComparison.Ordinal)+4),1.1);
            Assert.IsNull(view.Error);
            Assert.AreEqual(6,view.Race.Pilots.Length);
            Assert.AreEqual(3,view.Race.TeamCount);
            Assert.AreEqual(6,room.Seats);
            Assert.AreEqual(0,room.Run.Race.Ticks);
            Assert.AreEqual(0,service.Completed);
        }

        [TestCase(Mode.Sprint)]
        [TestCase(Mode.Cup)]
        [TestCase(Mode.TimeTrial)]
        [TestCase(Mode.Story)]
        [TestCase(Mode.Versus)]
        [TestCase(Mode.Relay)]
        public void HandlesWaitingPausesLateJoinAndCourseChanges(Mode mode)
        {
            using var feed=new WatchFeed(Link,0);
            feed.Accept(JsonUtility.ToJson(WatchSnapshot.Capture(null,1,0,false)),.1);
            Assert.IsTrue(feed.Connected);
            Assert.IsNull(feed.Race);
            int local=mode==Mode.Relay || mode==Mode.Versus?1:0;
            var race=new Race(new Course(1),mode,2,1,2,local);
            var run=new RegattaRun(race,false);
            feed.Accept(Frame(run),.2);
            Assert.IsNull(feed.Error);
            Assert.AreEqual(local,feed.Last.source);
            Assert.AreEqual(local,feed.Race.LocalId);
            Assert.AreEqual(3,feed.Last.countdown);
            run.Countdown=0;
            var crew=new[]{new Controls{Throttle=true},new Controls{Throttle=true}};
            run.Advance(.25f,crew[0],crew);
            feed.Accept(Frame(run,1,true),.3);
            Assert.AreEqual(0,feed.Lead(.35));
            Assert.AreEqual(race.Ticks,feed.Race.Ticks);
            Assert.AreEqual(race.Me.S,feed.Race.Me.S,.001f);
            Assert.AreNotSame(race.Me,feed.Race.Me);
            feed.Accept(Frame(run),.4);
            Assert.Greater(feed.Lead(.41),0);
            Assert.IsTrue(feed.Stalled(2));
            var next=new RegattaRun(new Race(new Course(5),Mode.TimeTrial),false);
            feed.Accept(Frame(next,2),2);
            feed.Accept(Frame(run),2.1);
            Assert.IsNull(feed.Error);
            Assert.AreEqual(5,feed.Track.Id);
            Assert.AreEqual(0,feed.Race.Ticks);
            feed.Accept(JsonUtility.ToJson(WatchSnapshot.Capture(null,5,2,false)),2.2);
            Assert.IsNull(feed.Race);
        }

        [Test]
        public void SoloCanFinishAheadOfEveryoneElse()
        {
            var race=new Race(new Course(0));
            var run=new RegattaRun(race,false){Countdown=0};
            race.Me.S=race.Total-.1f;race.Me.Lap=2;race.Me.V=50;
            race.Me.Next=race.Track.Lines.Length*2;
            run.Advance(.02f,default);
            Assert.IsTrue(race.Finished);
            Assert.AreEqual(0,race.Pilots[1].Finish);
            using var feed=new WatchFeed(Link,0);
            feed.Accept(Frame(run),.1);
            Assert.IsNull(feed.Error);
            Assert.IsTrue(feed.Race.Finished);
            Assert.AreEqual(0,feed.Race.Events.Count);
            Assert.AreEqual(0,feed.Lead(.12));
        }

        [Test]
        public void MalformedOrStaleFramesNeverReplaceTheView()
        {
            var run=new RegattaRun(new Race(new Course(0),Mode.TimeTrial),false);
            var original=Frame(run);
            foreach(Action<WatchSnapshot> damage in new Action<WatchSnapshot>[]{
                p=>p.source=1,p=>p.boats[0].s=-1,p=>p.boats[0].id=4,p=>p.boats[0].v=130,
                p=>p.boats[0].skin=-1,p=>p.boats[0].x=120,p=>p.boats=null,p=>p.mode=99,
                p=>p.finished=true,p=>p.bots=1,p=>p.countdown=10,p=>p.course=-1})
            {
                using var feed=new WatchFeed(Link,0);
                feed.Accept(original,.1);
                var state=feed.Last;
                var bad=WatchSnapshot.Capture(run,0,1,false);
                damage(bad);
                feed.Accept(JsonUtility.ToJson(bad),.2);
                Assert.AreEqual("malformed",feed.Error);
                Assert.AreSame(state,feed.Last);
            }
            using var incompatible=new WatchFeed(Link,0);
            incompatible.Accept(Wire.Fail("version"),.1);
            Assert.AreEqual("version",incompatible.Error);
            using var lost=new WatchFeed(Link,0);
            lost.Poll(6);
            Assert.AreEqual("timeout",lost.Error);
        }

        [Test]
        public void ReusePublishedFramesAndBoundPollsPerAddress()
        {
            var server=new WatchServer(Code);
            var run=new RegattaRun(new Race(new Course(0)),false){Countdown=0};
            byte[] Get()=>server.Read(IPAddress.Loopback,WatchSnapshot.Request(Code));
            server.Publish(run,run.Race.Track,1,false,0);
            var first=Get();
            run.Advance(.02f,default);
            server.Publish(run,run.Race.Track,1,false,.02);
            Assert.AreSame(first,Get());
            server.Publish(run,run.Race.Track,1,false,.06);
            Assert.AreNotSame(first,Get());
            for(int i=0;i<45;i++) Get();
            Assert.AreEqual(Wire.Fail("busy"),Encoding.ASCII.GetString(Get()));
        }
    }
}
