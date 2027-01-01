#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Tidebreak
{
    public sealed partial class Regatta
    {
        /// <summary>Inspect both model levels, all skins and the cockpit, wing and stern cameras.</summary>
        IEnumerator InspectCraft()
        {
            hold=true;
            AudioListener.pause=true;
            prefs.Hint=false;prefs.Stats=0;prefs.Quality=3;
            world.Ocean.SetQuality(prefs.Quality);
            yield return Shot("home");
            Act(Op.Atlas); yield return Shot("atlas");
            prefs.Language=1;yield return Shot("atlas-en");prefs.Language=0;Act(Op.Back);
            Act(Op.Hangar);
            for(int i=0;i<6;i++)
            {
                Act(Op.Pick,i);
                yield return Shot("paint-"+i);
            }
            Act(Op.Pick,0);
            for(int i=1;i<4;i++)
            {
                Act(Op.Inspect,i);
                yield return Shot("detail-"+i);
                world.Attract(0,true,32,true,i);
                yield return Shot("detail-"+i+"-turn");
            }
            Act(Op.Inspect,0);
            yield return null;
            for(int i=0;i<8;i++)
            {
                world.Attract(0,true,-45,true);
                yield return Shot("angle-"+i);
            }
            Act(Op.Back);Act(Op.Start);yield return Shot("grid");
            Seek(3.4f);yield return Shot("run");
            Act(Op.Camera);yield return Shot("nose");
            Act(Op.Camera);Seek(7.2f);yield return Shot("wide");
            Act(Op.Camera);yield return Shot("cockpit");
            Seek(12.1f);yield return Shot("turn");
            Seek(15.1f);yield return Shot("pass");
            Act(Op.Camera);yield return Shot("chase");
            Debug.Log("TIDEBREAK_CRAFT Complete");
        }

        /// <summary>Check each new coast from the grid, at the key sights and at full race distance.</summary>
        IEnumerator LongViews()
        {
            hold=true;
            AudioListener.pause=true;
            prefs.Stats=0;prefs.Hint=false;
            prefs.Quality=3; world.Ocean.SetQuality(prefs.Quality);
            Act(Op.Atlas); yield return Shot("atlas");
            prefs.Language=1;yield return Shot("atlas-en");prefs.Language=0;
            Act(Op.Back);
            int[][] marks={
                new[]{28,146,246,378,510,746,954,1_214,1_530,1_670,1_736,2_023,2_350,2_555,2_701,2_948,3_091,3_157},
                new[]{18,220,498,782,1_175,1_296,1_640,2_116,2_193,2_269,2_385,2_587,2_675,2_822,3_178,3_718,4_015,4_145,4_212,4_330,4_970,5_258},
                new[]{33,103,402,445,757,1_082,1_278,1_680,2_183,2_430,2_522,2_601,2_650,2_728,2_878,3_020,3_257,3_601,4_115,4_328,4_609,5_150,5_358,5_677,5_987},
                new[]{35,134,353,726,1_493,2_378,3_429,4_271,5_655,6_218},
                new[]{47,285,394,681,991,1_128,1_500,1_803,2_400,2_845,3_490,4_325,4_620,5_075,5_812,6_960,7_296,8_322},
                new[]{54,401,915,1_206,1_584,2_854,3_803,4_602,5_121,6_357,7_120,8_216,9_945,10_401}
            };
            string selection=Option("-tidevista");
            bool classic=selection=="classic";
            int end=classic?CourseSpec.CupSize:CourseSpec.Count;
            int start=selection=="all"?0:classic?1:CourseSpec.CupSize;
            for(int id=start;id<end;id++)
            {
                Act(Op.SelectCourse,id);
                yield return Shot($"home-{id}");
                Act(Op.Hangar); yield return Shot($"paint-{id}"); Act(Op.Back);
                Act(Op.Start);
                yield return Shot($"grid-{id}");
                run.Countdown=0;
                foreach(int mark in marks[id])
                {
                    while(run.Race.Me.S<mark && !run.Race.Finished)
                        run.Advance(Race.Step,run.Race.Guide(run.Race.Me,true));
                    Debug.Log($"TIDEBREAK_VISTA id={id} s={mark} t={run.Race.Time:F2}");
                    yield return Shot($"coast-{id}-{mark}");
                }
                Seek(500);
                if(!run.Race.Finished || run.Race.Me.Bumps!=0) throw new InvalidOperationException($"Race check failed on course {id} at {run.Race.Me.S:F0} m, bumps={run.Race.Me.Bumps}.");
                yield return Shot($"finish-{id}");
                Act(Op.Watch); Act(Op.Seek,2_300); yield return Shot($"recap-{id}");
                Act(Op.Home);
            }
            Debug.Log("TIDEBREAK_VISTA Complete");
        }

        /// <summary>Rebuild the menu postcard atlas from the six in-engine coasts at 2:1 without a HUD.</summary>
        IEnumerator MakeCards()
        {
            hold=true; AudioListener.pause=true;
            prefs.Quality=3;world.Ocean.SetQuality(prefs.Quality);
            var sheet=new Texture2D(1_024,768,TextureFormat.RGB24,false);
            var small=RenderTexture.GetTemporary(512,256,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var camera=new (float s,float y,float yaw,float pitch,float fov)[]{
                (23,10,36,-1,43),(4_209,4,1,-10,64),(49,7,32,-4,51),
                (46,15,-11,-3,48),(11,14,1,-2,54),(61,8,21,-2,59)
            };

            // Optional close views are separate files. They never replace a chart tile.
            bool inspect=Option("-tidecards")=="survey";
            var details=new (float s,float y,float yaw,float pitch,float fov)[,]{
                {(238,9,17,4,51),(60,6,50,-5,49),(207,7,-26,1,41),(247,6,-43,2,46)},
                {(20,9,29,-6,53),(2_189,6,-17,-7,59),(4_195,6,0,-6,57),(1_769,14,-35,-2,52)},
                {(31,6,-34,0,47),(2_608,5,1,-5,64),(2_716,4,0,-12,64),(5_799,6,-27,-7,54)},
                {(57,12,5,-2,57),(106,7,-34,-10,58),(310,10,31,0,46),(339,11,-46,1,46)},
                {(22,8,-21,-5,50),(71,8,-48,-4,50),(69,9,27,-6,62),(2_434,7,40,-1,48)},
                {(11,9,-18,-4,58),(63,6,27,-4,53),(89,9,31,-7,58),(1_471,6,0,-1,59)}
            };

            for(int id=0;id<camera.Length;id++)
            {
                Launch(Mode.TimeTrial,id);
                yield return null; yield return new WaitForEndOfFrame();
                var view=camera[id];
                world.Photograph(view.s,view.y,view.yaw,view.pitch,view.fov);
                // Clearing the HUD batch also suppresses the native-resolution overlay pass.
                deck.Begin(Vector2.zero,false);
                deck.End();
                Capture("card-"+id);
                var previous=RenderTexture.active;
                bool old=GL.sRGBWrite;
                GL.sRGBWrite=true;
                Graphics.Blit(surface,small);
                GL.sRGBWrite=old;
                RenderTexture.active=small;
                sheet.ReadPixels(new Rect(0,0,512,256),id%2*512,(2-id/2)*256,false);
                RenderTexture.active=previous;
                if(inspect)
                    for(int j=0;j<details.GetLength(1);j++)
                    {
                        var close=details[id,j];
                        world.Photograph(close.s,close.y,close.yaw,close.pitch,close.fov);
                        Capture($"detail-{id}-{j}");
                    }
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(captureRoot,"Coasts.png"),sheet.EncodeToPNG());
            RenderTexture.ReleaseTemporary(small); Destroy(sheet);
            Debug.Log("TIDEBREAK_CARDS Complete");
        }
    }
}
#endif
