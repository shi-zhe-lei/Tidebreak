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
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Android;
#endif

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

        /// <summary>Android reports a prefix length, never guess that a Wi-Fi network is a /24.</summary>
        internal static bool TryLink(string address,int prefix,out LanAdapter link)
        {
            link=default;
            if(prefix<16 || prefix>30 || !Wire.IsLocal(address) || address=="127.0.0.1") return false;
            uint bits=uint.MaxValue<<(32-prefix);
            var mask=new IPAddress(new byte[]{255,255,(byte)(bits>>8),(byte)bits});
            link=new LanAdapter(IPAddress.Parse(address),mask);
            return true;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // Managed interface enumeration may not expose an IPv4 mask under IL2CPP. Do not use
        // a cellular or VPN address even when the operator assigns a private IPv4 address.
        static void ActiveLan(List<LanAdapter> choices)
        {
            using var manager=AndroidApplication.currentContext.Call<AndroidJavaObject>("getSystemService","connectivity");
            using var network=manager?.Call<AndroidJavaObject>("getActiveNetwork");
            if(network==null) return;
            using var caps=manager.Call<AndroidJavaObject>("getNetworkCapabilities",network);
            const int wifi=1,ethernet=3,vpn=4;
            if(caps==null || caps.Call<bool>("hasTransport",vpn) ||
                !caps.Call<bool>("hasTransport",wifi) && !caps.Call<bool>("hasTransport",ethernet)) return;
            using var properties=manager.Call<AndroidJavaObject>("getLinkProperties",network);
            using var addresses=properties?.Call<AndroidJavaObject>("getLinkAddresses");
            int count=addresses?.Call<int>("size")??0;
            for(int i=0;i<count;i++)
            {
                using var entry=addresses.Call<AndroidJavaObject>("get",i);
                using var ip=entry.Call<AndroidJavaObject>("getAddress");
                if(TryLink(ip.Call<string>("getHostAddress"),entry.Call<int>("getPrefixLength"),out var link))
                    choices.Add(link);
            }
        }
#endif

        /// <summary>Prefer an active physical NIC with a gateway. Local-only testing is always available.</summary>
        public static List<LanAdapter> Available()
        {
            var choices=new List<LanAdapter>();
#if UNITY_ANDROID && !UNITY_EDITOR
            try { ActiveLan(choices); }
            catch(AndroidJavaException) { Debug.LogWarning("Android network details unavailable. Trying interface discovery."); }
            if(choices.Count!=0) {choices.Add(Loopback);return choices;}
#endif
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
    /// Private LAN transport. A listener owns exactly one of a room, a solo link or a read-only feed.
    /// Only a room can enqueue inputs for the Unity thread.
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

        readonly ConcurrentQueue<Message> inbox;
        readonly Dictionary<string,FileSource> files=new(StringComparer.Ordinal);
        readonly TcpListener listener;
        readonly LanAdapter network;
        readonly Thread accept;
        readonly object gate=new();
        readonly HashSet<TcpClient> active=new();
        readonly string host;
        volatile bool draining,closing;
        static int shutdowns;
        Timer shutdownTimer;
        volatile Exception fault;
        long bytesSent;
        int transfers,completed;
        public readonly Room Match;
        internal readonly MobileChannel Channel;
        readonly WatchServer watch;
        public readonly int Port;
        public bool WebReady=>files.ContainsKey("/");
        public string Url=>"http://"+host+"/"+(watch!=null?"?watch="+watch.Code:Match==null?"?m":"?join="+Match.Code);
        public Exception Fault=>fault;
        /// <summary>The application can defer quitting while former peers make their final poll.</summary>
        internal static bool Draining=>Volatile.Read(ref shutdowns)>0;
        internal int Viewers=>watch?.Viewers??0;
        /// <summary>File GETs in progress. A browser normally requests several files in parallel.</summary>
        public int Transfers=>Volatile.Read(ref transfers);
        /// <summary>File bytes written to client sockets since startup, including partial transfers.</summary>
        public long BytesSent=>Interlocked.Read(ref bytesSent);
        /// <summary>Completed GETs count individual files, not connected players.</summary>
        public int Completed=>Volatile.Read(ref completed);

        /// <summary>Serve the standalone browser game without a lobby, discovery or Unity update loop.</summary>
        public static Harbour ServeSolo(LanAdapter adapter,string webFolder)=>
            new Harbour(adapter,webFolder,null);

        /// <summary>A separate port and six-digit invitation serve spectators without reserving a racing seat.</summary>
        public static Harbour ServeWatch(LanAdapter adapter,string webFolder,string code)=>
            new Harbour(adapter,webFolder,null,new WatchServer(code));

        /// <summary>Publish on the Unity thread. Workers may only read serialized bytes.</summary>
        public void Publish(RegattaRun run,Course course,int heat,bool paused,double now)=>
            watch?.Publish(run,course,heat,paused,now);

        /// <summary>A native room can operate without the optional browser build.</summary>
        public Harbour(Room match,LanAdapter adapter,string webFolder)
            :this(adapter,webFolder,match??throw new ArgumentNullException(nameof(match))) { }

        Harbour(LanAdapter adapter,string webFolder,Room match,WatchServer watch=null)
        {
            Match=match;network=adapter;this.watch=watch;
            if(match!=null) inbox=new ConcurrentQueue<Message>();
            else if(watch==null)
            {
                if(!Directory.Exists(webFolder)) throw new DirectoryNotFoundException("Missing Web folder.");
                Channel=new MobileChannel();
            }
            if(!string.IsNullOrEmpty(webFolder))
            {
                void Add(string url,string local,string mime)
                {
                    string path=Path.Combine(webFolder,local);
                    if(File.Exists(path)) files[url]=new FileSource(path,mime);
                    else if(Channel!=null) throw new FileNotFoundException("Missing Web file.",path);
                }
                Add("/Build/Tidebreak.loader.js","Build/Tidebreak.loader.js","application/javascript");
                Add("/Build/Tidebreak.framework.js","Build/Tidebreak.framework.js","application/javascript");
                Add("/Build/Tidebreak.wasm","Build/Tidebreak.wasm","application/wasm");
                Add("/Build/Tidebreak.data","Build/Tidebreak.data","application/octet-stream");
                if(files.Count==4) Add("/","index.html","text/html; charset=utf-8");
                if(watch!=null && !WebReady) files.Clear();
            }
            for(int n=0;n<10;n++)
            {
                Port=Wire.DefaultPort+n;
                listener=new TcpListener(network.Address,Port);
                try { listener.Start(16); break; }
                catch(SocketException ex)
                {
                    listener.Stop();
                    if(ex.SocketErrorCode!=SocketError.AddressAlreadyInUse || n==9) throw;
                }
            }
            host=network.Address+":"+Port;
            accept=new Thread(AcceptLoop){IsBackground=true,
                Name=watch!=null?"Tidebreak watch":match==null?"Tidebreak mobile":"Tidebreak lobby"};
            try { accept.Start(); }
            catch { listener.Stop();throw; }
        }

        void AcceptLoop()
        {
            while(!closing)
            {
                TcpClient peer;
                try { peer=listener.AcceptTcpClient(); }
                catch(SocketException e) { if(!closing) fault=e; return; }
                catch(ObjectDisposedException) when(closing) {return;}
                lock(gate)
                {
                    if(closing || active.Count>=(watch==null?24:12) ||
                       !network.Accept(((IPEndPoint)peer.Client.RemoteEndPoint).Address))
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
                string route=start[1].Split('?')[0];
                bool mobile=Channel!=null && start[0]=="POST";
                bool frame=mobile && route=="/frame";
                int limit=frame?32+MobileChannel.MaxFrame:1_024;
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
                    if(field=="content-length" && (size!=-1 || !int.TryParse(value,out size) || size<0 || size>limit)) return;
                }
                if(!hasHost) return;
                if(watch!=null && route=="/watch" && start[0]=="POST")
                {
                    if(size<=0 || size>64 || end+size>data.Length || !ReadThrough(stream,data,length,end+size)) return;
                    if(peer.Client?.RemoteEndPoint is not IPEndPoint remote) return;
                    var response=watch.Read(remote.Address,Encoding.ASCII.GetString(data,end,size));
                    Header(stream,200,"application/json",response.Length);
                    stream.Write(response,0,response.Length);
                }
                else if(frame)
                {
                    bool accepted=size>=36 && ReceiveFrame(stream,data,end,length-end,size);
                    Header(stream,accepted?200:404,"text/plain",0);
                }
                else if(mobile && route=="/mobile")
                {
                    if(size<=0 || end+size>data.Length || !ReadThrough(stream,data,length,end+size)) return;
                    // Check the envelope before a stale phone can reserve the pairing slot or send a command.
                    string body=Encoding.ASCII.GetString(data,end,size);
                    var reply=body.StartsWith(Wire.Prefix,StringComparison.Ordinal)?
                        Channel.Exchange(body.Substring(Wire.Prefix.Length)):"version|0|0|";
                    if(draining) reply="closed|0|0|";
                    var answer=Encoding.ASCII.GetBytes(Wire.Prefix+reply);
                    Header(stream,200,"text/plain",answer.Length);
                    stream.Write(answer,0,answer.Length);
                }
                else if(Match!=null && start[0]=="POST" && route=="/sync")
                {
                    if(size<=0 || end+size>data.Length || inbox.Count>=24 || !ReadThrough(stream,data,length,end+size))
                    {
                        return;
                    }
                    var job=new Message { Input=Encoding.UTF8.GetString(data,end,size) };
                    lock(job)
                    {
                        // Serialize admission with Shutdown so the last job cannot miss the wake-up.
                        lock(gate)
                        {
                            if(draining || closing) job.Output=Wire.Fail("closed");
                            else inbox.Enqueue(job);
                        }
                        if(job.Output==null && !Monitor.Wait(job,2_600)) { job.Expired=true;return; }
                    }
                    byte[] answer=Encoding.UTF8.GetBytes(job.Output??Wire.Fail("expired"));
                    Header(stream,200,"application/json",answer.Length);
                    stream.Write(answer,0,answer.Length);
                }
                else if(!draining && (start[0]=="GET" || start[0]=="HEAD") && files.TryGetValue(route,out var file))
                {
                    using var output=File.OpenRead(file.Path);
                    Header(stream,200,file.Mime,output.Length);
                    if(start[0]=="GET") SendFile(output,stream);
                }
                else Header(stream,404,"text/plain",0);
            }
            catch(FileNotFoundException e) { if(Match==null) fault=e; }
            catch(DirectoryNotFoundException e) { if(Match==null) fault=e; }
            catch(UnauthorizedAccessException e) { if(Match==null) fault=e; }
            catch(IOException) { /* A peer can close a loading tab before a complete response. */ }
            catch(SocketException) { /* Peers may leave while connecting. */ }
            catch(ObjectDisposedException) when(closing) { }
            catch(InvalidOperationException) when(closing || !peer.Connected) { }
            finally {lock(gate) active.Remove(peer);peer.Close();}
        }

        static bool ReadThrough(NetworkStream stream,byte[] buffer,int offset,int end)
        {
            while(offset<end)
            {
                int n=stream.Read(buffer,offset,end-offset);
                if(n==0) return false;
                offset+=n;
            }
            return true;
        }

        /// <summary>Read just the token before allocating the bounded single-use image buffer.</summary>
        bool ReceiveFrame(NetworkStream stream,byte[] data,int offset,int buffered,int size)
        {
            var id=new byte[32];
            int have=Math.Min(id.Length,buffered);
            Buffer.BlockCopy(data,offset,id,0,have);
            if(!ReadThrough(stream,id,have,id.Length)) return false;
            int ticket=Channel.FrameTicket(Encoding.ASCII.GetString(id));
            if(ticket==0) return false;
            var jpeg=new byte[size-id.Length];
            int bytes=Math.Min(jpeg.Length,buffered-have);
            if(bytes>0) Buffer.BlockCopy(data,offset+have,jpeg,0,bytes);
            return ReadThrough(stream,jpeg,bytes,jpeg.Length) && Channel.OfferFrame(ticket,jpeg);
        }

        /// <summary>Stream fixed-size chunks on demand. No asset-sized buffers or idle progress timers.</summary>
        void SendFile(FileStream source,NetworkStream target)
        {
            Interlocked.Increment(ref transfers);
            try
            {
                var chunk=new byte[(int)Math.Min(65_536,source.Length)];
                int count;
                while((count=source.Read(chunk,0,chunk.Length))>0)
                {
                    target.Write(chunk,0,count);
                    Interlocked.Add(ref bytesSent,count);
                }
                if(source.Position==source.Length) Interlocked.Increment(ref completed);
            }
            finally { Interlocked.Decrement(ref transfers); }
        }

        static int Max(int a,int b)=>a>b?a:b;

        static void Header(NetworkStream stream,int status,string mime,long length)
        {
            string header="HTTP/1.1 "+(status==200?"200 OK":"404 Not Found")+"\r\n"+
                "Content-Type: "+mime+"\r\nContent-Length: "+length+"\r\nConnection: close\r\n"+
                "Cache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nX-Frame-Options: DENY\r\n"+
                "Cross-Origin-Resource-Policy: same-origin\r\nReferrer-Policy: strict-origin\r\n\r\n";
            byte[] raw=Encoding.ASCII.GetBytes(header);stream.Write(raw,0,raw.Length);
        }

        /// <summary>At most 24 control messages are admitted per frame.</summary>
        public void Pump(double now)
        {
            if(inbox==null || draining || closing) return;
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

        /// <summary>Stop admitting players and serving assets immediately. Existing clients poll every
        /// 25–750 ms, so retain only terminal replies for a short interval without blocking the game.</summary>
        internal void Shutdown()
        {
            bool linger;
            lock(gate)
            {
                if(closing || draining) return;
                draining=true;
                linger=watch?.Close()??false;
                linger|=active.Count>0 || Match?.HasGuests==true || (Channel?.Epoch??0)!=0;
                Channel?.Close();
                if(linger)
                {
                    Interlocked.Increment(ref shutdowns);
                    shutdownTimer=new Timer(_=>Dispose(),null,1_250,Timeout.Infinite);
                }
            }
            if(linger) WakeRequests();
            else Stop(false);
        }

        void WakeRequests()
        {
            if(inbox==null) return;
            while(inbox.TryDequeue(out var msg))
                lock(msg)
                {
                    msg.Output=Wire.Fail("closed");
                    Monitor.Pulse(msg);
                }
        }

        /// <summary>Immediate disposal is still available to clean up tests and failed initializations.</summary>
        public void Dispose()=>Stop(true);

        void Stop(bool join)
        {
            Timer timer;
            lock(gate)
            {
                if(closing) return;
                closing=true;
                timer=shutdownTimer;
                shutdownTimer=null;
            }
            try
            {
                timer?.Dispose();
                Channel?.Close();
                listener.Stop();
                lock(gate) foreach(var peer in active) peer.Close();
                WakeRequests();
                if(join && accept.IsAlive) accept.Join(300);
            }
            finally
            {
                if(timer!=null) Interlocked.Decrement(ref shutdowns);
            }
        }
    }
}
#endif
