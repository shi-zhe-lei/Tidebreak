using System;
using System.Runtime.InteropServices;
using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    /// <summary>Native ABI and mode negotiation without a Metal device, plug-in or persistent settings.</summary>
    public class MetalChecks
    {
        [TestCase(0,2_073_600)]
        [TestCase(1,2_800_000)]
        [TestCase(2,4_096_000)]
        [TestCase(3,5_760_000)]
        [TestCase(4,8_294_400)]
        public void TemporalAutoFitsRetinaDisplaysAndNeverEnlargesSmallWindows(int preset,int budget)
        {
            var output=ResolutionBudget.TemporalOutput(3_840,2_160,preset,0);
            Assert.AreEqual(budget,(long)output.x*output.y,3_500);
            Assert.AreEqual(16f/9,output.x/(float)output.y,.002f);
            Assert.AreEqual(new Vector2Int(1_920,1_080),ResolutionBudget.TemporalOutput(1_920,1_080,preset,0));
            Assert.AreEqual(new Vector2Int(output.y,output.x),ResolutionBudget.TemporalOutput(2_160,3_840,preset,0));
            Assert.AreEqual(output,ResolutionBudget.TemporalOutput(3_840,2_160,preset,0));
        }

        [TestCase(1,3_000,2_000)]
        [TestCase(2,2_010,1_340)]
        [TestCase(3,2_250,1_500)]
        [TestCase(4,2_550,1_700)]
        [TestCase(5,3_000,2_000)]
        public void ManualTemporalOutputIsIndependentOfPresetAndCappedAtNative(int scale,int w,int h)
        {
            for(int q=0;q<Preferences.Presets;q++)
                Assert.AreEqual(new Vector2Int(w,h),ResolutionBudget.TemporalOutput(3_000,2_000,q,scale));
        }

        [Test]
        public void OnlyWarmTemporalFramesCanSkipTheBackupBlit()
        {
            int t=MetalBridge.Temporal;
            Assert.IsTrue(MetalPresentation.ReuseOutput(true,true,t));
            Assert.IsFalse(MetalPresentation.ReuseOutput(false,true,t));
            Assert.IsFalse(MetalPresentation.ReuseOutput(true,false,t));
            Assert.IsFalse(MetalPresentation.ReuseOutput(true,true,0));
            Assert.IsFalse(MetalPresentation.ReuseOutput(true,true,MetalBridge.Spatial | MetalBridge.Interpolate));
            Assert.IsFalse(MetalPresentation.ReuseOutput(true,true,t<<8));
        }

        [Test]
        public void EventMatchesBoth64BitMacSlices()
        {
            Assert.AreEqual(8,IntPtr.Size);
            Assert.AreEqual(88,Marshal.SizeOf<MetalFrame>());
            string[] fields={
                nameof(MetalFrame.source),nameof(MetalFrame.scaled),nameof(MetalFrame.previous),
                nameof(MetalFrame.depth),nameof(MetalFrame.motion),nameof(MetalFrame.middle),
                nameof(MetalFrame.flags),nameof(MetalFrame.serial),nameof(MetalFrame.nearZ),
                nameof(MetalFrame.farZ),nameof(MetalFrame.fovRadians),nameof(MetalFrame.aspect),
                nameof(MetalFrame.deltaSeconds),nameof(MetalFrame.jitterX),nameof(MetalFrame.jitterY)
            };
            int[] offsets={0,8,16,24,32,40,48,52,56,60,64,68,72,76,80};
            for(int i=0;i<fields.Length;i++)
                Assert.AreEqual(offsets[i],Marshal.OffsetOf<MetalFrame>(fields[i]).ToInt32(),fields[i]);
            Assert.AreEqual(1,MetalBridge.Spatial);
            Assert.AreEqual(2,MetalBridge.Interpolate);
            Assert.AreEqual(4,MetalBridge.Reset);
            Assert.AreEqual(8,MetalBridge.Reversed);
            Assert.AreEqual(16,MetalBridge.Hdr);
            Assert.AreEqual(32,MetalBridge.Temporal);
        }

        [Test]
        public void EventPreserves64BitTextureHandlesAndProjectionUnits()
        {
            var value=new MetalFrame {
                source=new IntPtr(0x1_0000_0001L),middle=new IntPtr(0x1_0000_0006L),
                flags=MetalBridge.Interpolate|MetalBridge.Reversed|MetalBridge.Hdr,serial=387,
                nearZ=.13f,farZ=2_400,fovRadians=Mathf.PI/3,aspect=16f/10,deltaSeconds=1f/60,jitterX=.125f,jitterY=-.25f
            };
            IntPtr data=Marshal.AllocHGlobal(88);
            try
            {
                Marshal.StructureToPtr(value,data,false);
                Assert.AreEqual(value.source,Marshal.ReadIntPtr(data,0));
                Assert.AreEqual(value.middle,Marshal.ReadIntPtr(data,40));
                Assert.AreEqual(26,Marshal.ReadInt32(data,48));
                Assert.AreEqual(387,Marshal.ReadInt32(data,52));
                float[] projection=new float[7];
                Marshal.Copy(IntPtr.Add(data,56),projection,0,projection.Length);
                CollectionAssert.AreEqual(new[]{.13f,2_400f,Mathf.PI/3,1.6f,1f/60,.125f,-.25f},projection);
            }
            finally { Marshal.FreeHGlobal(data); }
        }

        [TestCase(0,false)]
        [TestCase(MetalBridge.Spatial,false)]
        [TestCase(MetalBridge.Interpolate,true)]
        [TestCase(MetalBridge.Spatial|MetalBridge.Interpolate,true)]
        public void InterpolationRequiresItsOwnCapabilityAndCompatibleUpscaler(int capabilities,bool available)
        {
            // If only interpolation is supported, a stored spatial choice falls back to native resolution.
            Assert.AreEqual(available,GraphicsSupport.CanInterpolate(0,60,capabilities));
            Assert.AreEqual(available,GraphicsSupport.CanInterpolate(6,165,capabilities));
            foreach(int other in new[]{-1,1,2,3,4,5,7})
                Assert.IsFalse(GraphicsSupport.CanInterpolate(other,165,capabilities),$"Mode {other}");
        }

        [Test]
        public void EligibilityFollowsTheEffectiveFrameCapWithoutChangingPreferences()
        {
            var p=new Preferences {Refresh=165,Limit=0};
            p.ChangeEffect((int)Effect.FrameGeneration);
            bool Eligible()=>GraphicsSupport.CanInterpolate(0,p.FrameCap,MetalBridge.Interpolate);
            Assert.IsFalse(Eligible());
            p.Limit=Preferences.FollowScreen;
            p.Refresh=59;
            Assert.IsFalse(Eligible());
            p.Refresh=60;
            Assert.IsTrue(Eligible());
            p.Refresh=0;
            Assert.IsFalse(Eligible());
            p.Refresh=120;
            Assert.IsTrue(Eligible());
            Assert.IsTrue(p.Pinned(Effect.FrameGeneration));
            Assert.IsTrue(p.Enabled(Effect.FrameGeneration));
        }

        [Test]
        public void SpatialRetainsAAAndTemporalRestoresTheSamePreference()
        {
            var p=new Preferences { Quality=4 };
            p.GraphicsLevels[(int)Effect.Antialias]=5; // FXAA
            p.GraphicsLevels[(int)Effect.Scale]=5;     // 85%
            Assert.AreEqual(4,GraphicsSupport.Anti(p,6));
            Assert.Zero(GraphicsSupport.Anti(p,7));
            Assert.AreEqual(4,GraphicsSupport.Anti(p,6));
            Assert.AreEqual(2f/3,GraphicsSupport.Scale(p,3_456,2_234,6,0,true),.00001f);
            Assert.AreEqual(4,GraphicsSupport.Anti(p,0));
            Assert.AreEqual(.85f,GraphicsSupport.Scale(p,1_920,1_080,0,4,false),.00001f);
            Assert.AreEqual(4,p.Level(Effect.Antialias));
            Assert.AreEqual(4,p.Level(Effect.Scale));
        }

        [Test]
        public void ExplicitReselectionRecoversOnlyTheChosenEffect()
        {
            var p=new Preferences();
            var warning=new System.Text.RegularExpressions.Regex("TIDEBREAK_METALFX");
            try
            {
                void Inject(int feature,int code)
                {
                    UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,warning);
                    MetalBridge.Fail(feature,code,"injected test failure");
                }
                Inject(MetalBridge.Spatial,52);
                Inject(MetalBridge.Temporal,59);
                Inject(MetalBridge.Interpolate,58);
                p.ChangeEffect((int)Effect.Upscale,-1);
                p.ChangeEffect((int)Effect.FrameGeneration);
                GraphicsSupport.RetrySelection(p,Effect.Shadows);
                foreach(bool en in new[]{true,false})
                {
                    StringAssert.Contains("M59",GraphicsSupport.Note(p,Effect.Upscale,en));
                    StringAssert.Contains("M58",GraphicsSupport.Note(p,Effect.FrameGeneration,en));
                }
                string report=MetalBridge.Report(GraphicsSupport.SelectedMetal(p,Effect.Upscale),p);
                StringAssert.Contains("Temporal M59",report);
                StringAssert.DoesNotContain("injected test failure",report);
                StringAssert.DoesNotContain("M52",report);
                GraphicsSupport.RetrySelection(p,Effect.Upscale);
                Assert.IsNull(MetalBridge.Report(MetalBridge.Temporal,p));
                Assert.IsFalse(MetalBridge.Faulted(MetalBridge.Temporal));
                Assert.AreEqual(52,MetalBridge.FaultCode(MetalBridge.Spatial));
                Assert.AreEqual(58,MetalBridge.FaultCode(MetalBridge.Interpolate));
                p.ChangeEffect((int)Effect.Upscale,-1);
                StringAssert.Contains("M52",GraphicsSupport.Note(p,Effect.Upscale,false));
                GraphicsSupport.RetrySelection(p,Effect.Upscale);
                Assert.Zero(MetalBridge.FaultCode(MetalBridge.Spatial));
                p.ChangeEffect((int)Effect.FrameGeneration);
                GraphicsSupport.RetrySelection(p,Effect.FrameGeneration);
                Assert.AreEqual(58,MetalBridge.FaultCode(MetalBridge.Interpolate));
                Assert.IsNull(GraphicsSupport.Note(p,Effect.FrameGeneration,true));
                p.ChangeEffect((int)Effect.FrameGeneration);
                GraphicsSupport.RetrySelection(p,Effect.FrameGeneration);
                Assert.IsFalse(MetalBridge.Faulted(MetalBridge.Features));
                Assert.AreEqual(6,p.Level(Effect.Upscale));
                Assert.IsTrue(p.Enabled(Effect.FrameGeneration));
                Assert.Zero(MetalBridge.Capabilities);
            }
            finally { MetalBridge.Retry(MetalBridge.Features); }
        }

        [Test]
        public void UnsupportedEditorRestoresChoicesButNeverCallsTheNativeEntryPoints()
        {
            var saved=new Preferences();
            saved.ChangeEffect((int)Effect.Upscale,-1);
            saved.ChangeEffect((int)Effect.Upscale,-1); // Temporal to spatial.
            saved.ChangeEffect((int)Effect.FrameGeneration);
            var restored=new Preferences { Refresh=165 };
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(saved),restored);
            restored.ValidateGraphics();
            Assert.Zero(MetalBridge.Capabilities);
            Assert.Zero(MetalBridge.State);
            Assert.Zero(GraphicsSupport.Upscale(restored));
            Assert.IsFalse(GraphicsSupport.Generate(restored));
            foreach(bool english in new[]{true,false})
            {
                Assert.IsNotEmpty(GraphicsSupport.Note(restored,Effect.Upscale,english));
                Assert.IsNotEmpty(GraphicsSupport.Note(restored,Effect.FrameGeneration,english));
            }
            Assert.AreEqual(6,restored.Level(Effect.Upscale));
            Assert.IsTrue(restored.Enabled(Effect.FrameGeneration));
            var frame=new MetalFrame { flags=3,serial=719 };
            Assert.IsFalse(MetalBridge.Encode(null,ref frame));
            MetalBridge.Release();
            Assert.AreEqual(719,frame.serial);
            Assert.AreEqual(3,frame.flags);
        }
    }
}
