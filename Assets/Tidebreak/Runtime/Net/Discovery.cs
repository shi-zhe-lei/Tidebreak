#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Android;
#endif
#endif

namespace Tidebreak.Net
{
    /// <summary>One joinable lobby. The address comes from the datagram source, never from an advertised URL.</summary>
    public readonly struct Listing
    {
        public readonly string Url,Code,Host,Release;
        internal bool Compatible=>Release==Wire.Release;
        public readonly int Port,Course,Seats,Capacity,Bots;
        public readonly bool Relay;

        internal Listing(string host,int port,string code,int course,int seats,bool relay,int bots=0,string release=Wire.Release)
        {
            Host=host;Port=port;Code=code;Course=course;Seats=seats;Relay=relay;
            Capacity=SeatGrid.Capacity;Bots=bots;Release=release;
            Url=$"http://{host}:{port}/?join={code}";
        }
    }

#if !UNITY_WEBGL || UNITY_EDITOR
    /// <summary>Fixed-width, versioned advertisements. A seat count of zero withdraws a specific invitation.</summary>
    internal sealed class RoomBoard
    {
        // Magic + discovery revision + game protocol, port offset, course, mode, seats and six ASCII digits followed by major, minor and patch.
        static readonly byte[] Header=Encoding.ASCII.GetBytes("TIDEBREAK\x01");
        const int LegacySize=21;
        internal const int Size=LegacySize+3;
        internal const int Limit=48;
        internal const double Lifetime=3.2;
        readonly List<Listing> entries=new(Limit);
        readonly List<double> expiry=new(Limit);
        readonly LanAdapter network;
        internal IReadOnlyList<Listing> Rooms=>entries;

        internal RoomBoard(LanAdapter adapter)=>network=adapter;

        // Low three bits count occupied slots, the following three count computers. Zero withdraws the offer.
        internal static byte Occupancy(SeatGrid grid)=>(byte)(grid.Count|(grid.BotCount<<3));

        internal static byte[] Encode(Room room,int port)
        {
            if(port<Wire.DefaultPort || port>=Wire.DefaultPort+10) throw new ArgumentOutOfRangeException(nameof(port));
            var bytes=new byte[Size];
            Header.CopyTo(bytes,0);
            bytes[10]=Wire.Version;
            bytes[11]=(byte)(port-Wire.DefaultPort);
            bytes[12]=(byte)room.Course.Id;
            bytes[13]=(byte)(room.Event==Mode.Relay?1:0);
            bytes[14]=Occupancy(room.Grid);
            Encoding.ASCII.GetBytes(room.Code,0,6,bytes,15);
            bytes[21]=checked((byte)Wire.Build.Major);
            bytes[22]=checked((byte)Wire.Build.Minor);
            bytes[23]=checked((byte)Wire.Build.Build);
            return bytes;
        }

        /// <summary>Maintain first-seen ordering. A restarted host can reuse its old HTTP port with a new code.</summary>
        internal void Receive(byte[] bytes,int length,IPAddress source,double now)
        {
            if(bytes.Length<length || length<LegacySize) return;
            bool legacy=length==LegacySize && bytes[10]==5;
            if(!legacy && (length!=Size || bytes[10]!=Wire.Version) || bytes[11]>=10 ||
               bytes[12]>=CourseSpec.Count || bytes[13]>1) return;
            int seats=bytes[14]&7,bots=bytes[14]>>3;
            if(seats>=SeatGrid.Capacity || (seats==0?bots!=0:bots>=seats)) return;
            for(int i=0;i<Header.Length;i++) if(bytes[i]!=Header[i]) return;
            for(int i=15;i<LegacySize;i++) if(bytes[i]<'0' || bytes[i]>'9') return;
            if(!network.Accept(source)) return;
            if(!IPAddress.IsLoopback(source))
            {
                // Reject the subnet ID and the directed broadcast address as putative HTTP hosts.
                var address=source.GetAddressBytes();var mask=network.Mask.GetAddressBytes();
                bool first=true,last=true;
                for(int i=0;i<4;i++)
                {
                    first&=(address[i]&~mask[i])==0;
                    last&=(address[i]|mask[i])==255;
                }
                if(first || last) return;
            }
            int port=Wire.DefaultPort+bytes[11];
            string host=source.ToString(),code=Encoding.ASCII.GetString(bytes,15,6);
            int at=0;
            while(at<entries.Count && (entries[at].Host!=host || entries[at].Port!=port)) at++;
            if(seats==0)
            {
                if(at<entries.Count && entries[at].Code==code) Remove(at);
                return;
            }
            if(at==Limit) return;
            string release=legacy?"":new Version(bytes[21],bytes[22],bytes[23]).ToString();
            var entry=new Listing(host,port,code,bytes[12],seats,bytes[13]==1,bots,release);
            if(at==entries.Count) {entries.Add(entry);expiry.Add(now+Lifetime);}
            else {entries[at]=entry;expiry[at]=now+Lifetime;}
        }

        void Remove(int index)
        {
            entries.RemoveAt(index);expiry.RemoveAt(index);
        }

        internal void Expire(double now)
        {
            for(int i=entries.Count-1;i>=0;i--) if(expiry[i]<=now) Remove(i);
        }
    }

    /// <summary>Nonblocking, main-thread LAN discovery. Guests only listen. Hosts never need to handle queries.</summary>
    internal sealed class Discovery : IDisposable
    {
        internal const int Port=37_690;
        internal const double Interval=.8;
        readonly Socket socket;
        readonly IPEndPoint destination;
        readonly RoomBoard board;
        readonly byte[] input=new byte[RoomBoard.Size+1];
        EndPoint sender=new IPEndPoint(IPAddress.Any,0);
        byte[] beacon;
        Room owner;
        int advertisedPort;
        double next;
        bool disposed;

        public IReadOnlyList<Listing> Rooms=>board.Rooms;

#if UNITY_ANDROID && !UNITY_EDITOR
        // Some Wi-Fi radios filter LAN broadcasts. Relax the filter only while the join form listens.
        AndroidJavaObject wifiLock;
        void ListenOnWifi()
        {
            try
            {
                using var wifi=AndroidApplication.currentContext.Call<AndroidJavaObject>("getSystemService","wifi");
                wifiLock=wifi?.Call<AndroidJavaObject>("createMulticastLock","Tidebreak:room-list");
                wifiLock?.Call("acquire");
            }
            catch(AndroidJavaException)
            {
                wifiLock?.Dispose();
                wifiLock=null;
                Debug.LogWarning("Wi-Fi broadcast reception may be limited. Direct invites are still available.");
            }
        }
#endif

        /// <summary>Only local tests use unicast. Refuse point-to-point and non-contiguous masks.</summary>
        internal static IPAddress Broadcast(LanAdapter network)
        {
            if(IPAddress.IsLoopback(network.Address)) return IPAddress.Loopback;
            var ip=network.Address.GetAddressBytes();var mask=network.Mask.GetAddressBytes();
            int hosts=((255-mask[2])<<8)|(255-mask[3]);
            if(hosts<3 || (hosts&(hosts+1))!=0) throw new SocketException((int)SocketError.AddressNotAvailable);
            for(int i=0;i<ip.Length;i++) ip[i]=(byte)(ip[i]|(255-mask[i]));
            return new IPAddress(ip);
        }

        /// <summary>Bind outgoing traffic to the selected NIC. IPv4 broadcasts require a wildcard receiver.</summary>
        public Discovery(LanAdapter adapter,bool host)
        {
            board=new RoomBoard(adapter);
            var broadcast=Broadcast(adapter);
            socket=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);
            try
            {
                socket.Blocking=false;
                if(host)
                {
                    destination=new IPEndPoint(broadcast,Port);
                    socket.EnableBroadcast=!IPAddress.IsLoopback(broadcast);
                    socket.Ttl=1;
                    socket.Bind(new IPEndPoint(adapter.Address,0));
                }
                else
                {
                    socket.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReuseAddress,true);
                    var listen=IPAddress.IsLoopback(adapter.Address)?IPAddress.Loopback:IPAddress.Any;
                    socket.Bind(new IPEndPoint(listen,Port));
#if UNITY_ANDROID && !UNITY_EDITOR
                    if(listen==IPAddress.Any) ListenOnWifi();
#endif
                }
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        /// <summary>Keep seat changes responsive and remove full or racing rooms even before the next heartbeat.</summary>
        public void Announce(Room room,int port,double now)
        {
            if(destination==null || disposed) return;
            var grid=room.Grid;
            if(room.Run!=null || grid.Count>=room.MaxSeats) {Withdraw();return;}
            byte occupancy=RoomBoard.Occupancy(grid);
            if(owner!=room || advertisedPort!=port)
            {
                Withdraw();
                beacon=RoomBoard.Encode(room,port);
                owner=room;advertisedPort=port;
            }
            else if(now<next && beacon[14]==occupancy) return;
            beacon[14]=occupancy;
            Send();
            next=now+Interval;
        }

        void Send()
        {
            try { socket.SendTo(beacon,destination); }
            catch(SocketException e) when(e.SocketErrorCode==SocketError.WouldBlock ||
                                          e.SocketErrorCode==SocketError.NoBufferSpaceAvailable)
            {
                // The next heartbeat replaces a dropped UDP packet.
            }
        }

        void Withdraw()
        {
            if(owner==null) return;
            owner=null;
            beacon[14]=0;
            Send();
        }

        /// <summary>Bound work per rendered frame. An extra receive byte distinguishes oversized datagrams.</summary>
        public void Poll(double now)
        {
            if(destination!=null || disposed) return;
            board.Expire(now);
            for(int i=0;i<24 && socket.Poll(0,SelectMode.SelectRead);i++)
            {
                try
                {
                    int count=socket.ReceiveFrom(input,ref sender);
                    board.Receive(input,count,((IPEndPoint)sender).Address,now);
                }
                catch(SocketException e) when(e.SocketErrorCode==SocketError.WouldBlock) { break; }
                catch(SocketException e) when(e.SocketErrorCode==SocketError.MessageSize)
                {
                    // Windows rejects oversize UDP packets, while other stacks return a truncated prefix.
                }
            }
        }

        /// <summary>Leave immediately where possible. A lost goodbye still expires at the receivers.</summary>
        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            try { Withdraw(); }
            catch(SocketException) { /* The selected interface may already have disappeared. */ }
            finally
            {
                socket.Dispose();
#if UNITY_ANDROID && !UNITY_EDITOR
                try { wifiLock?.Call("release"); }
                catch(AndroidJavaException) { Debug.LogWarning("Wi-Fi lock no longer available."); }
                finally { wifiLock?.Dispose();wifiLock=null; }
#endif
            }
        }
    }
#endif
}
