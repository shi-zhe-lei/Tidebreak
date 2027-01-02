using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak
{
    /// <summary>Independent music, air, spray, motor and signal sources. No microphone or streaming service.</summary>
    internal sealed class Radio
    {
        readonly Preferences prefs;
        readonly GameObject rack;
        readonly Dictionary<string,AudioClip> clips=new();
        readonly AudioSource wind,motor,water,bells;
        readonly AudioSource[] music=new AudioSource[2];
        int song=-1,side;
        bool active=Application.platform!=RuntimePlatform.WebGLPlayer;
        public void Activate()=>active=true;
        readonly List<(AudioSource channel,AudioClip clip)> awaiting=new(5);
        float duck;

        public Radio(Transform owner,Preferences options)
        {
            prefs=options;
            rack=new GameObject("Island radio");
            rack.transform.SetParent(owner,false);
            bells=Channel();wind=Channel("Coast");motor=Channel("Engine");water=Channel("Wash");
            foreach(var name in new[]{"Click","Tick","Start","Gate","Impact","Perfect","Boost","Jump","Splash","Finish","Cup","Clue0","Clue1","Clue2"})
                Clip(name);
            music[0]=Channel();music[1]=Channel();
        }

        AudioClip Clip(string name)
        {
            if(!clips.TryGetValue(name,out var clip))
            {
                clips[name]=clip=Resources.Load<AudioClip>("Radio/"+name);
#if !UNITY_WEBGL || UNITY_EDITOR
                if(clip.loadState==AudioDataLoadState.Unloaded) clip.LoadAudioData();
#endif
            }
            return clip;
        }

        AudioSource Channel(string loop=null)
        {
            var a=rack.AddComponent<AudioSource>();
            a.playOnAwake=false;a.spatialBlend=0;a.volume=0;a.dopplerLevel=0;
            if(loop!=null) { a.loop=true;awaiting.Add((a,Clip(loop))); }
            return a;
        }

        // Web Audio decodes asynchronously. Assigning a clip earlier can read a zero duration.
        void StartLoadedLoops()
        {
            for(int i=awaiting.Count-1;i>=0;i--)
            {
                var (channel,clip)=awaiting[i];
                if(clip.loadState==AudioDataLoadState.Failed)
                {
                    Debug.LogWarning("Audio decode failed: "+clip.name);
                    awaiting.RemoveAt(i);
                    continue;
                }
                if(clip.loadState!=AudioDataLoadState.Loaded) continue;
                channel.clip=clip;
                channel.Play();
                awaiting.RemoveAt(i);
            }
        }

        void Hit(string name,float gain)
        {
            if(!active || prefs.Muted || prefs.Fx==0) return;
            var sample=Clip(name);
            if(sample.loadState==AudioDataLoadState.Loaded) bells.PlayOneShot(sample,gain);
        }

        public void Click()=>Hit("Click",.24f);
        public void Tick(int remaining)=>Hit(remaining==0?"Start":"Tick",.4f);
        public void Stamp()=>Hit("Perfect",.15f);
        public void Cup()=>Hit("Cup",.62f);
        public void Clue(int part) { duck=2.5f; Hit("Clue"+part,.86f); }

        public void Feedback(Signal kind,float strength=1)
        {
            if(duck>0 && kind!=Signal.Finish) return;
            switch(kind)
            {
                case Signal.Rail: case Signal.Impact: case Signal.Contact:
                    Hit("Impact",.12f+.56f*Mathf.Clamp01(strength));break;
                case Signal.Jump: case Signal.Ramp: Hit("Jump",.43f); break;
                case Signal.Boost: Hit("Boost",.4f); break;
                case Signal.Splash: Hit("Splash",.48f); break;
                case Signal.Gate: case Signal.Vault: case Signal.Skim: case Signal.LastLap: Hit("Gate",.34f);break;
                case Signal.Perfect: case Signal.Air: case Signal.Linked: Hit("Perfect",.39f);break;
                case Signal.Finish: Hit("Finish",.56f);break;
            }
        }

        /// <summary>Crossfade stations and quiet the engine before the listening passage.</summary>
        public void Mix(float dt, RegattaRun game, bool live,bool quiet,Pilot replay=null)
        {
            duck=Max(0,duck-dt);
            var pilot=replay??game?.Race.Me;
            int desired=game==null?0:game.Race.Track.Id+1;
            if(desired!=song)
            {
                side=1-side; song=desired;
                var a=music[side];
                a.Stop();a.volume=0;a.loop=true;a.clip=null;
                for(int i=awaiting.Count-1;i>=0;i--)
                    if(awaiting[i].channel==music[0] || awaiting[i].channel==music[1]) awaiting.RemoveAt(i);
                awaiting.Add((a,Clip("Station"+song)));
            }
            if(!active) return;
            StartLoadedLoops();
            float mix=prefs.Muted?0:prefs.Fx*.1f;
            bells.volume=mix;
            bool near=game?.Story!=null && (game.Story.Remaining>0 ||
                (!game.Story.Heard && pilot.S>=game.Story.Start-66 && pilot.S<game.Story.End));
            bool listening=duck>0 || quiet || near;
            float fx=mix*(listening?.17f:1);
            float speed=live?Clamp01(pilot.V/98):0;
            float gain=prefs.Muted||quiet?0:prefs.Music*.1f*(listening?.06f:live?.6f:game==null?.51f:.34f);
            for(int i=0;i<2;i++)
            {
                var a=music[i];
                a.volume=MoveTowards(a.volume,i==side?gain:0,dt*(listening?1.7f:.71f));
                if(i!=side && a.volume==0 && a.clip!=null) { a.Stop(); a.clip=null; }
            }
            float k=1-Exp(-dt*9);
            void Fade(AudioSource source,float amount)=>source.volume=Lerp(source.volume,amount,k);
            Fade(wind,mix*(live?.092f:.20f));
            Fade(water,fx*speed*(live && pilot.H>.4f?.067f:.31f));
            Fade(motor,fx*(live?.037f+speed*.132f:0));
            float revs=.76f+speed*1.36f+(live && pilot.Boost?.23f:0);
            if(motor.clip!=null) motor.pitch=Lerp(motor.pitch,revs,k);
            if(water.clip!=null) water.pitch=.72f+speed*.67f;
        }
    }
}
