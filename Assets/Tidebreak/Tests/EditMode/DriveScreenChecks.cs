using NUnit.Framework;
using UnityEngine;
using static Tidebreak.Canvas2D;

namespace Tidebreak.Tests
{
    public class DriveScreenChecks
    {
        [TestCase(2_670,1_200,132,0,0,0)]
        [TestCase(2_670,1_200,0,132,0,0)]
        [TestCase(2_048,1_536,28,24,20,56)]
        [TestCase(844,390,47,47,0,21)]
        [TestCase(390,844,0,0,47,34)]
        public void CameraWashReachesEveryEdgeButKeysUseSafePixels(int w,int h,int left,int right,int top,int bottom)
        {
            var root=new GameObject("Insets");
            var ui=new Canvas2D(root.transform);
            var prefs=new Preferences();
            var deck=new Deck(ui,prefs,true);
            try
            {
                var safe=new Rect(left,bottom,w-left-right,h-bottom-top);
                ui.SetTouchLayout(true,h>=1_500);
                void Begin()=>ui.Begin(w,h,Vector2.zero,false,safe);
                void Edge(int start,float x0,float y0,float x1,float y1)
                {
                    var v=ui.Batch.vertices;
                    Assert.That(v[start].x,Is.EqualTo(x0).Within(.00001f));
                    Assert.That(v[start].y,Is.EqualTo(y0).Within(.00001f));
                    Assert.That(v[start+2].x,Is.EqualTo(x1).Within(.00001f));
                    Assert.That(v[start+2].y,Is.EqualTo(y1).Within(.00001f));
                }
                Begin();deck.Home(new Course(0),0,"");ui.End();
                Edge(0,0,0,ui.Tall?1:.57f,1);
                Edge(4,0,0,1,168/ui.H);
                Edge(8,0,.54f,1,1);
                Begin();deck.Paused(false);ui.End();
                Edge(0,0,0,1,1);
                Begin();
                var entry=ui.ScreenRegion(0,0,ui.W,ui.H);
                Assert.That(entry.x*w,Is.EqualTo(left).Within(.01f));
                Assert.That(entry.y*h,Is.EqualTo(top).Within(.01f));
                Assert.That(entry.width*w,Is.EqualTo(safe.width).Within(.01f));
                Assert.That(entry.height*h,Is.EqualTo(safe.height).Within(.01f));
                void CheckKeys()
                {
                    deck.TouchPad(65,false);ui.End();
                    foreach(var vertex in ui.Batch.vertices)
                    {
                        float x=vertex.x*w,y=(1-vertex.y)*h;
                        if(!safe.Contains(new Vector2(x,y))) Assert.Fail($"Key at {x}, {y} outside {safe}");
                    }
                }
                CheckKeys();
                var pad=new TouchLayout(ui.W,ui.H,ui.TapSize,autoGas:true);
                // A thumb may begin next to the cutout and then travel over the physical rim.
                Begin();
                var input=default(Controls);
                deck.Drive.Begin(ui.W,ui.H,ui.Scale,ui.Origin,ui.TapSize,autoGas:true);
                deck.Drive.Finger(3,P(3,ui.H-4),true);
                deck.Drive.Finger(3,P(-pad.SteerRange,ui.H-4),false);
                deck.Drive.Finger(5,pad.Boost,true);
                deck.Drive.Apply(ref input);
                Assert.Less(input.Steer,-.95f);
                Assert.IsTrue(input.Throttle && input.Boost && !input.Jump);
                CheckKeys();
                deck.Drive.Reset();
                for(int style=1;style<=2;style++) { prefs.DriveStyle=style;Begin();CheckKeys(); }
                foreach(var centre in new[]{pad.Wheel,pad.Boost,pad.Brake,pad.Jump,pad.Pause,pad.Camera})
                {
                    var pixel=safe.min+P(centre.x,ui.H-centre.y)*ui.Scale;
                    Assert.Less(Vector2.Distance(centre,Logical(pixel,ui.Origin,ui.H,ui.Scale)),.002f);
                }
                Assert.IsTrue(ui.CanDisplay("航海风帆_09"));
                Assert.IsFalse(ui.CanDisplay("\uFFFF"));
            }
            finally
            {
                Object.DestroyImmediate(ui.InkMaterial);
                Object.DestroyImmediate(ui.Batch);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase(1_600,900,0,0,false,false)]
        [TestCase(2_670,1_200,132,0,true,false)]
        [TestCase(2_670,1_200,0,132,true,false)]
        [TestCase(1_280,960,0,0,true,true)]
        [TestCase(700,1_100,0,0,true,false)]
        public void DashboardUsesSafeCentreAndARightRailAboveControls(int w,int h,int left,int right,bool touch,bool tablet)
        {
            var root=new GameObject("Dashboard");
            var ui=new Canvas2D(root.transform);
            try
            {
                var deck=new Deck(ui,new Preferences());
                var race=new Race(new Course(0));
                var safe=new Rect(left,0,w-left-right,h);
                ui.SetTouchLayout(touch,tablet);
                void Begin()=>ui.Begin(w,h,Vector2.zero,false,safe);
                void CheckBounds(float x0,float x1,float y0,float y1)
                {
                    ui.End();
                    Assert.Greater(ui.Batch.vertexCount,0);
                    foreach(var v in ui.Batch.vertices)
                    {
                        float x=(v.x*w-left)/ui.Scale,y=v.y*h/ui.Scale;
                        if(x<x0 || x>x1 || y<y0 || y>y1) Assert.Fail($"Unexpected instrument vertex at {x}, {y}");
                    }
                }
                Begin();
                race.Me.V=108;race.Me.Boost=true;race.Me.Energy=27.4f;
                deck.SpeedMeter(race.Me);
                CheckBounds(ui.W*.5f-145,ui.W*.5f+145,0,108);
                Begin();
                var pad=new TouchLayout(ui.W,ui.H,ui.TapSize,autoGas:true);
                var rail=new CourseRail(ui.W,touch?pad.RailBase:ui.H-76);
                Assert.Greater(rail.Bottom,rail.Top);
                Assert.AreEqual(rail.Bottom,rail.At(-1));
                Assert.AreEqual(rail.Top,rail.At(1.1f));
                Assert.AreEqual((rail.Bottom+rail.Top)*.5f,rail.At(race.Total*.5f,race.Total),.01f);
                if(touch) Assert.Less(rail.Bottom+42,pad.Jump.y-pad.ActionRadius);
                race.Me.S=race.Total*.78f;
                deck.DistanceMeter(rail,race,race.Me);
                CheckBounds(ui.W-CourseRail.Gutter,ui.W,rail.Top-43,rail.Bottom+43);
            }
            finally
            {
                Object.DestroyImmediate(ui.InkMaterial);
                Object.DestroyImmediate(ui.Batch);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase(2_670,1_200,132,0,false)]
        [TestCase(2_670,1_200,0,132,false)]
        [TestCase(844,390,47,47,false)]
        [TestCase(1_280,960,0,0,true)]
        public void RaceMapFitsBelowPositionAndKeepsTheThumbClear(int w,int h,int left,int right,bool tablet)
        {
            var root=new GameObject("Touch chart");
            var ui=new Canvas2D(root.transform);
            var prefs=new Preferences();
            var deck=new Deck(ui,prefs);
            try
            {
                var safe=new Rect(left,0,w-left-right,h);
                ui.SetTouchLayout(true,tablet);
                void Begin()=>ui.Begin(w,h,Vector2.zero,false,safe);
                Begin();
                var pad=new TouchLayout(ui.W,ui.H,ui.TapSize,autoGas:true);
                var map=new RaceMap(pad.Edge,ui.H,true);
                Assert.Greater(map.Reserved.yMin,pad.Pause.y+52);
                Assert.Less(map.Reserved.yMax,ui.H*.4f);
                Assert.Greater(RaceMap.StatsTop,map.Reserved.yMax);
                Assert.AreEqual(ui.H-125,new RaceMap(pad.Edge,ui.H,false).Y);
                for(int i=0;i<CourseSpec.Count;i++)
                {
                    var race=new Race(new Course(i));
                    for(int lang=0;lang<2;lang++)
                    {
                        prefs.Language=lang;
                        race.Me.S=race.Track.Length*(lang==0?.33f:.77f);
                        Begin();deck.DrawRaceMap(race,map);ui.End();
                        var points=ui.Batch.vertices;
                        var colors=ui.Batch.colors32;
                        Assert.Greater(points.Length,400);
                        for(int j=0;j<points.Length;j++)
                        {
                            float x=points[j].x*w,y=points[j].y*ui.H;
                            if(x<left || x>w-right || y>=RaceMap.StatsTop || colors[j].a>0 && y<=pad.Pause.y+52)
                                Assert.Fail($"Route {i} overlaps the cutout, position or telemetry at {x}, {y}");
                        }
                    }
                }
                for(int stats=0;stats<=2;stats++)
                {
                    prefs.Stats=stats;
                    var area=deck.MapBounds(map);
                    Assert.Less(area.yMax,pad.Left.y-pad.ArrowRadius-12);
                    // A drag near the map still uses the original input distance and direction.
                    Begin();
                    deck.Drive.Reset();
                    deck.Drive.Begin(ui.W,ui.H,ui.Scale,ui.Origin,ui.TapSize,autoGas:true);
                    var start=P(map.X,map.Y+30);
                    deck.Drive.Finger(3,start,true);
                    deck.Drive.Finger(3,start+Vector2.right*pad.SteerRange,false);
                    var input=default(Controls);
                    deck.Drive.Apply(ref input);
                    Assert.Greater(input.Steer,.99f);
                    deck.TouchPad(55,false);ui.End();
                    foreach(var v in ui.Batch.vertices)
                        if(area.Contains(P((v.x*w-left)/ui.Scale,v.y*ui.H))) Assert.Fail("Steering indicator obscured the chart");
                }
            }
            finally
            {
                Object.DestroyImmediate(ui.InkMaterial);
                Object.DestroyImmediate(ui.Batch);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase(2_670,1_200,false)]
        [TestCase(1_280,960,true)]
        public void ViewSwitchShowsHullAndOrbitWithinItsOwnHitTarget(int w,int h,bool tablet)
        {
            var root=new GameObject("View switch");
            var ui=new Canvas2D(root.transform);
            try
            {
                ui.SetTouchLayout(true,tablet);
                ui.Begin(w,h,Vector2.zero,false,new Rect(0,0,w,h));
                var pad=new TouchLayout(ui.W,ui.H,ui.TapSize,autoGas:true);
                var deck=new Deck(ui,new Preferences());
                deck.TouchPad(0,false);
                ui.End();
                var vertices=ui.Batch.vertices;
                var colours=ui.Batch.colors32;
                bool bow=false,arrow=false;
                for(int i=0;i<vertices.Length;i++)
                {
                    var v=vertices[i];
                    var p=P(v.x*w,v.y*h)/ui.Scale;
                    if(!pad.OnCamera(p)) continue;
                    Assert.IsFalse(pad.OnPause(p));
                    if(p.y<pad.Camera.y && colours[i].Equals(Milk)) bow=true;
                    if(p.y>pad.Camera.y && colours[i].Equals(Sky)) arrow=true;
                }
                Assert.IsTrue(bow && arrow);
            }
            finally
            {
                Object.DestroyImmediate(ui.InkMaterial);
                Object.DestroyImmediate(ui.Batch);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void WebInsetsFollowActualRenderSizeAndRejectStaleValues()
        {
            var r=TouchMetrics.Surface(1_600,800,.0625f,.05f,.125f,.025f);
            Assert.AreEqual(new Rect(100,40,1_300,740),r);
            Assert.AreEqual(default(Rect),TouchMetrics.Surface(1_600,800,1,0,1,0));
            Assert.AreEqual(default(Rect),TouchMetrics.Surface(1_600,800,float.NaN,0,0,0));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void TouchChoiceIsIndependentFromGhostVisibility(int style)
        {
            var prefs=new Preferences{DriveStyle=style};
            prefs.ToggleGhost(Mode.Cup);
            var copy=JsonUtility.FromJson<Preferences>(JsonUtility.ToJson(prefs));
            Assert.AreEqual(style,copy.DriveStyle);
            Assert.AreEqual(style==2,copy.ClassicDrive);
            Assert.AreEqual(style==0,copy.AutoGas);
            Assert.IsTrue(JsonUtility.FromJson<Preferences>("{}").AutoGas);
            Assert.IsFalse(copy.ShowGhost(Mode.Sprint));
            Assert.IsTrue(copy.ShowGhost(Mode.TimeTrial));
        }

#if UNITY_EDITOR_WIN
        [Test]
        public void PreviousPublisherPreferencesKeepTheirWindowsKeyAndClockFormat()
        {
            Assert.AreEqual("tb.options.v1_h3275888612",LegacyPrefs.WindowsKey(Preferences.Key));
            Assert.IsTrue(LegacyPrefs.Time(System.BitConverter.GetBytes(95.125),out float seconds));
            Assert.AreEqual(95.125f,seconds);
            Assert.IsTrue(LegacyPrefs.Time(System.BitConverter.GetBytes(82.25f),out seconds));
            Assert.AreEqual(82.25f,seconds);
            Assert.IsFalse(LegacyPrefs.Time(System.BitConverter.GetBytes(double.NaN),out _));
            Assert.IsFalse(LegacyPrefs.Time(new byte[17],out _));
        }
#endif
    }
}
