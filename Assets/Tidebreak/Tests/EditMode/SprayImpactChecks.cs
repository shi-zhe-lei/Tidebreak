using NUnit.Framework;
using UnityEngine;
using Tidebreak.Net;

namespace Tidebreak.Tests
{
    public class SprayImpactChecks
    {
        [Test]
        public void HullContactKeepsSoundAndFlashWithoutReplacingTheLapPrompt()
        {
            var game=new RegattaRun(new Race(new Course(0),Mode.Versus),false);
            int contacts=0;
            game.Event=kind=>{if(kind==Signal.Contact) contacts++;};
            game.Race.Events.Enqueue(new RaceEvent(Signal.Contact,.78f));
            game.Capture(0);
            Assert.AreEqual(1,contacts);
            Assert.AreEqual(.78f,game.Impact);
            Assert.Zero(game.Notice);
            game.Race.Events.Enqueue(new RaceEvent(Signal.LastLap,42));
            game.Race.Events.Enqueue(new RaceEvent(Signal.Contact,.63f));
            game.Capture(0);
            Assert.AreEqual(2,contacts);
            Assert.AreEqual(.63f,game.Impact);
            Assert.AreEqual(Signal.LastLap,game.Cue);
            Assert.AreEqual(42,game.SignalValue);
            Assert.AreEqual(2.5f,game.Notice);
        }

        [TestCase(false,true)]
        [TestCase(true,false)]
        public void SmokeAndImpactSprayHaveGeometryWhenOrdinarySprayIsOff(bool reduced,bool local)
        {
            var root=new GameObject("Impact wake");
            var lens=root.AddComponent<Camera>();
            lens.enabled=false;
            lens.transform.position=new Vector3(0,4,-12);
            var hull=new GameObject("Hull").transform;
            var wake=new Wake(root.transform,lens);
            try
            {
                var prefs=new Preferences{Quality=0,LessMotion=reduced};
                foreach(var effect in new[]{Effect.Wear,Effect.Smoke,Effect.Droplets,Effect.Mist,Effect.Wake,
                    Effect.SprayCurtain,Effect.WaterInteraction,Effect.GpuSpray})
                    prefs.GraphicsLevels[(int)effect]=1;
                wake.Configure(prefs);
                var pilot=new Pilot(0,0){V=48,Strike=-.88f};
                var mesh=root.GetComponentInChildren<MeshFilter>().sharedMesh;
                void Draw(int tick)
                {
                    pilot.StrikeAge=tick/48f;
                    hull.position=new Vector3(0,.64f,tick);
                    wake.Begin(pilot.StrikeAge,0);
                    wake.Ship(hull,48,0,0,0,local,false,pilot:pilot);
                    wake.End();
                }
                for(int i=0;i<=6;i++) Draw(i);
                var uv=mesh.uv;
                var tint=mesh.colors32;
                bool spray=false,smoke=false;
                for(int i=0;i<uv.Length;i++)
                {
                    if(tint[i].a==0) continue;
                    spray|=uv[i].x>=6 && uv[i].x<=7;
                    smoke|=uv[i].x>=12;
                }
                Assert.IsTrue(spray,"Missing contact spray");
                Assert.IsTrue(smoke,"Missing detached smoke");
                Draw(136);
                foreach(var v in mesh.uv) Assert.That(v.x,Is.InRange(2f,3f),"Only the jet remains");
            }
            finally
            {
                wake.Dispose();
                Object.DestroyImmediate(hull.gameObject);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ReplayRestoresSmokeAndSeekingBeforeContactClearsIt()
        {
            var race=new Race(new Course(0),Mode.Versus);
            var hit=new Pilot(0,0){Strike=-.81f,StrikeAge=.28f};
            race.Receive(new[]{hit,new Pilot(1,1)},3*Race.Frequency,0,false);
            race.Receive(new[]{new Pilot(0,0){Finish=6},new Pilot(1,1)},6*Race.Frequency,0,true);
            Assert.IsTrue(race.Recap.Ready);
            race.Recap.Seek(3);
            Assert.AreEqual(hit.Strike,race.Recap.Me.Strike);
            Assert.AreEqual(hit.SmokeLoad,race.Recap.Me.SmokeLoad);
            race.Recap.Seek(0);
            Assert.Zero(race.Recap.Me.SmokeLoad);
        }

        [Test]
        public void RailSeverityUsesNormalSpeedAndDoesNotPumpEnergy()
        {
            Pilot Rail(float lateral)
            {
                var race=new Race(new Course(0),Mode.TimeTrial);
                var p=race.Me;
                p.V=73;p.X=race.Track.Width-1.225f;p.Side=lateral;
                race.Tick(new Controls {Steer=1,Throttle=true});
                return p;
            }
            var skim=Rail(4);var hit=Rail(25);
            Assert.Less(hit.V,skim.V);
            Assert.Less(hit.Side,skim.Side);
            Assert.Less(skim.Side,0);
            Assert.Greater(hit.Strike,.7f);
            Assert.Greater(hit.SmokeLoad,.8f);
            Assert.AreEqual(0,skim.SmokeLoad);
            Assert.Less(hit.Energy,skim.Energy);
        }

        [TestCase(Mode.Versus,0,true)]
        [TestCase(Mode.Versus,3,false)]
        [TestCase(Mode.Relay,0,false)]
        public void HullContactsUseClosingSpeedAndRespectHeightAndCrew(Mode mode,float height,bool hit)
        {
            var race=new Race(new Course(0),mode);
            var a=race.Me;var b=race.Pilots[1];
            a.S=b.S=40;a.X=-2;b.X=2;a.Side=16;b.Side=-16;
            a.V=b.V=55;b.H=height;
            race.Tick(crew:new Controls[2]);
            Assert.AreEqual(hit,a.Strike>0 && b.Strike<0);
            Assert.AreEqual(hit,a.Side<0 && b.Side>0);
            Assert.AreEqual(0,a.Bumps);
            Assert.AreEqual(0,b.Bumps);
        }

        [Test]
        public void ImpactSideAndAgeSurviveWatchAndSmokeExpiresIndependently()
        {
            var race=new Race(new Course(0),Mode.TimeTrial);
            var p=race.Me;
            p.Strike=-.84f;p.StrikeAge=.39f;
            var snap=WatchSnapshot.Capture(new RegattaRun(race,false),0,1,false);
            var other=new Pilot(0,0);
            snap.boats[0].Apply(other);
            Assert.AreEqual(p.Strike,other.Strike);
            Assert.AreEqual(p.SmokeLoad,other.SmokeLoad);
            Assert.Greater(p.SmokeLoad,0);
            for(int i=0;i<3*Race.Frequency;i++) race.Tick();
            Assert.AreEqual(0,p.SmokeLoad);
        }
    }
}
