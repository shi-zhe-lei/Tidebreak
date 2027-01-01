using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class ReferenceGhostChecks
    {
        readonly Course[] tracks=new Course[CourseSpec.Count];
        readonly float[] times=new float[CourseSpec.Count];
        string generated,exported;

        /// <summary>Run the actual solo model in the editor. Follow the intended line at full throttle without boost.</summary>
        [OneTimeSetUp]
        public void RecordReferenceLaps()
        {
            var rows=new StringBuilder();
            for(int id=0;id<tracks.Length;id++)
            {
                var track=tracks[id]=new Course(id);
                var race=new Race(track,Mode.TimeTrial,challenges:false);
                var pilot=race.Me;
                while(!race.Finished && race.Ticks<500*Race.Frequency)
                {
                    var input=race.Guide(pilot,true);
                    input.Boost=false;
                    race.Tick(input);
                }
                Assert.IsTrue(race.Finished,track.Spec.Code);
                Assert.AreEqual(0,pilot.Bumps,track.Spec.Code);
                Assert.AreEqual(0f,pilot.BoostTime);
                Assert.Greater(pilot.Gates,20);
                Assert.Greater(pilot.Jumps,0);
                Assert.That(race.Total/pilot.Finish,Is.InRange(58f,76f));
                times[id]=pilot.Finish;
                rows.AppendFormat(CultureInfo.InvariantCulture,"{0}|{1}|{2:R}|{3}\n",
                    id,track.Length,pilot.Finish,race.Tape.Pack());
            }
            generated=rows.ToString();
            string path=System.Environment.GetEnvironmentVariable("TIDEBREAK_EXPORT_GHOST");
            if(string.IsNullOrEmpty(path)) return;
            File.WriteAllText(path,generated,new UTF8Encoding(false));
            exported=File.ReadAllText(path,Encoding.UTF8);
            Assert.AreEqual(generated,exported);
        }

        /// <summary>First-pass exports read the destination back. Normal test runs exercise the shipped asset.</summary>
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void EveryCourseHasACompleteSoloPacer(int id)
        {
            var track=tracks[id];
            var fresh=ReferenceGhost.Read(track,generated);
            var tape=exported==null?ReferenceGhost.Load(track):ReferenceGhost.Read(track,exported);
            Assert.IsNotNull(fresh);
            Assert.IsNotNull(tape);
            // Native maths can differ slightly between editor platforms. Never require bit-identical new simulations.
            Assert.AreEqual(fresh.Count,tape.Count,15);
            Assert.IsTrue(tape.Sample(0,out var start));
            Assert.AreEqual(Vector4.zero,start);
            Assert.IsTrue(tape.Sample(times[id]*.5f,out var halfway));
            Assert.That(halfway.x,Is.InRange(track.Length*.85f,track.Length*1.15f));
            Assert.IsFalse(tape.Sample(times[id]+2,out _));
            float furthest=0,highest=0;
            for(int i=0;i<tape.Count-1;i++)
            {
                if(!tape.Sample(i*.1f,out var point)) Assert.Fail("Missing sample "+i);
                if(point.x<furthest || Mathf.Abs(point.y)>track.Width) Assert.Fail("Off course at "+i);
                furthest=point.x;
                highest=Mathf.Max(highest,point.z);
            }
            Assert.That(furthest,Is.InRange(track.Length*Race.Laps-14f,track.Length*Race.Laps));
            Assert.Greater(highest,2f);
            Debug.Log($"REFERENCE_GHOST {track.Spec.Code} time={times[id]:F2} samples={tape.Count}");
        }

        [Test]
        public void UnavailableOrInconsistentRowCannotSupplyAGhost()
        {
            var track=tracks[0];
            var first=generated.Substring(0,generated.IndexOf('\n'));
            string[] fields=first.Split('|');
            string Row(string id,string length,string time,string data)=>$"{id}|{length}|{time}|{data}";
            Assert.IsNull(ReferenceGhost.Read(track,null));
            Assert.IsNull(ReferenceGhost.Read(track,""));
            Assert.IsNull(ReferenceGhost.Read(track,"bad"));
            Assert.IsNull(ReferenceGhost.Read(tracks[1],first));
            Assert.IsNull(ReferenceGhost.Read(track,Row("1",fields[1],fields[2],fields[3])));
            Assert.IsNull(ReferenceGhost.Read(track,Row("0","1",fields[2],fields[3])));
            foreach(string time in new[]{"-1","0","NaN","Infinity","1","99,1"})
                Assert.IsNull(ReferenceGhost.Read(track,Row("0",fields[1],time,fields[3])));
            Assert.IsNull(ReferenceGhost.Read(track,Row("0",fields[1],fields[2],"#bad#")));
            Assert.IsNull(ReferenceGhost.Read(track,first.Substring(0,first.Length-4)));
            Assert.IsNotNull(ReferenceGhost.Read(track,first));
            Assert.IsNotNull(ReferenceGhost.Read(tracks[1],"bad\r\n"+generated.Substring(first.Length+1)));
        }
    }
}
