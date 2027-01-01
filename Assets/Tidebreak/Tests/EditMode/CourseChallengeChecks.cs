using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class CourseChallengeChecks
    {
        // Distances in a fixture are lap-relative. The simulation observes unwrapped metres.
        static void Sweep(Course track,Pilot p,float from,float to,float x0=0,float h0=0)
        {
            float offset=(p.Lap-1)*track.Length;
            p.S=offset+to;
            CourseChallenge.Observe(track,p,offset+from,x0,h0);
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void EachVenueAwardsOneDistinctBitPerZonePerLap(int id)
        {
            var track=new Course(id);
            Assert.AreEqual(CourseChallenge.PerLap,track.Challenges.Length);
            var p=new Pilot(0,0);
            int earned=0;
            for(int lap=1;lap<=Race.Laps;lap++)
            {
                p.Lap=lap;
                float previous=0;
                foreach(var z in track.Challenges)
                {
                    Assert.Greater(z.Start,previous);
                    Assert.Greater(z.End,z.Start);
                    Assert.Less(z.End,track.Length);
                    previous=z.End;
                    void Pass()
                    {
                        p.Boost=id==1;
                        p.H=id==4?2:0;
                        p.X=id==5?z.NodeX(0):z.X;
                        Sweep(track,p,z.Start-1,z.Start,p.X,p.H);
                        float x0=p.X;
                        if(id==5) p.X=z.NodeX(1);
                        Sweep(track,p,z.Start,id==5?z.NodeS(1):z.End,x0,p.H);
                    }
                    Pass();
                    int expected=(1<<++earned)-1;
                    Assert.AreEqual(expected,p.Stamps);
                    Assert.AreEqual(1f,p.ChallengeFill);
                    Pass();
                    Assert.AreEqual(expected,p.Stamps);
                    Assert.AreEqual(earned,CourseChallenge.Count(p.Stamps));
                    Sweep(track,p,z.End,z.End+1);
                    Assert.AreEqual(0f,p.ChallengeFill);
                }
            }
            Assert.AreEqual(CourseChallenge.Total,CourseChallenge.Count(-1));
        }

        [Test]
        public void SunCountsOnlyBoostedMetresInsideOneZone()
        {
            var track=new Course(1);
            var z=track.Challenges[0];
            var p=new Pilot(0,0){Boost=true};
            Sweep(track,p,z.Start-25,z.Start+12);
            Assert.AreEqual(.5f,p.ChallengeFill);
            p.Boost=false;
            Sweep(track,p,z.Start+12,z.End-11);
            Assert.AreEqual(.5f,p.ChallengeFill);
            p.Boost=true;
            Sweep(track,p,z.End-11,z.End+15);
            Assert.AreEqual(0,p.Stamps);
            var next=track.Challenges[1];
            Sweep(track,p,next.Start-1,next.Start+12);
            Assert.AreEqual(.5f,p.ChallengeFill);
            p.Boost=false;
            Sweep(track,p,next.Start+12,next.Start+20);
            p.Boost=true;
            Sweep(track,p,next.Start+20,next.Start+32);
            Assert.AreEqual(2,p.Stamps);
        }

        [TestCase(.5f,0f,0f)] [TestCase(0f,-6.1f,0f)] [TestCase(0f,0f,.1f)]
        public void IceRequiresAnUninterruptedGlide(float height,float side,float hit)
        {
            var track=new Course(2);
            float s=track.Challenges[0].Start;
            var p=new Pilot(0,0){Side=6};
            Sweep(track,p,s-1,s+18);
            Assert.AreEqual(.5f,p.ChallengeFill);
            p.H=height; p.Side=side; p.Hit=hit;
            Sweep(track,p,s+18,s+19);
            Assert.AreEqual(0f,p.ChallengeFill);
            p.H=p.Side=p.Hit=0;
            Sweep(track,p,s+19,s+54);
            Assert.AreEqual(0,p.Stamps);
            Sweep(track,p,s+54,s+55);
            Assert.AreEqual(1,p.Stamps);
        }

        [TestCase(0)] [TestCase(1)]
        public void SignalChecksTheIndicatedSideAtTheLine(int index)
        {
            var track=new Course(3);
            var z=track.Challenges[index];
            var p=new Pilot(0,0){X=3*z.Side};
            Sweep(track,p,z.End-1,z.End+1,-3*z.Side);
            Assert.AreEqual(0,p.Stamps);
            p.X=-2*z.Side;
            Sweep(track,p,z.End-1,z.End+1,4*z.Side);
            Assert.AreEqual(1<<index,p.Stamps);
        }

        [Test]
        public void RainbowUsesInterpolatedHeightEvenWhenLandingBeyondTheLine()
        {
            var track=new Course(4);
            float end=track.Challenges[0].End;
            var p=new Pilot(0,0){H=3};
            Sweep(track,p,end-1,end+1);
            Assert.AreEqual(0,p.Stamps);
            p.H=0;
            Sweep(track,p,end-1,end+1,h0:3.2f);
            Assert.AreEqual(1,p.Stamps);
        }

        [Test]
        public void CityNeedsTwoConsecutivePadsAndSamplesTheExactCrossings()
        {
            var track=new Course(5);
            var z=track.Challenges[0];
            var p=new Pilot(0,0);
            void Cross(int i,float from,float to)
            {
                p.X=to;
                Sweep(track,p,z.NodeS(i)-1,z.NodeS(i)+1,from);
            }
            Cross(0,2*z.NodeX(0),0);
            Assert.AreEqual(.5f,p.ChallengeFill);
            Cross(1,12,0);
            Assert.AreEqual(0f,p.ChallengeFill);
            Cross(2,0,2*z.NodeX(2));
            Assert.AreEqual(0,p.Stamps);
            z=track.Challenges[1];
            Cross(0,0,0);
            Assert.AreEqual(0f,p.ChallengeFill);
            Cross(1,-6,6);
            Assert.AreEqual(.5f,p.ChallengeFill);
            Cross(2,0,2*z.NodeX(2));
            Assert.AreEqual(2,p.Stamps);
        }

        [TestCase(0,Mode.TimeTrial)] [TestCase(1,Mode.Story)] [TestCase(2,Mode.Story)]
        public void FirstCourseAndStoryCannotEnableChallenges(int id,Mode mode)
        {
            var race=new Race(new Course(id),mode);
            Assert.IsFalse(race.Challenges);
            race.SetChallenges(true);
            Assert.IsFalse(race.Challenges);
            Assert.AreEqual(0,race.Me.Stamps);
            Assert.AreEqual(0f,race.Me.ChallengeFill);
        }

        [Test]
        public void OfflineToggleKeepsAwardsButDropsPartialProgress()
        {
            var race=new Race(new Course(1),Mode.TimeTrial);
            Assert.IsTrue(race.Challenges);
            race.Me.Stamps=1;
            race.Me.ChallengeFill=.5f;
            race.SetChallenges(false);
            Assert.IsFalse(race.Challenges);
            Assert.AreEqual(0f,race.Me.ChallengeFill);
            race.SetChallenges(true);
            Assert.IsTrue(race.Challenges);
            Assert.AreEqual(1,race.Me.Stamps);
            Assert.AreEqual(0f,race.Me.ChallengeFill);
        }

        [Test]
        public void RememberOnlyImprovedCompletedUnassistedCollections()
        {
            var prefs=new Preferences();
            var track=new Course(1);
            Race Finish(bool assist)
            {
                var trial=new Race(track,Mode.TimeTrial);
                var p=trial.Me;
                p.Stamps=0x81; p.Lap=Race.Laps; p.S=trial.Total-.25f; p.V=70;
                p.Next=track.Lines.Length*Race.Laps;
                trial.Tick(default,assist);
                Assert.IsTrue(trial.Finished);
                return trial;
            }
            Assert.IsFalse(prefs.RememberStamps(Finish(true)));
            var race=Finish(false);
            prefs.ChallengesOff=true;
            Assert.IsFalse(prefs.RememberStamps(race));
            prefs.ChallengesOff=false;
            race.SetChallenges(false);
            Assert.IsFalse(prefs.RememberStamps(race));
            race.SetChallenges(true);
            Assert.IsTrue(prefs.RememberStamps(race));
            Assert.AreEqual(2,prefs.BestStamps[1]);
            Assert.IsFalse(prefs.RememberStamps(race));
            race.Me.Stamps=1;
            Assert.IsFalse(prefs.RememberStamps(race));
            Assert.AreEqual(2,prefs.BestStamps[1]);
            race.Me.Stamps=0x83;
            Assert.IsTrue(prefs.RememberStamps(race));
            Assert.AreEqual(3,prefs.BestStamps[1]);
            Assert.AreEqual(0,prefs.BestStamps[0]);
        }

        [Test]
        public void CrewCollectionWaitsForTheRoomAndTheLocalFinish()
        {
            var prefs=new Preferences();
            var race=new Race(new Course(3),Mode.Versus,local:1);
            var pair=new[]{new Pilot(0,0),new Pilot(1,1){Stamps=7,Finish=30}};
            race.Receive(pair,4_000,0,false);
            Assert.IsFalse(prefs.RememberStamps(race));
            pair[1].Finish=0;
            race.Receive(pair,4_001,0,true);
            Assert.IsFalse(prefs.RememberStamps(race));
            pair[1].Finish=30;
            race.Receive(pair,4_002,0,true);
            Assert.IsTrue(prefs.RememberStamps(race));
            Assert.AreEqual(3,prefs.BestStamps[3]);
        }

        [Test]
        public void CaptureOnlyAnnouncesNewLocalBitsOnce()
        {
            var race=new Race(new Course(2),Mode.Relay,local:1);
            var run=new RegattaRun(race,false);
            int calls=0;
            run.Stamp=()=>calls++;
            race.Pilots[0].Stamps=1;
            run.Capture(0);
            Assert.AreEqual(0,calls);
            race.Me.Stamps=1;
            run.Capture(0);
            Assert.AreEqual(1,calls);
            float duration=run.StampNotice;
            Assert.Greater(duration,0);
            run.Capture(.1f);
            Assert.Less(run.StampNotice,duration);
            run.Capture(duration);
            Assert.AreEqual(0f,run.StampNotice);
            Assert.AreEqual(1,calls);
            race.Me.Stamps|=0x82;
            run.Capture(0);
            run.Capture(0);
            Assert.AreEqual(2,calls);
            Assert.AreEqual(duration,run.StampNotice);
            Assert.AreEqual(0,race.Events.Count);
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void IdenticalTrialInputsLeavePhysicsResultsAndGhostUnchanged(int id)
        {
            var track=new Course(id);
            var off=new Race(track,Mode.TimeTrial,challenges:false);
            var on=new Race(track,Mode.TimeTrial,challenges:true);
            Assert.AreEqual(id!=0,on.Challenges);
            Assert.IsFalse(off.Challenges);
            var a=off.Me;
            var b=on.Me;
            for(int tick=0;tick<60_000 && !off.Finished;tick++)
            {
                var input=off.Guide(a,true);
                off.Tick(input);
                on.Tick(input);
                // Avoid NUnit allocations inside the 120 Hz loop.
                if(a.S!=b.S || a.X!=b.X || a.H!=b.H || a.V!=b.V || a.Score!=b.Score ||
                   a.Energy!=b.Energy || off.Finished!=on.Finished || a.Stamps!=0 || a.ChallengeFill!=0)
                    Assert.Fail($"Course {id} diverged at tick {off.Ticks}");
            }
            Assert.IsTrue(off.Finished && on.Finished);
            Assert.AreEqual(off.Time,on.Time);
            Assert.AreEqual(a.Finish,b.Finish);
            Assert.AreEqual(a.FirstLap,b.FirstLap);
            Assert.AreEqual(a.Score,b.Score);
            Assert.AreEqual(a.Energy,b.Energy);
            Assert.AreEqual(off.Tape.Pack(),on.Tape.Pack());
            CollectionAssert.AreEqual(off.Events,on.Events);
            b.Stamps=0;
            b.ChallengeFill=0;
            Assert.AreEqual(JsonUtility.ToJson(a),JsonUtility.ToJson(b));
        }
    }
}