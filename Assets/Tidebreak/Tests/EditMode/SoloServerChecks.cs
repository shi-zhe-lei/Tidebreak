using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using NUnit.Framework;
using Tidebreak.Net;

namespace Tidebreak.Tests
{
    /// <summary>Exercise the browser-only endpoint over real sockets without a room or a Unity frame.</summary>
    public class SoloServerChecks
    {
        string folder;
        static readonly string[] Files={
            "index.html","Build/Tidebreak.loader.js","Build/Tidebreak.framework.js",
            "Build/Tidebreak.wasm","Build/Tidebreak.data"
        };

        [SetUp]
        public void CreateSite()
        {
            folder=Path.Combine(Path.GetTempPath(),"Tidebreak-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(folder,"Build"));
            foreach(var file in Files) File.WriteAllBytes(Path.Combine(folder,file),Encoding.ASCII.GetBytes(file));
            File.WriteAllText(Path.Combine(folder,"private.txt"),"unlisted");
        }

        [TearDown]
        public void RemoveSite()=>Directory.Delete(folder,true);

        const string Id="0123456789abcdef0123456789abcdef",Code="045612";
        const string Other="1123456789abcdef0123456789abcdef";
        static string Request(Harbour service,string method,string path,string body="",string host=null)=>
            Transfer(service,method,path,Encoding.ASCII.GetBytes(body),host);

        /// <summary>Read through connection close so file transfer counters have settled before the assertion.</summary>
        static string Transfer(Harbour service,string method,string path,byte[] body,string host=null,string origin=null)
        {
            using var client=new TcpClient { ReceiveTimeout=4_000,SendTimeout=4_000 };
            client.Connect(IPAddress.Loopback,service.Port);
            using var stream=client.GetStream();
            host??=new Uri(service.Url).Authority;
            origin??="http://"+host;
            var request=Encoding.ASCII.GetBytes($"{method} {path} HTTP/1.1\r\nHost: {host}\r\n"+
                $"Origin: {origin}\r\nContent-Length: {body.Length}\r\n\r\n");
            var all=new byte[request.Length+body.Length];
            request.CopyTo(all,0);body.CopyTo(all,request.Length);
            stream.Write(all,0,all.Length);
            using var reader=new StreamReader(stream,Encoding.ASCII);
            return reader.ReadToEnd();
        }

        [Test]
        public void DownloadsWithoutLobbyOrMainThreadPump()
        {
            using var service=Harbour.ServeSolo(LanAdapter.Loopback,folder);
            Assert.IsNull(service.Match);
            Assert.IsTrue(service.WebReady);
            Assert.AreEqual($"http://127.0.0.1:{service.Port}/?m",service.Url);
            Assert.IsFalse(Wire.Address(service.Url,out _,out _));
            long bytes=0;
            foreach(var file in Files)
            {
                string response=Request(service,"GET",file=="index.html"?"/?m":"/"+file);
                StringAssert.StartsWith("HTTP/1.1 200 OK",response);
                StringAssert.EndsWith("\r\n\r\n"+file,response);
                if(file.EndsWith(".wasm")) StringAssert.Contains("Content-Type: application/wasm",response);
                bytes+=file.Length;
            }
            Assert.AreEqual(Files.Length,service.Completed);
            Assert.AreEqual(bytes,service.BytesSent);
            Assert.AreEqual(0,service.Transfers);
            Assert.IsNull(service.Fault);
            StringAssert.EndsWith("\r\n\r\nindex.html",Request(service,"GET","/"));
        }

        [Test]
        public void NoMatchEndpointOrUnlistedFiles()
        {
            using var service=Harbour.ServeSolo(LanAdapter.Loopback,folder);
            StringAssert.StartsWith("HTTP/1.1 404",Request(service,"POST","/sync","{}"));
            StringAssert.StartsWith("HTTP/1.1 404",Request(service,"POST","/","{}"));
            StringAssert.StartsWith("HTTP/1.1 404",Request(service,"GET","/private.txt"));
            Assert.AreEqual("",Request(service,"GET","/",host:"other.invalid"));
            string header=Request(service,"HEAD","/Build/Tidebreak.wasm");
            StringAssert.StartsWith("HTTP/1.1 200",header);
            StringAssert.EndsWith("\r\n\r\n",header);
            service.Pump(1);
            Assert.AreEqual(0,service.Completed);
            Assert.AreEqual(0,service.BytesSent);
        }

        [Test]
        public void IncompleteBundleDoesNotBindAndNativeRoomsStillWork()
        {
            var local=LanAdapter.Loopback;
            int port;
            using(var service=Harbour.ServeSolo(local,folder)) port=service.Port;
            Assert.Throws<DirectoryNotFoundException>(()=>Harbour.ServeSolo(local,Path.Combine(folder,"missing")));
            File.Delete(Path.Combine(folder,Files[4]));
            Assert.Throws<FileNotFoundException>(()=>Harbour.ServeSolo(local,folder));
            var room=new Room("502918",Mode.Versus,new Course(0),0);
            using var native=new Harbour(room,local,folder);
            Assert.AreEqual(port,native.Port);
            Assert.IsFalse(native.WebReady);
            Assert.IsNull(native.Channel);
            StringAssert.StartsWith("HTTP/1.1 404",Request(native,"POST","/mobile",Id+"|"+Code+"|hello|0|"));
            Assert.IsTrue(Wire.Address(native.Url,out _,out var code));
            Assert.AreEqual(room.Code,code);
        }

        [Test]
        public void StreamsSeveralChunksAndReleasesThePort()
        {
            string payload=new string('a',146_241);
            File.WriteAllBytes(Path.Combine(folder,Files[4]),Encoding.ASCII.GetBytes(payload));
            int port;
            using(var service=Harbour.ServeSolo(LanAdapter.Loopback,folder))
            {
                port=service.Port;
                string response=Request(service,"GET","/"+Files[4]);
                Assert.IsTrue(response.EndsWith("\r\n\r\n"+payload,StringComparison.Ordinal));
                Assert.AreEqual(payload.Length,service.BytesSent);
                Assert.AreEqual(1,service.Completed);
                Assert.AreEqual(0,service.Transfers);
            }
            using var next=Harbour.ServeSolo(LanAdapter.Loopback,folder);
            Assert.AreEqual(port,next.Port);
            Assert.AreEqual(0,next.BytesSent);
        }

        [Test]
        public void PhoneMustBeApprovedAndOnlyCurrentAcknowledgementsClearASend()
        {
            using var service=Harbour.ServeSolo(LanAdapter.Loopback,folder);
            var channel=service.Channel;
            string Call(string op,string token=Id)=>
                Request(service,"POST","/mobile",Wire.Prefix+token+"|"+Code+"|"+op);
            string hello="hello|0|M1.A";
            string old=Id+"|"+Code+"|"+hello;
            foreach(var body in new[]{old,"1.0.0|"+old})
                StringAssert.EndsWith(Wire.Prefix+"version|0|0|",Request(service,"POST","/mobile",body));
            Assert.IsFalse(channel.Pending);
            string foreign=Transfer(service,"POST","/mobile",Encoding.ASCII.GetBytes(Id+"|"+Code+"|"+hello),
                origin:"https://other.invalid");
            Assert.AreEqual("",foreign);
            StringAssert.EndsWith("gone|0|0|",Call("poll|0|M1.A"));
            StringAssert.EndsWith("pending|0|0|",Call(hello));
            Assert.IsTrue(channel.Pending);
            Assert.IsFalse(channel.Connected);
            Assert.AreEqual(Code,channel.Code);
            Assert.AreEqual(0,channel.Send("M1.A"));
            StringAssert.EndsWith("busy|0|0|",Call(hello,Other));
            channel.Allow();
            Assert.IsTrue(channel.Connected);
            Assert.IsFalse(channel.Preview);
            StringAssert.EndsWith("ok|0|0|",Call("poll|0|M1.B"));
            Assert.AreEqual("M1.B",channel.Settings);
            Assert.AreEqual(1,channel.Send("M1.C"));
            StringAssert.EndsWith("ok|0|1|M1.C",Call("poll|0|M1.B"));
            Assert.AreEqual(2,channel.Send("M1.D"));
            StringAssert.EndsWith("ok|0|2|M1.D",Call("poll|1|M1.C"));
            StringAssert.EndsWith("ok|0|0|",Call("poll|-2|M1.C"));
            Assert.AreEqual(-2,channel.Ack);
            Assert.AreEqual(3,channel.Send("M1.E"));
            StringAssert.EndsWith("ok|0|0|",Call("poll|3|M1.E"));
            Assert.AreEqual(3,channel.Ack);
            StringAssert.EndsWith("gone|0|0|",Call("bye|0|"));
            Assert.AreEqual("",channel.Settings);
            Assert.AreEqual(0,channel.Ack);
            Assert.AreEqual(0,service.Completed);
        }

        [Test]
        public void DisabledPreviewRejectsFramesAndAnEnabledPreviewOnlyKeepsOne()
        {
            using var service=Harbour.ServeSolo(LanAdapter.Loopback,folder);
            var channel=service.Channel;
            byte[] Image(string id,int length)
            {
                var data=new byte[32+length];
                Encoding.ASCII.GetBytes(id).CopyTo(data,0);
                data[32]=data[data.Length-2]=255;
                data[33]=216;
                data[data.Length-1]=217;
                return data;
            }
            string Post(byte[] payload)=>Transfer(service,"POST","/frame",payload);
            Request(service,"POST","/mobile",Wire.Prefix+Id+"|"+Code+"|hello|0|");
            StringAssert.StartsWith("HTTP/1.1 404",Post(Image(Id,7)));
            Assert.IsTrue(channel.Allow(channel.Epoch));
            StringAssert.StartsWith("HTTP/1.1 404",Post(Image(Id,7)));
            channel.Preview=true;
            StringAssert.EndsWith("ok|1|0|",Request(service,"POST","/mobile",Wire.Prefix+Id+"|"+Code+"|poll|0|"));
            StringAssert.StartsWith("HTTP/1.1 404",Post(Image(Other,7)));
            StringAssert.StartsWith("HTTP/1.1 200",Post(Image(Id,7)));
            StringAssert.StartsWith("HTTP/1.1 200",Post(Image(Id,MobileChannel.MaxFrame)));
            Assert.AreEqual(MobileChannel.MaxFrame,channel.TakeFrame().Length);
            Assert.IsNull(channel.TakeFrame());
            StringAssert.StartsWith("HTTP/1.1 200",Post(Image(Id,7)));
            channel.Preview=false;
            Assert.IsNull(channel.TakeFrame());
        }

        [Test]
        public void ExpiryAndRevocationInvalidateOldUiActionsAndQueuedFrames()
        {
            double now=0;
            var link=new MobileChannel(()=>now);
            string prefix=Id+"|"+Code+"|";
            string request=prefix+"hello|0|";
            foreach(var invalid in new[]{request+"!",request+new string('a',513),request.ToUpperInvariant(),
                Id+"|123|hello|0|",prefix+"hello|+3|",prefix+"hello|0|a|b"})
                Assert.AreEqual("gone|0|0|",link.Exchange(invalid));
            Assert.IsFalse(link.Pending);
            link.Exchange(request);
            int old=link.Epoch;
            Assert.AreEqual(Code,link.Code);
            now=16;
            link.Expire();
            Assert.AreEqual("gone|0|0|",link.Exchange(prefix+"poll|0|"));
            link.Exchange(request);
            link.Allow();
            Assert.IsFalse(link.Connected);
            Assert.IsFalse(link.Allow(old));
            Assert.IsFalse(link.Drop(old));
            Assert.IsTrue(link.Allow(link.Epoch));
            Assert.AreEqual(0,link.Send(old,"M1.X"));
            link.Preview=true;
            int ticket=link.FrameTicket(Id);
            now=32;
            link.Expire();
            Assert.IsFalse(link.Connected);
            Assert.IsFalse(link.Preview);
            link.Exchange(request);
            Assert.IsTrue(link.Allow(link.Epoch));
            link.Preview=true;
            Assert.IsFalse(link.OfferFrame(ticket,new byte[]{255,216,255,217}));
            link.Drop();
            Assert.AreEqual("gone|0|0|",link.Exchange(prefix+"poll|0|"));
            link.Close();
            Assert.AreEqual("gone|0|0|",link.Exchange(request));
        }
    }
}
