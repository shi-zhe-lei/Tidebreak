using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Tidebreak.Tests
{
    public class FlowChecks
    {
        Regatta app;

        [UnitySetUp]
        public IEnumerator BeginAtTheDock()
        {
            yield return SceneManager.LoadSceneAsync("Regatta");
            yield return null;
            app=GameObject.Find("TIDEBREAK").GetComponent<Regatta>();
            Assert.AreEqual(Page.Home,app.ScreenPage);
        }

        [UnityTest]
        public IEnumerator HangarKeepsTheSurfaceAnchoredAsTheLiveryChanges()
        {
            app.Act(Op.Hangar);
            yield return null;
            Assert.AreEqual(Page.Hangar,app.ScreenPage);
            Vector4 ocean=Shader.GetGlobalVector("_SurfaceTravel");
            float time=Shader.GetGlobalVector("_Motion").x;
            for(int i=0;i<6;i++)
            {
                app.Act(Op.Pick,i);
                yield return null;
                Assert.AreEqual(i,app.Options.Skin);
                Assert.AreEqual(1,Shader.GetGlobalVector("_Motion").z);
                Assert.AreEqual(ocean,Shader.GetGlobalVector("_SurfaceTravel"));
            }
            Assert.Greater(Shader.GetGlobalVector("_Motion").x,time);
            app.Act(Op.Back);
            yield return null;
            Assert.AreEqual(0,Shader.GetGlobalVector("_Motion").z);
            app.Act(Op.Start);
            yield return null;
            Assert.AreEqual(Vector4.zero,Shader.GetGlobalVector("_SurfaceTravel"));
        }

        [UnityTest]
        public IEnumerator ARealMouseEdgeStartsOneHeatAndEscapeFreezesIt()
        {
            // A batch editor has no focused Game view. Route this fixture's devices to the Player only.
            var settings=InputSystem.settings;
            var oldEditor=settings.editorInputBehaviorInPlayMode;
            var oldFocus=settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var mouse=InputSystem.AddDevice<Mouse>();
            var key=InputSystem.AddDevice<Keyboard>();
            try
            {
                bool tall=Screen.height>Screen.width;
                float scale=tall?Mathf.Min(Screen.width/700f,Screen.height/1_000f):Mathf.Min(Screen.width/1_260f,Screen.height/900f);
                var position=new Vector2(Screen.width*.237f,tall?370*scale:Screen.height*.398f-36*scale);
                Debug.Log($"TIDEBREAK_IO input={position} s={scale} size={Screen.width}x{Screen.height} focus={Application.isFocused} current={Mouse.current==mouse} mode={InputSystem.settings.updateMode}");
                InputSystem.QueueStateEvent(mouse,new MouseState{position=position,buttons=1});
                for(int i=0;i<3 && app.ScreenPage==Page.Home;i++)
                {
                    yield return null;
                    Debug.Log($"TIDEBREAK_IO frame={Time.frameCount} current={Mouse.current==mouse} down={mouse.leftButton.isPressed} edge={mouse.leftButton.wasPressedThisFrame} pos={mouse.position.ReadValue()} page={app.ScreenPage}");
                }
                Assert.AreEqual(Page.Race,app.ScreenPage);
                var session=app.Current;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=position});
                InputSystem.QueueStateEvent(key,new KeyboardState(Key.Escape));
                yield return null;
                Assert.AreEqual(Page.Pause,app.ScreenPage);
                float countdown=session.Countdown;
                InputSystem.QueueStateEvent(key,new KeyboardState());
                yield return null;yield return null;
                Assert.AreEqual(countdown,session.Countdown);
                InputSystem.QueueStateEvent(key,new KeyboardState(Key.Enter));
                yield return null;
                Assert.AreSame(session,app.Current);
                Assert.AreEqual(Page.Race,app.ScreenPage);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(key);
                settings.backgroundBehavior=oldFocus;
                settings.editorInputBehaviorInPlayMode=oldEditor;
            }
        }

        [UnityTest]
        public IEnumerator AllFourRenderingPresetsPreserveThePausedRaceAndReturnToTheCorrectMenu()
        {
            app.Act(Op.Start);app.Current.Countdown=0;
            app.Current.Advance(1,new Controls {Throttle=true});
            app.Act(Op.Pause);app.Act(Op.Settings);
            int before=app.Current.Race.Ticks;
            var old=app.Options.Quality;
            for(int i=0;i<4;i++)
            {
                app.Act(Op.Tune,1);
                yield return null;
                Assert.AreEqual((old+i+1)%4,app.Options.Quality);
                Assert.AreEqual(before,app.Current.Race.Ticks);
            }
            app.Act(Op.Back);
            Assert.AreEqual(Page.Pause,app.ScreenPage);
            app.Act(Op.Resume);
            app.Act(Op.Assist);
            yield return null;
            Assert.IsTrue(app.Current.Auto);
            app.Act(Op.Pause);app.Act(Op.Retry);
            Assert.IsFalse(app.Current.Auto);Assert.Greater(app.Current.Countdown,0);
            app.Act(Op.Home);
            yield return null;
            Assert.IsNull(app.Current);
        }

        [UnityTest]
        public IEnumerator AudioBusesAndAllViewsArePresentInTheBuiltScene()
        {
            app.Act(Op.Start);app.Current.Countdown=0;
            app.Current.Advance(3,new Controls{Throttle=true});
            yield return null;
            var start=app.Lens.transform.position;
            app.Act(Op.Camera);
            yield return null;
            Assert.Greater(Vector3.Distance(start,app.Lens.transform.position),5);
            app.Act(Op.Camera);
            yield return null;
            Assert.Greater(Vector3.Distance(start,app.Lens.transform.position),2);
            Assert.GreaterOrEqual(app.GetComponentsInChildren<AudioSource>().Length,6);
            for(int i=0;i<4;i++)
            {
                var track=Resources.Load<AudioClip>("Radio/Station"+i);
                Assert.IsNotNull(track);
                Assert.Greater(track.length,30);
            }
            app.Act(Op.Mute); Assert.IsTrue(app.Options.Muted);
        }

        [UnityTest]
        public IEnumerator FinishReplayCanPauseChangeAngleAndReturnWithoutReposting()
        {
            app.Act(Op.Start);app.Current.Countdown=0;app.Current.Auto=true;
            app.Current.Advance(300,default);
            yield return null;
            var run=app.Current;
            Assert.IsTrue(run.Posted);
            int ticks=run.Race.Ticks;
            app.Act(Op.Watch);app.Act(Op.Seek,3_415);
            yield return null;
            Assert.AreEqual(Page.Replay,app.ScreenPage);
            Assert.AreEqual(3.415f,run.Race.Recap.Clock,.001f);
            var eye=app.Lens.transform.position;
            app.Act(Op.Cut);yield return null;
            Assert.Greater(Vector3.Distance(eye,app.Lens.transform.position),5);
            Assert.AreEqual(3.415f,run.Race.Recap.Clock,.001f);
            app.Act(Op.Freeze);yield return null;
            Assert.Greater(run.Race.Recap.Clock,3.415f);
            app.Act(Op.Back);yield return null;
            Assert.AreEqual(Page.Finish,app.ScreenPage);
            Assert.AreSame(run,app.Current);
            Assert.AreEqual(ticks,run.Race.Ticks);
        }

        [UnityTest]
        public IEnumerator StoryCanBeCompletedWithoutAnAudioDeviceOrAnyTimingChallenge()
        {
            app.Act(Op.Story);
            for(int part=0;part<3;part++)
            {
                app.Act(Op.PlayStory);
                Assert.AreEqual(part,app.Track.Id);
                app.Current.Advance(260,new Controls{Throttle=true});
                yield return null;
                Assert.AreEqual(Page.Finish,app.ScreenPage);
                Assert.IsFalse(app.Current.Story.Heard);
                if(part<2) app.Act(Op.Next);
            }
            app.Act(Op.LeaveBlank);yield return null;
            Assert.AreEqual("",app.Options.Reply);Assert.IsTrue(app.Options.StoryDone);
            app.Act(Op.Home);yield return null;
            Assert.AreEqual(app.Options.Course,app.Track.Id);
        }
    }
}
