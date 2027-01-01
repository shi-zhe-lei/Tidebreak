using System;

namespace Tidebreak
{
    /// <summary>Offline QR version 2-L for a desktop host's short ASCII URL. No runtime image or network dependency.</summary>
    internal static class LocalQr
    {
        const int Size=25, Border=4, DataWords=34;
        // Coefficients after the leading 1 of the QR generator for ten check words.
        static readonly byte[] Generator={216,194,159,111,199,94,95,113,157,193};

        /// <summary>Return black modules indexed [x,y] from the upper left, with four white modules on every side.</summary>
        public static bool[,] Encode(string url)
        {
            if(string.IsNullOrEmpty(url) || url.Length>32) throw new ArgumentException("Expected 1 to 32 ASCII bytes.",nameof(url));
            var words=Codewords(url);
            var pixels=new bool[Size+2*Border,Size+2*Border];
            var reserved=new bool[Size,Size];
            void Set(int x,int y,bool ink)
            {
                reserved[x,y]=true;
                pixels[x+Border,y+Border]=ink;
            }
            void Target(int cx,int cy,int radius)
            {
                for(int y=Math.Max(0,cy-radius);y<=Math.Min(Size-1,cy+radius);y++)
                for(int x=Math.Max(0,cx-radius);x<=Math.Min(Size-1,cx+radius);x++)
                {
                    int ring=Math.Max(Math.Abs(x-cx),Math.Abs(y-cy));
                    Set(x,y,radius==2?ring!=1:ring<2 || ring==3);
                }
            }
            Target(3,3,4);
            Target(21,3,4);
            Target(3,21,4);
            Target(18,18,2);
            for(int i=8;i<=16;i++)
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
                if(i<8) Set(24-i,8,ink);
                else Set(8,10+i,ink);
            }
            Set(8,17,true);

            // Read codewords MSB first, zigzag in column pairs, and mask the final seven zero bits too.
            int bit=0;
            bool up=true;
            for(int right=Size-1;right>0;right-=2)
            {
                if(right==6) right--;
                for(int row=0;row<Size;row++)
                for(int side=0;side<2;side++)
                {
                    int x=right-side,y=up?Size-1-row:row;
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
        static byte[] Codewords(string url)
        {
            var words=new byte[DataWords+Generator.Length];
            words[0]=(byte)(0x40 | (url.Length>>4));
            words[1]=(byte)(url.Length<<4);
            for(int i=0;i<url.Length;i++)
            {
                int c=url[i];
                if(c<33 || c>126) throw new ArgumentException("Expected a printable ASCII URL.",nameof(url));
                words[i+1]|=(byte)(c>>4);
                words[i+2]=(byte)(c<<4);
            }
            for(int i=url.Length+2;i<DataWords;i++) words[i]=(byte)((i-url.Length)%2==0?0xec:0x11);

            // One Reed-Solomon block. The tail of the array doubles as the remainder register.
            for(int i=0;i<DataWords;i++)
            {
                int factor=words[i]^words[DataWords];
                for(int j=0;j<Generator.Length;j++)
                {
                    int next=j+1==Generator.Length?0:words[DataWords+j+1];
                    words[DataWords+j]=(byte)(next^Multiply(factor,Generator[j]));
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
