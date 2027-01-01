#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Tidebreak.Net
{
    /// <summary>The selected local IPv4 interface and subnet for HTTP rooms and LAN discovery.</summary>
    public readonly struct LanAdapter
    {
        public readonly IPAddress Address,Mask;
        public LanAdapter(IPAddress ip,IPAddress mask)
        {
            if(ip==null || mask==null || !Wire.IsLocal(ip.ToString()) || mask.AddressFamily!=AddressFamily.InterNetwork)
                throw new ArgumentException("This address is outside the supported LAN scope.");
            byte[] bits=mask.GetAddressBytes();
            if(bits[0]!=255 || bits[1]!=255) throw new ArgumentException("Use a /16 or smaller local network.");
            Address=ip;Mask=mask;
        }

        public bool Accept(IPAddress remote)
        {
            if(remote==null || !Wire.IsLocal(remote.ToString())) return false;
            var m=Mask.GetAddressBytes();var a=Address.GetAddressBytes();var b=remote.GetAddressBytes();
            for(int i=0;i<4;i++) if((a[i]&m[i])!=(b[i]&m[i])) return false;
            return true;
        }

        public static LanAdapter Loopback=>new LanAdapter(IPAddress.Loopback,IPAddress.Parse("255.255.255.255"));

        // Some Mono platforms throw a plain SystemException when the interface vanishes during a mask lookup.
        internal static bool Unavailable(Exception error)=>error is NetworkInformationException ||
            error is NotSupportedException || error is NotImplementedException || error is SocketException ||
            error.GetType()==typeof(SystemException);

        /// <summary>Prefer an active physical NIC with a gateway. Local-only testing is always available.</summary>
        public static List<LanAdapter> Available()
        {
            var choices=new List<LanAdapter>();
            foreach(var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                try { AddInterface(nic,choices); }
                catch(Exception error) when(Unavailable(error)) { /* Other interfaces can still be usable. */ }
            }
            choices.Add(Loopback);return choices;
        }

        static void AddInterface(NetworkInterface nic,List<LanAdapter> choices)
        {
            if(nic.OperationalStatus!=OperationalStatus.Up ||
                (nic.NetworkInterfaceType!=NetworkInterfaceType.Ethernet && nic.NetworkInterfaceType!=NetworkInterfaceType.Wireless80211))
                return;
            string label=(nic.Name+" "+nic.Description).ToLowerInvariant();
            if(label.Contains("virtual") || label.Contains("vmware") || label.Contains("vpn") || label.Contains("tunnel")) return;
            var info=nic.GetIPProperties();
            bool preferred=false;
            try { preferred=info.GatewayAddresses.Count>0; }
            catch(Exception error) when(Unavailable(error)) { /* A gateway is optional on an isolated LAN. */ }
            foreach(var entry in info.UnicastAddresses)
            {
                if(entry.Address.AddressFamily!=AddressFamily.InterNetwork || !Wire.IsLocal(entry.Address.ToString())) continue;
                IPAddress mask;
                try { mask=entry.IPv4Mask; }
                catch(Exception error) when(Unavailable(error)) { continue; }
                if(mask==null) continue;
                var m=mask.GetAddressBytes();
                if(m[0]!=255 || m[1]!=255) continue;
                var card=new LanAdapter(entry.Address,mask);
                if(preferred) choices.Insert(0,card); else choices.Add(card);
            }
        }
    }

    /// <summary>
    /// Private LAN HTTP transport for a native room. Workers only read fixed game files and enqueue inputs.
    /// Unity objects, time and the race are confined to the main thread.
    /// </summary>
    public sealed class Harbour : IDisposable
    {
        sealed class Message
        {
            public string Input,Output;
            public bool Expired;
        }

        readonly struct FileSource
        {
            public readonly string Path, Mime;
            public FileSource(string path,string mime) {Path=path; Mime=mime;}
        }

        readonly ConcurrentQueue<Message> inbox=new();
        readonly Dictionary<string,FileSource> files=new(StringComparer.Ordinal);
        readonly TcpListener listener;
        readonly LanAdapter network;
        readonly Thread accept;
        readonly object gate=new();
        readonly HashSet<TcpClient> active=new();
        readonly string host;
        volatile bool closing;
        public readonly Room Match;
        public readonly int Port;
        public bool WebReady=>files.ContainsKey("/");
        public string Url=>"http://"+host+"/?join="+Match.Code;
        public Exception Fault {get;private set;}

        /// <summary>Only the exported index and the four known Unity payloads can be served.</summary>
        public Harbour(Room match,LanAdapter adapter,string webFolder)
        {
            Match=match;network=adapter;
            if(!string.IsNullOrEmpty(webFolder))
            {
                void Add(string url,string local,string mime)
                {
                    string path=Path.Combine(webFolder,local);
                    if(File.Exists(path)) files[url]=new FileSource(path,mime);
                }
                Add("/Build/Tidebreak.loader.js","Build/Tidebreak.loader.js","application/javascript");
                Add("/Build/Tidebreak.framework.js","Build/Tidebreak.framework.js","application/javascript");
                Add("/Build/Tidebreak.wasm","Build/Tidebreak.wasm","application/wasm");
                Add("/Build/Tidebreak.data","Build/Tidebreak.data","application/octet-stream");
                if(files.Count==4) Add("/","index.html","text/html; charset=utf-8");
            }
            for(int n=0;n<10;n++)
            {
                Port=Wire.DefaultPort+n;
                listener=new TcpListener(network.Address,Port);
                try { listener.Start(16); break; }
                catch(SocketException ex) when(ex.SocketErrorCode==SocketError.AddressAlreadyInUse && n<9)
                {
                    listener.Stop();
                }
            }
            host=network.Address+":"+Port;
            accept=new Thread(AcceptLoop){IsBackground=true,Name="Tidebreak lobby"};
            accept.Start();
        }

        void AcceptLoop()
        {
            while(!closing)
            {
                TcpClient peer;
                try { peer=listener.AcceptTcpClient(); }
                catch(SocketException e) { if(!closing) Fault=e; return; }
                catch(ObjectDisposedException) when(closing) {return;}
                lock(gate)
                {
                    if(closing || active.Count>=24 || !network.Accept(((IPEndPoint)peer.Client.RemoteEndPoint).Address))
                    {
                        peer.Close();continue;
                    }
                    active.Add(peer);
                }
                ThreadPool.QueueUserWorkItem(Serve,peer);
            }
        }

        /// <summary>Bound the header and body before decoding. One request per connection, no pipelining.</summary>
        void Serve(object state)
        {
            var peer=(TcpClient)state;
            try
            {
                peer.NoDelay=true; peer.ReceiveTimeout=4_000;peer.SendTimeout=12_000;
                using var stream=peer.GetStream();
                byte[] data=new byte[12_288];
                int length=0,end=0;
                while(length<data.Length && end==0)
                {
                    int n=stream.Read(data,length,data.Length-length);
                    if(n==0) return;
                    for(int i=Max(3,length);i<length+n;i++)
                        if(data[i-3]==13 && data[i-2]==10 && data[i-1]==13 && data[i]==10)
                        {end=i+1;break;}
                    length+=n;
                }
                if(end<4) return;
                string[] lines=Encoding.ASCII.GetString(data,0,end-4).Split(new[]{"\r\n"},StringSplitOptions.None);
                var start=lines[0].Split(' ');
                if(start.Length!=3 || (start[2]!="HTTP/1.1" && start[2]!="HTTP/1.0")) return;
                int size=-1;bool hasHost=false;
                for(int i=1;i<lines.Length;i++)
                {
                    int colon=lines[i].IndexOf(':');
                    if(colon<=0) return;
                    string field=lines[i].Substring(0,colon).Trim().ToLowerInvariant();
                    string value=lines[i].Substring(colon+1).Trim();
                    if(field=="host")
                    {
                        if(hasHost || value!=host) return;
                        hasHost=true;
                    }
                    if(field=="origin" && value!="http://"+host) return;
                    if(field=="transfer-encoding") return;
                    if(field=="content-length" && (size!=-1 || !int.TryParse(value,out size) || size<0 || size>1_024)) return;
                }
                if(!hasHost) return;
                string route=start[1].Split('?')[0];
                if(start[0]=="POST" && route=="/sync")
                {
                    if(size<=0 || end+size>data.Length || inbox.Count>=24) return;
                    while(length<end+size)
                    {
                        int n=stream.Read(data,length,end+size-length);
                        if(n==0) return;
                        length+=n;
                    }
                    var job=new Message { Input=Encoding.UTF8.GetString(data,end,size) };
                    lock(job)
                    {
                        inbox.Enqueue(job);
                        if(!Monitor.Wait(job,2_600)) { job.Expired=true;return; }
                    }
                    byte[] answer=Encoding.UTF8.GetBytes(job.Output??Wire.Fail("expired"));
                    Header(stream,200,"application/json",answer.Length);
                    stream.Write(answer,0,answer.Length);
                }
                else if((start[0]=="GET" || start[0]=="HEAD") && files.TryGetValue(route,out var file))
                {
                    using var output=File.OpenRead(file.Path);
                    Header(stream,200,file.Mime,output.Length);
                    if(start[0]=="GET") output.CopyTo(stream,65_536);
                }
                else Header(stream,404,"text/plain",0);
            }
            catch(IOException) { /* A peer can close a loading tab before a complete response. */ }
            catch(SocketException) { /* Peers may leave while connecting. */ }
            catch(ObjectDisposedException) when(closing) { }
            catch(InvalidOperationException) when(closing || !peer.Connected) { }
            finally {lock(gate) active.Remove(peer);peer.Close();}
        }

        static int Max(int a,int b)=>a>b?a:b;

        static void Header(NetworkStream stream,int status,string mime,long length)
        {
            string header="HTTP/1.1 "+(status==200?"200 OK":"404 Not Found")+"\r\n"+
                "Content-Type: "+mime+"\r\nContent-Length: "+length+"\r\nConnection: close\r\n"+
                "Cache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nX-Frame-Options: DENY\r\n"+
                "Cross-Origin-Resource-Policy: same-origin\r\nReferrer-Policy: no-referrer\r\n\r\n";
            byte[] raw=Encoding.ASCII.GetBytes(header);stream.Write(raw,0,raw.Length);
        }

        /// <summary>At most 24 control messages are admitted per frame.</summary>
        public void Pump(double now)
        {
            for(int j=0;j<24 && inbox.TryDequeue(out var msg);j++)
            {
                lock(msg)
                {
                    if(msg.Expired) continue;
                    msg.Output=Match.Dispatch(msg.Input,now);
                    Monitor.Pulse(msg);
                }
            }
        }

        public void Dispose()
        {
            if(closing) return;
            closing=true;listener.Stop();
            lock(gate) foreach(var peer in active) peer.Close();
            while(inbox.TryDequeue(out var msg)) lock(msg) Monitor.Pulse(msg);
            if(accept.IsAlive) accept.Join(300);
        }
    }
}
#endif
