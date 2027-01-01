namespace Tidebreak
{
    /// <summary>Stable lobby numbers P1–P6. Only occupied seats are simulated, in ascending slot order.</summary>
    public readonly struct SeatGrid
    {
        public const int Capacity=6,All=(1<<Capacity)-1;
        public readonly int Filled,Bots;
        public SeatGrid(int filled,int bots) { Filled=filled;Bots=bots; }

        static int Bits(int bits)
        {
            int n=0;
            for(int b=bits&All;b!=0;b&=b-1) n++;
            return n;
        }

        public int Count=>Bits(Filled);
        public int BotCount=>Bits(Bots);
        public bool Valid=>(Filled&~All)==0 && (Filled&1)!=0 && (Bots&~Filled)==0 && (Bots&1)==0;
        public bool Occupied(int slot)=>(uint)slot<Capacity && (Filled&(1<<slot))!=0;
        public bool Cpu(int slot)=>(uint)slot<Capacity && (Bots&(1<<slot))!=0;
        public bool IsBot(int index)=>Cpu(Slot(index));
        public static SeatGrid Full(int count)=>new(count<1 || count>Capacity?0:(1<<count)-1,0);

        /// <summary>Map a simulation index back to a lobby number even if the middle pair was left empty.</summary>
        public int Slot(int index)
        {
            if((uint)index<Capacity)
                for(int s=0;s<Capacity;s++)
                    if(Occupied(s) && index--==0) return s;
            return -1;
        }

        public int Index(int slot)=>Occupied(slot)?Bits(Filled&((1<<slot)-1)):-1;
        public int Team(int index)=>Slot(index)>>1;

        // Pair 1/2, 3/4, 5/6. Never slide an incomplete crew into another team's vacant seat.
        public int Missing
        {
            get
            {
                int paired=((Filled&0x15)<<1)|((Filled&0x2a)>>1);
                return paired&~Filled;
            }
        }
        public bool Ready(bool relay)=>Valid && Count>=2 && (!relay || Missing==0);
    }
}
