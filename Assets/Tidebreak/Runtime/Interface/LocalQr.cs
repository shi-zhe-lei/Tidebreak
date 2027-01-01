using System;

namespace Tidebreak
{
    /// <summary>Offline version 2-L and 3-L QR codes for mobile and spectator links. No runtime image or network dependency.</summary>
    internal static class LocalQr
    {
        const int Border=4;
        // Coefficients after the leading 1 for ten or fifteen check words.
        static readonly byte[] ShortBlock={216,194,159,111,199,94,95,113,157,193};
        static readonly byte[] WatchBlock={29,196,111,163,112,74,10,105,105,139,132,151,32,134,26};

        /// <summary>Return black modules indexed [x,y] from the upper left, with four white modules on every side.</summary>
        public static bool[,] Encode(string url)=>Modules(url,25,34,ShortBlock);

        internal static bool[,] Watch(string url)=>Modules(url,29,55,WatchBlock);

        static bool[,] Modules(string url,int size,int data,byte[] generator)
        {
            if(string.IsNullOrEmpty(url) || url.Length>data-2) throw new ArgumentException("Invalid QR payload size.",nameof(url));
            var words=Codewords(url,data,generator);
            var pixels=new bool[size+2*Border,size+2*Border];
            var reserved=new bool[size,size];
            void Set(int x,int y,bool ink)
            {
                reserved[x,y]=true;
                pixels[x+Border,y+Border]=ink;
            }
            void Target(int cx,int cy,int radius)
            {
                for(int y=Math.Max(0,cy-radius);y<=Math.Min(size-1,cy+radius);y++)
                for(int x=Math.Max(0,cx-radius);x<=Math.Min(size-1,cx+radius);x++)
                {
                    int ring=Math.Max(Math.Abs(x-cx),Math.Abs(y-cy));
                    Set(x,y,radius==2?ring!=1:ring<2 || ring==3);
                }
            }
            Target(3,3,4);
            Target(size-4,3,4);
            Target(3,size-4,4);
            Target(size-7,size-7,2);
            for(int i=8;i<=size-9;i++)
            {
                Set(i,6,i%2==0);
                Set(6,i,i%2==0);
            }

            // Two copies of the format information for level L, mask 0.
            for(int i=0;i<15;i++)
            {
                bool ink=(0x77c4 & (1<<i))!=0;
                if(i<8) Set(8,i<6?i:i+1,ink);
                else Set(i==8?7:14-i,8,ink);
                if(i<8) Set(size-1-i,8,ink);
                else Set(8,size-15+i,ink);
            }
            Set(8,size-8,true);

            // Read codewords MSB first, zigzag in column pairs, and mask the final seven zero bits too.
            int bit=0;
            bool up=true;
            for(int right=size-1;right>0;right-=2)
            {
                if(right==6) right--;
                for(int row=0;row<size;row++)
                for(int side=0;side<2;side++)
                {
                    int x=right-side,y=up?size-1-row:row;
                    if(reserved[x,y]) continue;
                    bool ink=bit<words.Length*8 && (words[bit/8]&(128>>(bit%8)))!=0;
                    pixels[x+Border,y+Border]=ink ^ ((x+y)%2==0);
                    bit++;
                }
                up=!up;
            }
            return pixels;
        }

        /// <summary>Byte mode and length occupy twelve bits. The final low nibble terminates the stream.</summary>
        static byte[] Codewords(string url,int data,byte[] generator)
        {
            var words=new byte[data+generator.Length];
            words[0]=(byte)(0x40 | (url.Length>>4));
            words[1]=(byte)(url.Length<<4);
            for(int i=0;i<url.Length;i++)
            {
                int c=url[i];
                if(c<33 || c>126) throw new ArgumentException("Expected a printable ASCII URL.",nameof(url));
                words[i+1]|=(byte)(c>>4);
                words[i+2]=(byte)(c<<4);
            }
            for(int i=url.Length+2;i<data;i++) words[i]=(byte)((i-url.Length)%2==0?0xec:0x11);

            // One Reed-Solomon block. The tail of the array doubles as the remainder register.
            for(int i=0;i<data;i++)
            {
                int factor=words[i]^words[data];
                for(int j=0;j<generator.Length;j++)
                {
                    int next=j+1==generator.Length?0:words[data+j+1];
                    words[data+j]=(byte)(next^Multiply(factor,generator[j]));
                }
            }
            return words;
        }

        static int Multiply(int a,int b)
        {
            int value=0;
            for(;b!=0;b>>=1)
            {
                if((b&1)!=0) value^=a;
                a=(a<<1)^((a&128)==0?0:0x11d);
            }
            return value;
        }
    }
}
