using NUnit.Framework;
using UnityEngine;
using static UnityEngine.FullScreenMode;

namespace Tidebreak.Tests
{
    public class FullscreenChecks
    {
        [TestCase(2_560,1_481,2_560,1_600)]
        [TestCase(800,600,1_920,1_080)]
        [TestCase(640,360,3_840,2_160)]
        [TestCase(1_280,720,3_440,1_440)]
        [TestCase(720,1_280,2_560,1_600)]
        [TestCase(640,480,1_080,1_920)]
        public void ToggleUsesBothDesktopDimensionsAndRestoresTheWindow(int w,int h,int dw,int dh)
        {
            var state=new DesktopWindow();
            var original=new Vector2Int(w,h);
            var display=new Vector2Int(dw,dh);
            var enter=state.Plan(false,original,display,1);
            Assert.AreEqual(FullScreenWindow,enter.mode);
            Assert.AreEqual(display,enter.size);
            Assert.IsFalse(state.Due(FullScreenWindow,original,1.01));
            Assert.IsTrue(state.Due(FullScreenWindow,display,1.3));
            Assert.IsFalse(state.NeedsCorrection(display,display));
            var exit=state.Plan(true,display,display,2);
            Assert.AreEqual(Windowed,exit.mode);
            Assert.AreEqual(original,exit.size);
        }

        [Test]
        public void FixSavedBorderlessSizeOnceAndRearmWhenTheMonitorChanges()
        {
            var state=new DesktopWindow();
            var stale=new Vector2Int(2_560,1_481);
            var monitor=new Vector2Int(2_560,1_600);
            Assert.IsTrue(state.Due(FullScreenWindow,stale,0));
            Assert.IsTrue(state.NeedsCorrection(stale,monitor));
            Assert.IsFalse(state.Due(FullScreenWindow,stale,.02));
            Assert.IsTrue(state.Due(FullScreenWindow,stale,1));
            Assert.IsFalse(state.NeedsCorrection(stale,monitor));
            Assert.IsFalse(state.NeedsCorrection(monitor,monitor));
            Assert.IsTrue(state.NeedsCorrection(stale,monitor));
            Assert.IsTrue(state.NeedsCorrection(stale,new Vector2Int(1_920,1_080)));
        }

        [Test]
        public void NativeShortcutKeepsTheLastRealWindowAndIgnoresMinimization()
        {
            var state=new DesktopWindow();
            var prior=new Vector2Int(960,540);
            var monitor=new Vector2Int(2_560,1_600);
            Assert.IsFalse(state.Due(Windowed,prior,0));
            Assert.IsFalse(state.Due(Windowed,Vector2Int.zero,.1));
            Assert.IsFalse(state.Due(MaximizedWindow,monitor,.2));
            Assert.IsFalse(state.Due(ExclusiveFullScreen,prior,.3));
            Assert.IsFalse(state.Due(FullScreenWindow,Vector2Int.one,.4));
            Assert.IsTrue(state.Due(FullScreenWindow,prior,.5));
            Assert.IsTrue(state.NeedsCorrection(prior,monitor));
            Assert.AreEqual(prior,state.Plan(true,monitor,monitor,1).size);
        }

        [Test]
        public void MissingDisplayDataNeverRequestsAnInvalidPixelPair()
        {
            var state=new DesktopWindow();
            var monitor=new Vector2Int(2_880,1_800);
            var fallback=new Vector2Int(1_920,1_080);
            Assert.AreEqual(monitor,DesktopWindow.DisplaySize(monitor,fallback));
            Assert.AreEqual(fallback,DesktopWindow.DisplaySize(new Vector2Int(2_880,0),fallback));
            Assert.AreEqual(Vector2Int.zero,DesktopWindow.DisplaySize(default,new Vector2Int(0,900)));
            Assert.IsFalse(state.NeedsCorrection(fallback,default));
            Assert.IsTrue(state.NeedsCorrection(fallback,monitor));
        }

        [Test]
        public void SmallerMonitorFitsTheWindowWithoutChangingItsShape()
        {
            var state=new DesktopWindow();
            var small=new Vector2Int(1_280,720);
            state.Plan(false,new Vector2Int(2_000,1_000),new Vector2Int(2_560,1_600),0);
            var size=state.Plan(true,small,small,2).size;
            Assert.Less(size.x,small.x);
            Assert.Less(size.y,small.y);
            Assert.AreEqual(2*size.y,size.x);
        }

        [TestCase(true,false,false,true)]
        [TestCase(false,true,false,true)]
        [TestCase(true,false,true,false)]
        [TestCase(false,true,true,false)]
        public void AltReturnDoesNotAcceptAMenuAction(bool enter,bool pad,bool alt,bool confirm)
        {
            Assert.AreEqual(confirm,Helm.ConfirmKey(enter,pad,alt));
        }
    }
}
