#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace Tidebreak
{
    public sealed partial class Regatta
    {
        /// <summary>Keep the course clock and optics constant as the shipyard comes into range.</summary>
        IEnumerator ShadowViews()
        {
            hold=true;AudioListener.pause=true;
            prefs.Hint=false;prefs.Stats=0;prefs.Quality=4;
            prefs.ChangeEffect((int)Effect.Count);
            void Set(Effect effect,int value)=>prefs.GraphicsLevels[(int)effect]=value+1;
            world.Ocean.SetQuality(4);
            Launch(Mode.Sprint,3);
            yield return null;
            yield return new WaitForEndOfFrame();
            deck.Begin(Vector2.zero,false);deck.End();
            float bridge=run.Race.Track.Spec.Bridges[0]*run.Race.Track.Length;
            void View(string tag,float s,float h,float yaw,float pitch,float field=60)
            {
                world.Photograph(s,h,yaw,pitch,field);
                Capture(tag);
            }
            void Dock(string suffix)
            {
                View("east"+suffix,24,12,1,6);
                View("basin"+suffix,40,78,3,20,56);
                View("loading"+suffix,298,29,16,10);
                View("yard"+suffix,2_284,36,18,12);
                View("bridge"+suffix,bridge-113,9,0,4);
                View("tanks"+suffix,4_365,61,-38,11);
                View("stacks"+suffix,6_082,52,27,10);
                View("wide"+suffix,5,167,5,21,54);
            }
            Dock("");
            foreach(int gap in new[]{608,410,400,390,285,181,145,131,96,95,86,84,79,26,24,8,-11})
                View("span-"+gap,bridge-gap,5,0,1);
            Set(Effect.Shadows,0);
            world.Ocean.SetQuality(4);
            Dock("-off");
            prefs.ChangeEffect((int)Effect.Count);
            world.Ocean.SetQuality(4);
            var atlas=world.Ocean.StaticShadows;
            var plan=ShadowPlan.Resolve(prefs);
            void Require(bool condition,string message)
            {
                if(!condition) throw new InvalidOperationException("Shadow check failed: "+message);
            }
            if(plan.Supported && plan.Cache)
            {
                View("anchored",40,78,3,20,56);
                int frozen=atlas.Updates;
                Require(atlas.Size==plan.Size && frozen>0,"atlas was not populated");
                View("anchored-again",40,78,3,20,56);
                Require(atlas.Updates==frozen,"stationary tiles rebuilt");
                // Fly through the old and new boundaries in five-metre steps, then follow the bends.
                // Playback is independent of the machine's simulation and screenshot speed.
                int frames=0,tiles=atlas.TilesDrawn;
                for(int i=0;i<240;i++)
                {
                    float position=i<150?bridge-620+i*5:2_240+(i-150)*5;
                    world.Photograph(position,5,0,1,60);
                    Render();frames++;
                    if(i%12==11)
                    {
                        yield return null;yield return new WaitForEndOfFrame();
                        deck.Begin(Vector2.zero,false);deck.End();
                    }
                }
                int touched=atlas.TilesDrawn-tiles;
                Require(touched>0 && touched<frames*4,"tile reuse during camera motion");
                Debug.Log($"TIDEBREAK_SHADOW moving={frames} refreshed={touched}");
                View("return",40,78,3,20,56);
                Set(Effect.Range,0);world.Ocean.SetQuality(4);
                View("static-only",40,78,3,20,56);
                View("static-bridge",bridge-113,9,0,4);
                Set(Effect.ShadowCache,0);world.Ocean.SetQuality(4);
                View("single-only",40,78,3,20,56);
                Set(Effect.ShadowCache,1);Set(Effect.Range,9);world.Ocean.SetQuality(4);
                View("mirror-east",24,12,1,6);
                Set(Effect.MirrorShadows,0);world.Ocean.SetQuality(4);
                View("no-mirror-shade",298,29,16,10);
                View("no-mirror-east",24,12,1,6);
                View("far-wide",5,167,5,21,54);
                Set(Effect.FarShadows,0);world.Ocean.SetQuality(4);
                View("near-only",40,78,3,20,56);
                View("near-only-wide",5,167,5,21,54);
                Require(atlas.Size==0,"inactive atlas retained");
                // A valid allocation alone cannot detect an inverted tile row or a stale binding.
                int far=ChangedPixels("far-wide","near-only-wide");
                int mirror=ChangedPixels("mirror-east","no-mirror-east");
                int still=ChangedPixels("anchored","anchored-again");
                Debug.Log($"TIDEBREAK_SHADOW changedFar={far} changedMirror={mirror} stationary={still}");
                if(Application.platform==RuntimePlatform.WindowsPlayer)
                {
                    Require(far>surface.width && mirror>surface.width/10,"invisible static shadow path");
                    Require(still<surface.width,"unstable fixed view");
                }
                Set(Effect.MirrorShadows,1);world.Ocean.SetQuality(4);
                View("mirror-only",298,29,16,10);
                Require(atlas.Size>0,"mirror-only path inactive");
                Set(Effect.FarShadows,1);Set(Effect.ShadowCache,0);
                world.Ocean.SetQuality(4);
                View("rebuilt",40,78,3,20,56);
                int updates=atlas.Updates;
                View("rebuilt-again",40,78,3,20,56);
                Require(atlas.Updates==updates+1 && atlas.Size<=1_024,"uncached path not redrawn");
                Set(Effect.ShadowCache,1);Set(Effect.ShadowBlend,0);
                Set(Effect.Range,10);world.Ocean.SetQuality(4);
                View("manual-600",bridge-399,9,0,4);
                Set(Effect.Shadows,0);world.Ocean.SetQuality(4);
                Require(atlas.Size==0,"shadows off must release map");
                Debug.Log($"TIDEBREAK_SHADOW size={plan.Size} far={plan.Far} live={plan.Range} tiles={atlas.TilesDrawn} updates={atlas.Updates}");
            }
            prefs.ChangeEffect((int)Effect.Count);
            for(int tier=0;tier<Preferences.Presets;tier++)
            {
                prefs.Quality=tier;world.Ocean.SetQuality(tier);
                View("preset-"+tier,40,78,3,20,56);
                var active=ShadowPlan.Resolve(prefs);
                Debug.Log($"TIDEBREAK_SHADOW preset={tier} map={active.Map} live={active.Range} cascades={active.Cascades} static={atlas.Size}");
            }
            for(int id=0;id<6;id++)
            {
                Launch(Mode.Sprint,id);
                yield return null;yield return new WaitForEndOfFrame();
                deck.Begin(Vector2.zero,false);deck.End();
                View("venue-"+id,49,20,0,7);
                View("venue-long-"+id,155,72,10,19);
                Seek(5.2f);yield return Shot("pilots-"+id);
            }
            Debug.Log("TIDEBREAK_SHADOW Complete");
        }

        /// <summary>Compare decoded captures, allowing two levels of post-process dithering.</summary>
        int ChangedPixels(string left,string right)
        {
            var frame=new Texture2D(2,2,TextureFormat.RGBA32,false);
            Color32[] Load(string name)
            {
                string path=System.IO.Path.Combine(captureRoot,name+".png");
                if(!frame.LoadImage(System.IO.File.ReadAllBytes(path))) throw new InvalidOperationException(name);
                return frame.GetPixels32();
            }
            try
            {
                var a=Load(left);var b=Load(right);
                int changed=0;
                for(int i=0;i<a.Length;i++)
                    if(Math.Abs(a[i].r-b[i].r)>2 || Math.Abs(a[i].g-b[i].g)>2 || Math.Abs(a[i].b-b[i].b)>2)
                        changed++;
                return changed;
            }
            finally { Destroy(frame); }
        }
    }
}
#endif
