using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class RaceChecks
    {
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void AssistCanReadEveryLineWithoutHittingARecordedBarrier(int id)
        {
            var race=new Race(new Course(id));
            for(int i=0;i<60_000 && !race.Finished;i++) race.Tick(default,true);
            Assert.IsTrue(race.Finished);
            Assert.AreEqual(0,race.Me.Bumps);
            Assert.AreEqual(race.Track.Lines.Length*Race.Laps,race.Me.Next);
            Assert.Greater(race.Me.Gates,24);
            Assert.Greater(race.Me.Finish,race.Me.FirstLap);
            Assert.IsTrue(race.Assisted);
            Debug.Log($"Course {id} time={race.Me.Finish:F2} gates={race.Me.Gates} place={race.Me.Place}");
            var ghost=Replay.Unpack(race.Tape.Pack(),race.Track.Length);
            Assert.IsNotNull(ghost);
            Assert.IsTrue(ghost.Sample(5,out var pose));
            Assert.Greater(pose.x,100);
            Assert.IsFalse(ghost.Sample(race.Time+1,out _));
            int frozen=race.Ticks;
            race.Tick();
            Assert.AreEqual(frozen,race.Ticks);
        }

        [Test]
        public void CoOpNeedsBothPilotsAtTheSameGate()
        {
            var race=new Race(new Course(0),Mode.Relay);
            var pair=new Controls[2];
            for(int t=0;t<24_000&&!race.Finished;t++)
            {
                for(int i=0;i<2;i++) pair[i]=race.Guide(race.Pilots[i],true);
                race.Tick(crew:pair);
            }
            Assert.IsTrue(race.Finished);
            Assert.GreaterOrEqual(race.Links,race.LinkTarget);
            Assert.LessOrEqual(race.Links,Mathf.Min(race.Pilots[0].Gates,race.Pilots[1].Gates));
        }

        [Test]
        public void TimedOutCrewCannotClaimALink()
        {
            var race=new Race(new Course(0),Mode.Relay);
            float gate=race.Track.Lines[0].S;
            var pair=new Controls[2];
            race.Pilots[0].S=gate-.1f; race.Pilots[0].X=0; race.Pilots[0].V=70;
            race.Tick(crew:pair);
            for(int t=0;t<4*Race.Frequency;t++) {race.Pilots[1].S=0; race.Tick(crew:pair);}
            race.Pilots[1].S=gate-.1f; race.Pilots[1].X=0;
            race.Tick(crew:pair);
            Assert.AreEqual(1,race.Pilots[1].Gates);
            Assert.AreEqual(0,race.Links);
        }

        [TestCase(0f,1)] [TestCase(2f,0)]
        public void SweptBoomContactAccountsForJumpHeight(float altitude,int expectedBumps)
        {
            var race=new Race(new Course(0),Mode.TimeTrial);
            var p=race.Me;
            var boom=race.Track.Lines[2];
            p.X=boom.X; p.H=altitude; p.S=boom.S-.25f; p.V=100; p.Next=2;
            race.Tick();
            Assert.AreEqual(expectedBumps,p.Bumps);
            Assert.AreEqual(3,p.Next);
        }

        [Test]
        public void EqualCommandsGiveIdenticalTracesAtDifferentRenderRates()
        {
            var course=new Course(0);
            float Drive(int fps)
            {
                var race=new Race(course,Mode.TimeTrial);
                for(int i=0;i<fps*40;i++)
                    for(int j=i*120/fps;j<(i+1)*120/fps;j++)
                        race.Tick(new Controls {Throttle=true,Steer=Mathf.Sin(j*.021f),Jump=j%340==0,Boost=j%600<121});
                return race.Me.S;
            }
            Assert.AreEqual(Drive(24),Drive(60));
            Assert.AreEqual(Drive(60),Drive(144));
            Assert.IsNull(Replay.Unpack("bad#",course.Length));
        }
    }
}
