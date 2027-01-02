using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class GhostRecordChecks
    {
        // Exercise the production archive and key selection without touching the player's profile.
        sealed class MemoryRecords : GhostRecords
        {
            public readonly Dictionary<string,string> Lines=new();
            public readonly Dictionary<string,float> Times=new();
            public int Writes,Flushes;
            protected override string ReadLine(string key)=>Lines.TryGetValue(key,out var line)?line:"";
            protected override float ReadTime(string key)=>Times.TryGetValue(key,out var time)?time:0;
            protected override void WriteLine(string key,string line) { Lines[key]=line; Writes++; }
            protected override void WriteTime(string key,float time) { Times[key]=time; Writes++; }
            protected override void Flush()=>Flushes++;
        }

        Course home;
        Race trial,sprint,cup,other;

        // Feed guide commands as manual input. A single assisted tick disqualifies the whole recording.
        static Race Sail(Course track,Mode mode,bool boost=true,bool assisted=false)
        {
            var race=new Race(track,mode);
            while(!race.Finished && race.Ticks<500*Race.Frequency)
            {
                var input=race.Guide(race.Me,true);
                if(!boost) input.Boost=false;
                race.Tick(input,assisted && race.Ticks==1);
            }
            Assert.IsTrue(race.Finished);
            Assert.AreEqual(assisted,race.Assisted);
            return race;
        }

        [OneTimeSetUp]
        public void RecordTwoLapFixtures()
        {
            home=new Course(0);
            trial=Sail(home,Mode.TimeTrial);
            sprint=Sail(home,Mode.Sprint,false);
            cup=Sail(home,Mode.Cup);
            other=Sail(new Course(1),Mode.TimeTrial);
            Assert.Less(cup.Me.Finish,sprint.Me.Finish);
        }

        static void Post(MemoryRecords store,Race race,bool record,bool updated)
        {
            int writes=store.Writes,flushes=store.Flushes;
            Assert.AreEqual(record,store.Post(race,out bool saved));
            Assert.AreEqual(updated,saved);
            Assert.AreEqual(flushes+(record || updated?1:0),store.Flushes);
            if(!record && !updated) Assert.AreEqual(writes,store.Writes);
        }

        static Replay CheckLine(MemoryRecords store,Race race,Mode mode)
        {
            var line=store.Load(mode,race.Track);
            Assert.IsNotNull(line);
            Assert.AreEqual(race.Me.Finish,line.Finish);
            Assert.AreEqual(race.Tape.Count,line.Count);
            Assert.AreEqual(race.Tape.Pack(),line.Pack());
            return line;
        }

        [Test]
        public void SoloGhostsStartEnabledAndRememberIndependentOptOuts()
        {
            var options=new Preferences();
            JsonUtility.FromJsonOverwrite("{\"Quality\":1,\"RaceGhost\":false}",options);
            Assert.IsTrue(options.ShowGhost(Mode.TimeTrial));
            Assert.IsTrue(options.ShowGhost(Mode.Sprint));
            Assert.IsTrue(options.ShowGhost(Mode.Cup));
            options.ToggleGhost(Mode.Sprint);
            Assert.IsFalse(options.ShowGhost(Mode.Cup));
            Assert.IsTrue(options.ShowGhost(Mode.TimeTrial));
            options.ToggleGhost(Mode.TimeTrial);
            var restored=JsonUtility.FromJson<Preferences>(JsonUtility.ToJson(options));
            Assert.IsFalse(restored.ShowGhost(Mode.TimeTrial));
            Assert.IsFalse(restored.ShowGhost(Mode.Sprint));
            Assert.IsFalse(restored.ShowGhost(Mode.Cup));
            restored.ToggleGhost(Mode.Cup);
            Assert.IsTrue(restored.ShowGhost(Mode.Sprint));
            Assert.IsFalse(restored.ShowGhost(Mode.TimeTrial));
        }

        [TestCase(Mode.Story)] [TestCase(Mode.Versus)] [TestCase(Mode.Relay)]
        public void StoryAndRoomsNeverReadOrReplaceSoloLines(Mode mode)
        {
            var options=new Preferences{RaceGhost=true};
            Assert.IsFalse(options.ShowGhost(mode));
            options.ToggleGhost(mode);
            Assert.IsTrue(options.ShowGhost(Mode.Sprint));
            Assert.IsTrue(options.ShowGhost(Mode.TimeTrial));
            Assert.IsFalse(GhostRecords.Allowed(mode));
            var store=new MemoryRecords();
            Post(store,sprint,true,true);
            var race=mode==Mode.Story?Sail(home,mode):new Race(home,mode);
            if(race.Network)
                race.Receive(new[]{new Pilot(0,0){Finish=50},new Pilot(1,1){Finish=52}},6_240,0,true);
            Assert.IsTrue(race.Finished);
            Assert.IsNull(store.Load(mode,home));
            var run=new RegattaRun(race,store);
            Assert.IsNull(run.Ghost);
            Assert.IsFalse(run.DemoGhost);
            Post(store,race,false,false);
            CheckLine(store,sprint,Mode.Sprint);
        }

        [Test]
        public void OldTrialPayloadUsesItsExistingRecordTimeWithoutMigration()
        {
            var store=new MemoryRecords();
            store.Lines["tb.ghost.v1.0"]=trial.Tape.Pack();
            store.Times["tb.pb.v2.solo.0"]=trial.Me.Finish;
            CheckLine(store,trial,Mode.TimeTrial);
            Assert.IsNull(store.Load(Mode.Sprint,home));
            var run=new RegattaRun(new Race(home,Mode.TimeTrial),store);
            Assert.IsFalse(run.DemoGhost);
            Assert.AreEqual(trial.Me.Finish,run.Ghost.Finish);
            Post(store,trial,false,false);
            Assert.AreEqual(0,store.Writes);
        }

        [TestCase(1,Mode.TimeTrial)] [TestCase(1,Mode.Sprint)]
        [TestCase(2,Mode.TimeTrial)] [TestCase(2,Mode.Cup)]
        public void RebuiltCoursesKeepOldTimesAndLinesOutsideTheNewPool(int id,Mode mode)
        {
            var store=new MemoryRecords();
            var race=Sail(new Course(id),mode);
            bool solo=mode==Mode.TimeTrial;
            string key=(solo?"tb.ghost.v1.":"tb.ghost.race.v1.")+id;
            string score=(solo?"tb.pb.v2.solo.":"tb.pb.v2.race.")+id;
            // Even a readable old tape and faster record must not compete on the new route.
            var previous=Sail(race.Track,mode,boost:false);
            string old=previous.Tape.Pack();
            float best=race.Me.Finish-1;
            store.Lines[key]=old;
            store.Times[key+".time"]=previous.Me.Finish;
            store.Times[score]=best;
            Assert.IsNull(store.Load(mode,race.Track));
            Assert.AreEqual(score+".r2",RegattaRun.RecordKey(mode,id));
            Post(store,race,true,true);
            CheckLine(store,race,mode);
            if(!solo) CheckLine(store,race,mode==Mode.Sprint?Mode.Cup:Mode.Sprint);
            Assert.AreEqual(race.Tape.Pack(),store.Lines[key+".r2"]);
            Assert.AreEqual(race.Me.Finish,store.Times[score+".r2"]);
            Assert.AreEqual(race.Me.Finish,store.Times[key+".r2.time"]);
            Assert.AreEqual(old,store.Lines[key]);
            Assert.AreEqual(best,store.Times[score]);
            Assert.AreEqual(previous.Me.Finish,store.Times[key+".time"]);
        }

        [TestCase(0)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void ExistingCoursesRetainTheirRecordAndGhostKeys(int id)
        {
            Assert.AreEqual(id.ToString(),GhostRecords.LayoutKey(id));
            Assert.AreEqual("tb.pb.v2.solo."+id,RegattaRun.RecordKey(Mode.TimeTrial,id));
            Assert.AreEqual("tb.pb.v2.race."+id,RegattaRun.RecordKey(Mode.Cup,id));
        }

        [Test]
        public void FasterCupReplacesSprintOnlyOnTheNextStart()
        {
            var store=new MemoryRecords();
            Post(store,trial,true,true);
            Assert.IsNull(store.Load(Mode.Sprint,home));
            Post(store,sprint,true,true);
            CheckLine(store,sprint,Mode.Cup);
            var active=new RegattaRun(cup,store);
            Assert.IsFalse(active.DemoGhost);
            Post(store,sprint,false,false);
            var tour=new Tour();
            tour.Start(home.Id);
            active.Post(tour);
            Assert.IsTrue(active.Record);
            Assert.IsTrue(active.UpdatedGhost);
            Assert.AreEqual(3,store.Flushes);
            active.Post(tour);
            Assert.AreEqual(3,store.Flushes);
            Post(store,cup,false,false);
            Post(store,sprint,false,false);
            Assert.AreEqual(sprint.Me.Finish,active.Ghost.Finish);
            CheckLine(store,cup,Mode.Sprint);
            CheckLine(store,cup,Mode.Cup);
            var next=new RegattaRun(new Race(home,Mode.Sprint),store);
            Assert.AreEqual(cup.Me.Finish,next.Ghost.Finish);
            Assert.IsFalse(next.DemoGhost);
            CheckLine(store,trial,Mode.TimeTrial);
            Assert.AreEqual(cup.Me.Finish,store.Times["tb.pb.v2.race.0"]);
            Assert.AreEqual(trial.Me.Finish,store.Times["tb.pb.v2.solo.0"]);
        }

        [Test]
        public void EachCourseKeepsItsOwnCompleteTwoLapTrial()
        {
            var store=new MemoryRecords();
            Post(store,trial,true,true);
            Assert.IsNull(store.Load(Mode.TimeTrial,other.Track));
            Post(store,other,true,true);
            foreach(var race in new[]{trial,other})
            {
                var line=CheckLine(store,race,Mode.TimeTrial);
                float seam=race.Track.Length;
                Assert.AreEqual(race.Me.FirstLap,line.TimeAt(seam),.02f);
                Assert.Less(line.TimeAt(seam-1),line.TimeAt(seam));
                Assert.Less(line.TimeAt(seam),line.TimeAt(seam+1));
                Assert.IsTrue(line.Sample(line.TimeAt(seam+10),out var pose));
                Assert.AreEqual(seam+10,pose.x,.01f);
                Assert.AreEqual(race.Me.Finish,line.TimeAt(2*seam));
                Assert.AreEqual(race.Me.Finish,store.Times[RegattaRun.RecordKey(race.Mode,race.Track.Id)]);
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void SlowerManualFinishRepairsMissingOrCorruptLineWithoutChangingBest(bool corrupt)
        {
            var store=new MemoryRecords();
            float best=cup.Me.Finish-1;
            store.Times["tb.pb.v2.race.0"]=best;
            if(corrupt) store.Lines["tb.ghost.race.v1.0"]="damaged!";
            Assert.IsNull(store.Load(Mode.Sprint,home));
            Post(store,sprint,false,true);
            CheckLine(store,sprint,Mode.Cup);
            Assert.AreEqual(best,store.Times["tb.pb.v2.race.0"]);
            var run=new RegattaRun(cup,store);
            run.Post(new Tour());
            Assert.IsFalse(run.Record);
            Assert.IsTrue(run.UpdatedGhost);
            Post(store,sprint,false,false);
            CheckLine(store,cup,Mode.Sprint);
            Assert.AreEqual(best,store.Times["tb.pb.v2.race.0"]);
        }

        [Test]
        public void IncompleteAndAssistedAttemptsCannotSeedAnEmptyProfile()
        {
            var store=new MemoryRecords();
            Post(store,new Race(home,Mode.TimeTrial),false,false);
            var assisted=Sail(home,Mode.TimeTrial,assisted:true);
            Assert.IsNotNull(Replay.Unpack(assisted.Tape.Pack(),home.Length));
            Post(store,assisted,false,false);
            Assert.IsEmpty(store.Lines);
            Assert.IsEmpty(store.Times);
            Post(store,trial,true,true);
            CheckLine(store,trial,Mode.TimeTrial);
        }

        [Test]
        public void FractionalLastFrameInterpolatesBothWaysAndStopsAtFinish()
        {
            var tape=new Replay();
            foreach(float s in new[]{0f,8f,16f,22f,24f}) tape.Record(new Pilot(0,0){S=s});
            var line=Replay.Unpack(tape.Pack(),12);
            Assert.IsNotNull(line);
            Assert.IsFalse(line.BindFinish(.29f));
            Assert.IsFalse(line.BindFinish(.41f));
            Assert.IsTrue(line.BindFinish(.34f));
            Assert.AreEqual(0f,line.TimeAt(-1));
            Assert.AreEqual(.15f,line.TimeAt(12),.00001f);
            Assert.AreEqual(.32f,line.TimeAt(23),.00001f);
            Assert.IsTrue(line.Sample(.32f,out var point));
            Assert.AreEqual(23f,point.x,.0001f);
            Assert.AreEqual(.34f,line.TimeAt(24));
            Assert.AreEqual(.34f,line.TimeAt(25));
            Assert.IsFalse(line.Sample(.34f,out _));
        }
    }
}
