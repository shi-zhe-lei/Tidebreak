using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class TeamRaceChecks
    {
        readonly Course track=new Course(0);

        [Test]
        public void MissingSeatsNeverJoinDifferentPairs()
        {
            Assert.Throws<System.ArgumentException>(()=>new Race(track,Mode.Relay,humans:3));
            Assert.Throws<System.ArgumentException>(()=>new Race(track,Mode.Relay,grid:new SeatGrid(0b100111,0)));
            var race=new Race(track,Mode.Relay,local:2,grid:new SeatGrid(0b110011,0b100010));
            Assert.AreEqual(4,race.Pilots.Length);
            Assert.AreEqual(2,race.TeamCount);
            Assert.AreEqual(4,race.Grid.Slot(race.LocalId));
            Assert.AreEqual(1,race.TeamOf(2));
            Assert.AreEqual(3,race.MateOf(2));
            Assert.IsTrue(race.IsAlly(3));
            for(int i=0;i<3;i++) Assert.IsFalse(race.IsAlly(i));
            var duel=new Race(track,Mode.Versus);
            Assert.AreEqual(-1,duel.MateOf(0));
            Assert.IsFalse(duel.IsAlly(1));
            Assert.AreEqual(0,duel.TeamCount);
        }

        static void AtGate(Race race,int id,float gap=.25f,int lap=1)
        {
            var boat=race.Pilots[id];
            var gate=race.Track.Lines[0];
            boat.Lap=lap;
            boat.Next=(lap-1)*race.Track.Lines.Length;
            boat.S=(lap-1)*race.Track.Length+gate.S-gap;
            boat.X=gate.X;
            boat.V=70;
            boat.Side=boat.Steer=0;
        }

        [Test]
        public void EachPairAndLapHasItsOwnWindowAndRewardsOnlyItsMembers()
        {
            var race=new Race(track,Mode.Relay,humans:6,local:3);
            var crew=new Controls[6];
            AtGate(race,0);
            AtGate(race,3);
            race.Tick(crew:crew);
            CollectionAssert.AreEqual(new[]{0,0,0},race.TeamLinks);
            Assert.Greater(race.Pilots[1].Energy,49);
            Assert.Less(race.Pilots[4].Energy,41);
            AtGate(race,2);
            race.Tick(crew:crew);
            CollectionAssert.AreEqual(new[]{0,1,0},race.TeamLinks);
            Assert.AreEqual(1,race.Links);
            Assert.AreEqual(500,race.Me.Score);
            Assert.AreEqual(500,race.Pilots[2].Score);
            Assert.AreEqual(200,race.Pilots[0].Score);
            Assert.AreEqual(0,race.Pilots[4].Score);
            Assert.AreEqual(Signal.Linked,race.Me.LastEvent);
            AtGate(race,1);
            AtGate(race,2);
            AtGate(race,3);
            AtGate(race,4);
            AtGate(race,5);
            race.Tick(crew:crew);
            CollectionAssert.AreEqual(new[]{1,1,1},race.TeamLinks);
            AtGate(race,2,lap:2);
            AtGate(race,3,lap:2);
            race.Tick(crew:crew);
            CollectionAssert.AreEqual(new[]{1,2,1},race.TeamLinks);
            Assert.AreEqual(2,race.Links);
        }

        // Both crossings occur 480 ticks apart. The order within their respective ticks decides the result.
        [TestCase(.05f,.45f,0)] [TestCase(.45f,.05f,1)] [TestCase(.25f,.25f,1)]
        public void FourSecondsIsInclusiveAtTheActualCrossing(float first,float second,int links)
        {
            var race=new Race(track,Mode.Relay);
            var crew=new Controls[2];
            AtGate(race,0,first);
            race.Tick(crew:crew);
            while(race.Ticks<4*Race.Frequency)
            {
                race.Pilots[1].S=0;
                race.Tick(crew:crew);
            }
            AtGate(race,1,second);
            race.Tick(crew:crew);
            Assert.AreEqual(1,race.Pilots[1].Gates);
            Assert.AreEqual(links,race.Links);
        }

        [Test]
        public void QualifiedPairsRaceTheClockAndOtherPairsRaceForLinks()
        {
            var race=new Race(track,Mode.Relay,humans:6);
            int target=race.LinkTarget;
            void Pair(int team,int links,float a,float b)
            {
                race.TeamLinks[team]=links;
                race.Pilots[team*2].Finish=a;
                race.Pilots[team*2+1].Finish=b;
            }
            Pair(0,target,84,80);
            Pair(1,target+4,72,87);
            Pair(2,target-1,65,70);
            Assert.AreEqual(84f,race.TeamTime(0));
            for(int i=0;i<3;i++) Assert.AreEqual(i+1,race.TeamPlace(i));
            Pair(1,target+4,72,0);
            Assert.AreEqual(0f,race.TeamTime(1));
            Assert.AreEqual(1,race.TeamPlace(0));
            Pair(1,target-2,58,60);
            Assert.AreEqual(2,race.TeamPlace(2));
            Pair(1,target-1,58,60);
            Assert.AreEqual(2,race.TeamPlace(1));
            Pair(2,target-1,51,60);
            Assert.AreEqual(2,race.TeamPlace(1));
            Assert.AreEqual(3,race.TeamPlace(2));
        }

        [Test]
        public void GuestsReadTheirOwnTeamsLinksAndDoNotAliasTheSnapshot()
        {
            var guest=new Race(track,Mode.Relay,humans:4,local:2);
            var boats=new Race(track,Mode.Relay,humans:4).Pilots;
            int[] links={3,7};
            guest.Receive(boats,100,3,false,links);
            links[1]=0;
            Assert.AreEqual(7,guest.Links);
            guest.Receive(boats,99,2,false,new[]{2,4});
            guest.Receive(boats,101,0,true,new[]{0});
            Assert.AreEqual(100,guest.Ticks);
            Assert.AreEqual(7,guest.Links);
            Assert.IsFalse(guest.Finished);
            var pair=new Race(track,Mode.Relay,local:1);
            pair.Receive(pair.Pilots,123,4,false);
            Assert.AreEqual(4,pair.Links);
        }

        [Test]
        public void BotPlansIgnoreTheirInputSlotAndFollowTheirOwnPartner()
        {
            var race=new Race(track,Mode.Relay,grid:new SeatGrid(15,10));
            var crew=new Controls[4];
            crew[1]=new Controls {Steer=1,Boost=true,Jump=true};
            crew[2]=new Controls {Steer=-1,Brake=true};
            race.Pilots[1].S=100;
            race.Pilots[1].V=40;
            race.Pilots[2].S=100;
            race.Tick(crew:crew);
            Assert.IsFalse(race.Pilots[1].Plan.Boost);
            Assert.IsFalse(race.Pilots[1].Plan.Throttle);
            Assert.IsFalse(race.Pilots[1].Plan.Jump);
            Assert.IsTrue(race.Pilots[3].Plan.Boost);
            Assert.AreEqual(crew[2].Steer,race.Pilots[2].Plan.Steer);
            Assert.IsTrue(race.Pilots[2].Plan.Brake);
            race.Me.S=145;
            race.Tick(crew:crew);
            Assert.IsTrue(race.Pilots[1].Plan.Boost);
            Assert.IsTrue(race.Pilots[1].Plan.Throttle);
        }

        [TestCase(0,0)] [TestCase(5,2)]
        public void MixedAndBotPairsCanFinishAndSynchronise(int id,int difficulty)
        {
            var race=new Race(new Course(id),Mode.Relay,difficulty:difficulty,grid:new SeatGrid(63,62));
            var crew=new Controls[6];
            while(!race.Finished && race.Ticks<600*Race.Frequency)
            {
                crew[0]=race.Guide(race.Me,true);
                crew[0].Boost=false;
                race.Tick(crew:crew);
            }
            Assert.IsTrue(race.Finished);
            for(int team=0;team<race.TeamCount;team++)
            {
                Assert.Greater(race.TeamTime(team),0);
                Assert.GreaterOrEqual(race.TeamLinks[team],race.LinkTarget);
                Assert.LessOrEqual(race.TeamLinks[team],Mathf.Min(race.Pilots[2*team].Gates,race.Pilots[2*team+1].Gates));
            }
        }

        [Test]
        public void DifficultyChangesOnlyTheBotCruiseSpeed()
        {
            Race Drive(int level)
            {
                var race=new Race(track,Mode.Versus,difficulty:level,grid:new SeatGrid(3,2));
                var crew=new[]{new Controls {Throttle=true},new Controls {Brake=true}};
                race.Me.S=60;
                race.Pilots[1].V=40;
                race.Tick(crew:crew);
                return race;
            }
            var easy=Drive(0);
            var hard=Drive(2);
            Assert.Greater(hard.Pilots[1].V,easy.Pilots[1].V);
            Assert.AreEqual(easy.Me.V,hard.Me.V);
            Assert.AreEqual(easy.Me.S,hard.Me.S);
        }
    }
}
