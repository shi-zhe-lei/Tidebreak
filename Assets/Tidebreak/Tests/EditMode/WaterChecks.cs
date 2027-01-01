using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Tidebreak.Tests
{
    public sealed class WaterChecks
    {
        [TestCase(1,0)]
        [TestCase(2,4)]
        [TestCase(3,2)]
        public void FourierSurfaceHasNoSeaLevelDriftAndSeeksExactly(int tier,int venue)
        {
            var spectrum=new WindSpectrum(tier,Atmosphere.Direction(venue),venue);
            spectrum.Evaluate(5.31f);
            var original=(Color32[])spectrum.Pixels.Clone();
            float mean=0,energy=0,imaginary=0;
            for(int i=0;i<original.Length;i++)
            {
                var p=spectrum.Sample(i);
                mean+=p.x;
                energy+=p.x*p.x;
                imaginary=Max(imaginary,Abs(p.y));
            }
            Assert.That(Abs(mean/original.Length),Is.LessThan(.00001f));
            Assert.That(imaginary,Is.LessThan(.00001f));
            Assert.That(Sqrt(energy/original.Length),Is.InRange(.006f,.14f));
            spectrum.Evaluate(6.73f);
            CollectionAssert.AreNotEqual(original,spectrum.Pixels);
            spectrum.Evaluate(5.31f);
            CollectionAssert.AreEqual(original,spectrum.Pixels);
        }

        [Test]
        public void LocalWavesCrossAndStayAtTheSameWorldPositionAfterScrolling()
        {
            var port=new WakeField(1);
            var starboard=new WakeField(1);
            var both=new WakeField(1);
            var p=Vector3.right*2.32f;
            foreach(var field in new[]{port,starboard,both}) field.Recenter(Vector3.zero);
            port.Disturb(-p,.08f,false);starboard.Disturb(p,.08f,false);
            both.Disturb(-p,.08f,false);both.Disturb(p,.08f,false);
            int c=both.Size/2;
            float crossing=0;
            for(int t=0;t<20;t++)
            {
                port.Integrate();starboard.Integrate();both.Integrate();
                crossing=Max(crossing,Abs(both.Height(c,c)));
                Assert.That(both.Height(c,c),Is.EqualTo(port.Height(c,c)+starboard.Height(c,c)).Within(.00001f));
            }
            Assert.Greater(crossing,.0001f);
            float before=both.Height(c+5,c);
            both.Recenter(p);
            Assert.AreEqual(before,both.Height(c+1,c));
            both.Recenter(Vector3.right*80);
            Assert.AreEqual(0,both.Height(c,c));
        }

        [Test]
        public void AMeasuredBoundaryReflectsTheNearFieldWithoutTransmittingThroughIt()
        {
            var solid=new WakeField(1);
            var open=new WakeField(1);
            solid.Recenter(Vector3.zero);open.Recenter(Vector3.zero);
            int c=solid.Size/2;
            for(int j=-c;j<c;j++) solid.Boundary(Vector3.forward*(j*.58f));
            foreach(var field in new[]{solid,open}) field.Disturb(Vector3.left*3.48f,.12f,true);
            float difference=0,transmitted=0;
            for(int j=0;j<25;j++)
            {
                open.Integrate();solid.Integrate();
                Assert.AreEqual(0,solid.Height(c+2,c));
                transmitted=Max(transmitted,Abs(open.Height(c+2,c)));
                difference=Max(difference,Abs(open.Height(c-3,c)-solid.Height(c-3,c)));
            }
            Assert.Greater(difference,.0001f);
            Assert.Greater(transmitted,.0001f);
        }

        [Test]
        public void GpuFlightHistoryEndsAtTakeoffAndUsesTheOriginalEmissionPosition()
        {
            var path=new WakePath();
            var poses=new Vector4[15];var contacts=new Vector4[15];
            for(int j=0;j<=24;j++)
            {
                float t=j/48f;
                path.Observe(t,new Vector3(4,0,t*32),Vector3.right,j<20?Vector2.one:Vector2.zero,.9f);
            }
            path.SpraySamples(Vector3.right*3,poses,contacts);
            Assert.AreEqual(0f,contacts[0].x);
            Assert.AreEqual(1f,contacts[10].y);
            Assert.AreEqual(1f,poses[10].x);
            Assert.That(poses[10].y,Is.EqualTo(6f).Within(.001f));
            path.Clear();
            path.Observe(.01f,Vector3.zero,Vector3.right,Vector2.one,1);
            path.SpraySamples(Vector3.zero,poses,contacts);
            Assert.AreEqual(Vector4.zero,contacts[1]);
        }

        [TestCase("Sea")]
        [TestCase("Spray")]
        [TestCase("Plume")]
        [TestCase("Optics")]
        public void WaterMaterialsImport(string name)
        {
            var shader=Resources.Load<Shader>(name);
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader),name);
        }

        [Test]
        public void CameraSprayRespectsSpeedImpactPauseAndSeek()
        {
            Assert.AreEqual(0,CameraOptics.Wetness(0,0,0,24,0,.016f,false));
            float running=CameraOptics.Wetness(0,0,0,82,1,.016f,false);
            Assert.Greater(running,.25f);
            float landing=CameraOptics.Wetness(running,.28f,.05f,82,0,.016f,false);
            Assert.Greater(landing,running);
            Assert.AreEqual(landing,CameraOptics.Wetness(landing,0,0,0,0,0,false));
            Assert.Less(CameraOptics.Wetness(landing,0,0,0,0,.1f,false),landing);
            Assert.AreEqual(0,CameraOptics.Wetness(landing,0,0,80,1,.1f,true));
            Assert.AreEqual(0,CameraOptics.Wetness(landing,0,0,80,1,-1,false));
        }

        [Test]
        public void ScreenLightControlsUseIndependentChannelsAndRequireDepth()
        {
            var prefs=new Preferences();
            prefs.GraphicsLevels[(int)Effect.Occlusion]=2;
            prefs.GraphicsLevels[(int)Effect.Contact]=3;
            prefs.GraphicsLevels[(int)Effect.Indirect]=4;
            prefs.GraphicsLevels[(int)Effect.SSR]=1;
            Assert.AreEqual(new Vector4(1,2,3,0),CameraOptics.Lighting(prefs,true));
            Assert.AreEqual(Vector4.zero,CameraOptics.Lighting(prefs,false));
        }

        [Test]
        public void WebSkipsTheColourPassAndReducedMotionSuppressesFlare()
        {
            var prefs=new Preferences {Quality=4};
            foreach(var item in new[]{Effect.Flare,Effect.LensDrops,Effect.Sharpen,Effect.Exposure})
                prefs.GraphicsLevels[(int)item]=3;
            Assert.AreEqual(Vector4.zero,CameraOptics.Lens(prefs,true,false));
            Assert.AreEqual(new Vector4(2,2,2,2),CameraOptics.Lens(prefs,false,false));
            prefs.LessMotion=true;
            Assert.AreEqual(new Vector4(2,0,2,2),CameraOptics.Lens(prefs,false,false));
            Assert.AreEqual(new Vector4(0,0,2,2),CameraOptics.Lens(prefs,false,true));
        }

        [Test]
        public void SeedLanesAreIndependentOfTheHullAndOfEachOther()
        {
            var mesh=Plume.Seeds(2);
            try
            {
                int mist=0,drops=0;
                var positions=mesh.vertices;
                var lanes=mesh.uv;
                for(int i=0;i<positions.Length;i+=4)
                {
                    if(positions[i].z==0) mist++;else drops++;
                    Assert.That(lanes[i].x,Is.InRange(0f,1f));
                    Assert.AreEqual(1,Abs(lanes[i].y));
                }
                Assert.AreEqual(216,mist);
                Assert.AreEqual(744,drops);
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [TestCase((int)Effect.Wake,4)]
        [TestCase((int)Effect.Mist,0)]
        [TestCase((int)Effect.Droplets,6)]
        [TestCase((int)Effect.SprayCurtain,10)]
        public void WakeLayersCanBeIsolated(int on,int band)
        {
            var root=new GameObject("Wake layers");
            var lens=root.AddComponent<Camera>();
            lens.enabled=false;
            lens.transform.position=new Vector3(0,4,-12);
            var hull=new GameObject("Test hull").transform;
            var wake=new Wake(root.transform,lens);
            try
            {
                var prefs=new Preferences {Quality=4};
                foreach(var e in new[]{Effect.Wake,Effect.Mist,Effect.Droplets,Effect.SprayCurtain,
                    Effect.WaterInteraction,Effect.GpuSpray})
                    prefs.GraphicsLevels[(int)e]=(int)e==on?4:1;
                wake.Configure(prefs);
                for(int i=0;i<24;i++)
                {
                    hull.position=new Vector3(0,.64f,i);
                    wake.Begin(i/48f,4);
                    wake.Ship(hull,48,0,0,0,true,true);
                    wake.End();
                }
                var mesh=root.GetComponentInChildren<MeshFilter>().sharedMesh;
                Assert.Greater(mesh.vertexCount,0);
                foreach(var uv in mesh.uv) Assert.That(uv.x,Is.InRange((float)band,band+1f));
            }
            finally
            {
                wake.Dispose();
                Object.DestroyImmediate(hull.gameObject);
                Object.DestroyImmediate(root);
            }
        }
    }
}
