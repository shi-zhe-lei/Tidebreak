using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class VoyageChecks
    {
        RegattaRun Sail(Mode mode,int stage,bool assist=false,bool coast=false)
        {
            var run=new RegattaRun(new Race(new Course(stage),mode),false){Countdown=0,Auto=assist};
            var race=run.Race;
            while(!race.Finished && race.Time<500)
            {
                var u=race.Guide(race.Me,true);
                if(coast) {u.Throttle=false;u.Boost=false;}
                run.Advance(Race.Step,u);
            }
            Assert.IsTrue(race.Finished);
            return run;
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void StoryHasOneOptionalListeningPassage(int stage)
        {
            var heard=Sail(Mode.Story,stage,false,true);
            Assert.AreEqual(1,heard.Race.Pilots.Length);
            Assert.IsTrue(heard.Story.Heard);
            Assert.AreEqual(1,heard.Race.LapCount);
            Assert.AreEqual(0,heard.Race.Me.Bumps);
            var missed=Sail(Mode.Story,stage);
            Assert.IsFalse(missed.Story.Heard);
            Assert.IsTrue(missed.Race.Finished);
            Assert.AreEqual(2,Story.Clue(stage,false,false).Length);
            Assert.AreEqual(2,Story.Clue(stage,true,true).Length);
        }

        [Test]
        public void ReplayCanScrubInBothDirectionsWithoutChangingTimesOrCupPoints()
        {
            var run=Sail(Mode.Cup,1);
            var cup=new Tour();cup.Start(1);run.Post(cup,false);
            var race=run.Race;
            var film=race.Recap;
            Assert.IsTrue(film.Ready);
            int ticks=race.Ticks,points=cup.Scores[0];
            float finish=race.Me.Finish;
            film.Restart(false);
            Assert.AreEqual(finish-6,film.Time,.001f);
            float start=film.Me.S;
            Assert.AreNotSame(film.Me,race.Me);
            for(int i=1;i<=600;i++)
            {
                float prev=film.Me.S;
                film.Seek(i*.01f);
                Assert.That(film.Me.S,Is.InRange(prev,prev+1.32f));
            }
            Assert.AreEqual(race.Total,film.Me.S,.001f);
            film.Seek(-10);Assert.AreEqual(start,film.Me.S,.001f);
            film.Seek(60);Assert.AreEqual(finish,film.Time,.001f);
            film.Me.S=0;run.Post(cup,false);
            Assert.AreEqual(race.Total,race.Me.S,.001f);
            Assert.AreEqual(finish,race.Me.Finish);
            Assert.AreEqual(points,cup.Scores[0]);
            Assert.AreEqual(ticks,race.Ticks);
        }

        [Test]
        public void EarlierLanCrossingSurvivesWaitingForSlowerRivals()
        {
            var race=new Race(new Course(0),Mode.Versus,0,1,2,1);
            for(int tick=5;tick<=2_400;tick+=5)
            {
                var leader=new Pilot(1,2){S=MinDistance(tick),Energy=tick/24f,Finish=tick>=1_200?10:0};
                var other=new Pilot(0,1){S=tick*.5f};
                race.Receive(new []{other,leader},tick,0,tick==2_400);
            }
            float MinDistance(int tick)=>Mathf.Min(tick,1_200);
            var clip=race.Recap;
            Assert.IsTrue(clip.Ready);
            clip.Restart(true);Assert.AreEqual(4,clip.Time,.001f);
            Assert.AreEqual(480,clip.Me.S,.01f);
            Assert.AreEqual(20,clip.Me.Energy,.01f);
            clip.Seek(3.15f);Assert.AreEqual(35.75f,clip.Me.Energy,.01f);
            clip.Seek(1);Assert.AreEqual(25,clip.Me.Energy,.01f);
            Assert.AreEqual(100,race.Me.Energy,.01f);
            clip.Seek(6);Assert.AreEqual(50,clip.Me.Energy,.01f);Assert.AreEqual(1_200,clip.Me.S,.01f);
            Assert.AreEqual(600,clip.Boats[0].S,.01f);
            Assert.AreEqual(1_200,race.Pilots[0].S,.01f);
            Assert.AreEqual(2_400,race.Ticks);
        }

        [Test]
        public void FreezeAndFirstTickHandleCountdownAndJumpEdges()
        {
            var run=new RegattaRun(new Race(new Course(1)),false);
            int calls=0;
            run.Beep=remaining=>calls++;
            run.Advance(1,default);run.Advance(1,default);run.Advance(1,default);
            Assert.AreEqual(3,calls);Assert.AreEqual(0,run.Race.Ticks);
            run.Race.Me.V=35;
            run.Advance(.002f,new Controls{Jump=true});
            run.Advance(.002f,default); Assert.AreEqual(0,run.Race.Me.Jumps);
            run.Advance(.017f,default); Assert.AreEqual(1,run.Race.Me.Jumps);
            int at=run.Race.Ticks;
            run.Advance(0,default); Assert.AreEqual(at,run.Race.Ticks);
        }

        [TestCase(2)] [TestCase(5)]
        public void CupRotatesFromSelectedVenueAndPostsOnlyOnce(int start)
        {
            var cup=new Tour();cup.Start(start);
            for(int i=0;i<3;i++)
            {
                Assert.AreEqual(start-2+(2+i)%3,cup.Venue);
                var leg=Sail(Mode.Cup,cup.Venue,i==1);
                leg.Post(cup,false);leg.Post(cup,false);
                int sum=0;
                foreach(int score in cup.Scores) sum+=score;
                Assert.AreEqual((i+1)*37,sum);
                Assert.AreEqual(i,cup.Leg);
                Assert.AreEqual(i>0,cup.Exhibited);
                cup.Next();
            }
            Assert.AreEqual(2,cup.Leg);
            cup.Start(1);
            CollectionAssert.AreEqual(new int[6],cup.Scores);
        }

        [Test]
        public void RecordingsContainOnlyDebouncedIntervalsUnderSixSeconds()
        {
            var pattern=new Reply();
            Assert.IsTrue(pattern.Tap());pattern.Tick(.08f);Assert.IsFalse(pattern.Tap());
            pattern.Tick(.13f);Assert.IsTrue(pattern.Tap());pattern.Tick(7);
            Assert.IsTrue(pattern.Complete);Assert.IsFalse(pattern.Tap());
            Assert.AreEqual("0,210",pattern.Save());
            var events=Reply.Read("0,210,6000,nan,-2");
            Assert.AreEqual(2,events.Length);
            Assert.AreEqual(.21f,events[1],.001f);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void TrialGhostStaysOnTrackAndSurvivesQuantisation(int stage)
        {
            var race=Sail(Mode.TimeTrial,stage).Race;
            var saved=race.Tape.Pack();
            var read=Replay.Unpack(saved,race.Track.Length);
            Assert.NotNull(read);
            for(float t=0;t<race.Time-.2f;t+=.225f)
            {
                Assert.IsTrue(race.Tape.Sample(t,out var before));
                Assert.IsTrue(read.Sample(t,out var after));
                Assert.Less(Vector4.Distance(before,after),.06f);
            }
            Assert.IsNull(Replay.Unpack("broken??",race.Track.Length));
            Assert.IsNull(Replay.Unpack(saved,race.Track.Length+100));
        }

        [Test]
        public void HdrHonoursExplicitOptOutAndKeepsHighlightsAbovePaperWhite()
        {
            var old=new Preferences();
            JsonUtility.FromJsonOverwrite("{\"Hdr\":false,\"Quality\":3,\"Limit\":5}",old);
            Assert.IsFalse(old.HdrDisabled);
            Assert.AreEqual(3,old.Quality);
            Assert.AreEqual(165,Preferences.Limits[old.Limit]);
            Assert.AreEqual(new Vector2(400,160),Horizon.Calibration(100,160,old));
            Assert.AreEqual(new Vector2(1_000,203),Horizon.Calibration(1_000,203,old));
            old.HdrDisabled=true;old.White=2;old.Peak=3;
            var saved=JsonUtility.FromJson<Preferences>(JsonUtility.ToJson(old));
            Assert.IsTrue(saved.HdrDisabled);
            Assert.AreEqual(new Vector2(600,100),Horizon.Calibration(100,160,saved));
        }

        [Test]
        public void FrameGraphPreservesShortHitchesThenExpiresThem()
        {
            var stats=new Telemetry();
            stats.Reset();
            int last=Telemetry.Bars-1;
            stats.TrackFrame(8);stats.TrackFrame(12);stats.TrackFrame(4);
            Assert.AreEqual(12,stats.Peak(last));
            stats.TrackFrame(51);
            Assert.AreEqual(12,stats.Peak(last-3));
            Assert.AreEqual(0,stats.Peak(last-2));
            Assert.AreEqual(51,stats.Peak(last));
            for(int i=0;i<Telemetry.Bars*5;i++) stats.TrackFrame(5);
            for(int i=0;i<Telemetry.Bars;i++) Assert.AreEqual(5,stats.Peak(i));
            stats.Reset();
            for(int i=0;i<Telemetry.Bars;i++) Assert.AreEqual(0,stats.Peak(i));
        }

        [TestCase("NVIDIA GeForce RTX 3070 Laptop GPU","RTX 3070")]
        [TestCase("Intel(R) UHD Graphics","Intel UHD")]
        [TestCase("Apple M3 Max","Apple M3 Max")]
        [TestCase(null,"--")]
        public void RendererLabelKeepsGpuIdentity(string model,string expected)
        {
            Assert.AreEqual(expected,Deck.AdapterLabel(model));
        }

        [Test]
        public void QualityAndRateAreDisplayPreferencesOnly()
        {
            CollectionAssert.Contains(Preferences.Limits,144);
            CollectionAssert.Contains(Preferences.Limits,240);
            CollectionAssert.Contains(Preferences.Limits,360);
            CollectionAssert.DoesNotContain(Preferences.Limits,-1);
            Assert.AreEqual(120,Race.Frequency);
            Assert.AreEqual("01:24.507",Deck.Timecode(84.507f));
        }

        [TestCase(30)] [TestCase(60)] [TestCase(75)] [TestCase(100)] [TestCase(120)]
        [TestCase(144)] [TestCase(165)] [TestCase(175)] [TestCase(240)] [TestCase(360)] [TestCase(540)]
        public void MenuNeverOffersAFasterLimitThanTheCurrentDisplay(int hz)
        {
            var p=new Preferences{Refresh=hz};
            Assert.AreEqual(hz,p.FrameCap);
            int previous=hz;
            for(int i=0;i<=Preferences.Limits.Length;i++)
            {
                p.StepLimit(-1);
                if(p.Automatic) break;
                Assert.Less(p.FrameCap,previous);
                Assert.Greater(p.FrameCap,0);
                previous=p.FrameCap;
            }
            Assert.AreEqual(hz,p.FrameCap);
            p.StepLimit(1);
            Assert.AreEqual(30,p.FrameCap);
        }

        [Test]
        public void LowerRatesSurviveMonitorChangesAndOldUncappedBecomesAutomatic()
        {
            Assert.AreEqual(60,Preferences.Nominal(59.94,144));
            Assert.AreEqual(165,Preferences.Nominal(164.997,60));
            Assert.AreEqual(75,Preferences.Nominal(double.NaN,75));
            Assert.AreEqual(0,Preferences.Nominal(0,double.PositiveInfinity));
            var p=new Preferences {Limit=8,Refresh=165};
            Assert.AreEqual(165,p.FrameCap);
            p.Refresh=60; Assert.AreEqual(60,p.FrameCap);
            p.Refresh=165;p.StepLimit(-1);Assert.AreEqual(144,p.FrameCap);
            p.Refresh=60;Assert.AreEqual(60,p.FrameCap);
            p.Refresh=240;Assert.AreEqual(144,p.FrameCap);
            p.VSync=true;Assert.AreEqual(240,p.FrameCap);
        }
    }
}
