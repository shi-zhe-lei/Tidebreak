using System;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>A voluntary event in a stretch of one lap. Distances and lateral offsets are in course metres.</summary>
    public readonly struct CourseChallenge
    {
        public readonly float Start,End,X;
        public readonly int Side;
        public const int PerLap=4, Total=Race.Laps*PerLap;
        public const float SunLength=24, IceLength=36, RainbowHeight=1.6f, PadRadius=5;
        const float SideMargin=1;

        CourseChallenge(float start,float end,int side=0,float x=0)
        {
            Start=start;End=end;Side=side;X=x;
        }

        /// <summary>City lights cross the channel in a three-beat sweep, finishing on the indicated side.</summary>
        public float NodeS(int i)=>Lerp(Start,End,i*.5f);
        public float NodeX(int i)=>(i-1)*6*Side;

        /// <summary>Author around existing lines. A missed challenge must never add an obstacle to the racing line.</summary>
        internal static CourseChallenge[] For(Course course)
        {
            CourseChallenge Signal(float start,int side)=>new(start,start+94,side,side*course.Width*.5f);
            CourseChallenge Rainbow(int ramp)
            {
                foreach(var line in course.Lines)
                    if(line.Kind==Feature.Ramp && ramp--==0) return new(line.S,line.S+49,0,line.X);
                throw new InvalidOperationException("A rainbow requires its authored launch ramp.");
            }
            return course.Id switch
            {
                // Each strait starts just after a gate that can replenish the pilot's charge.
                1=>new CourseChallenge[]{new(194,294),new(1_333,1_433),new(2_647,2_747),new(4_002,4_102)},
                2=>new CourseChallenge[]{new(182,292),new(1_997,2_107),new(2_722,2_832),new(5_696,5_806)},
                3=>new[]{Signal(211,1),Signal(2_703,-1),Signal(4_844,1),Signal(5_265,-1)},
                4=>new[]{Rainbow(0),Rainbow(1),Rainbow(3),Rainbow(5)},
                // Four existing neon arcades. The sweep starts after a barrier, never on it.
                5=>new CourseChallenge[]{new(1_650,1_734,1),new(5_106,5_198,-1),
                                         new(8_160,8_252,-1),new(10_004,10_096,1)},
                _=>Array.Empty<CourseChallenge>()
            };
        }

        public static int Count(int bits)
        {
            int n=0;
            for(int mask=bits&((1<<Total)-1);mask!=0;mask&=mask-1) n++;
            return n;
        }

        /// <summary>Observe an already integrated tick. Write only collection state, never forces, charge or race events.</summary>
        internal static void Observe(Course course,Pilot p,float before,float x0,float h0)
        {
            int lap=p.Lap-1;
            float from=before-lap*course.Length,to=p.S-lap*course.Length;
            for(int i=0;i<course.Challenges.Length;i++)
            {
                var zone=course.Challenges[i];
                if(to<zone.Start) break;
                if(from>=zone.End) continue;
                int bit=1<<(lap*PerLap+i);
                if((p.Stamps&bit)!=0) { p.ChallengeFill=1; return; }
                if(from<zone.Start) p.ChallengeFill=0;
                zone.Sample(course.Id,p,from,to,x0,h0);
                if(p.ChallengeFill>=.999999f)
                {
                    p.ChallengeFill=1;
                    p.Stamps|=bit;
                }
                return;
            }
            p.ChallengeFill=0;
        }

        // Sample line crossings at the same fractional tick as the gates, including fast jumps and short boosts.
        void Sample(int id,Pilot p,float from,float to,float x0,float h0)
        {
            float advance=Max(0,Min(to,End)-Max(from,Start));
            float span=Max(.0001f,to-from);
            switch(id)
            {
                case 1:
                    if(p.Boost) p.ChallengeFill+=advance/SunLength;
                    break;
                case 2:
                    bool smooth=p.H<.5f && Abs(p.Side)<=6 && p.Hit<=0;
                    p.ChallengeFill=smooth?p.ChallengeFill+advance/IceLength:0;
                    break;
                case 3:
                    float lane=Lerp(x0,p.X,(End-from)/span)*Side;
                    p.ChallengeFill=lane<SideMargin?0:to>=End?1:.8f;
                    break;
                case 4:
                    float height=Lerp(h0,p.H,(End-from)/span);
                    p.ChallengeFill=to>=End?(height>=RainbowHeight?1:0):.86f*Clamp01(height/RainbowHeight);
                    break;
                case 5:
                    for(int node=0;node<3;node++)
                    {
                        float at=NodeS(node);
                        if(from>=at || to<at) continue;
                        bool hit=Abs(Lerp(x0,p.X,(at-from)/span)-NodeX(node))<=PadRadius;
                        p.ChallengeFill=hit?p.ChallengeFill+.5f:0;
                        if(p.ChallengeFill>=1) break;
                    }
                    break;
            }
        }
    }
}
