using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class PhoneChecks
    {
        [TestCase(1_920,900,false,0)]
        [TestCase(1_260,945,true,1)]
        [TestCase(700,1_210,false,1)]
        public void TouchPairingHasSeparateConsentAndDisconnectTargets(int width,int height,bool tablet,int language)
        {
            using var view=new TouchNetworkPanel(width,height,tablet,language);
            using var peer=PhonePeer.From(Origin+"?m");
            float m=width*.5f,action=(height+759)*.5f-44;
            Op Panel(float x,float y,string file=null)
            {
                view.Begin(x,y);
                view.Deck.PhonePanel(peer);
                return view.End(file);
            }
            Assert.AreEqual(Op.Back,Panel(m-183,action-14));
            Assert.AreEqual(Op.PhonePair,Panel(m+144,action-view.Tap+8));
            peer.Pair();
            Assert.AreEqual(Op.None,Panel(m,height*.5f-40,"pair"));
            Assert.AreEqual(Op.PhoneEnd,Panel(m-153,action-14));
            Assert.AreEqual(Op.Back,Panel(m+144,action-14));
            view.Begin(m-56,height-54);
            view.Deck.PhoneStatus(peer,true);
            Assert.AreEqual(Op.None,view.End(),"The status label is not a disconnect button.");
            view.Begin(m+62,height-54);
            view.Deck.PhoneStatus(peer,false);
            Assert.AreEqual(Op.None,view.End(),"A menu owns its footer.");
        }

        [Test]
        public void ADragOverDisconnectAndAChangedFingerDoNotEndTheSession()
        {
            var tap=new Deck.PhoneTap();
            var area=new Rect(0,0,98,98);
            var start=area.center;
            Assert.IsFalse(tap.Read(true,1,start,start,true,false,area));
            Assert.IsFalse(tap.Read(false,1,start,new Vector2(5,5),true,false,area));
            Assert.IsFalse(tap.Read(false,1,start,start,false,true,area));
            Assert.IsFalse(tap.Read(true,2,start,start,true,false,area));
            Assert.IsFalse(tap.Read(false,3,start,start,false,true,area));
            Assert.IsTrue(tap.Read(true,4,start,start,false,true,area),"A single-frame browser tap is valid.");
            Assert.IsFalse(tap.Read(true,5,start,start,true,false,area));
            Assert.IsTrue(tap.Read(false,5,start,start+Vector2.up*8,false,true,area));
        }

        const string Origin="http://127.0.0.1:37691/";

        [Test]
        public void OnlySoloLandingPagesOfferAPhoneLink()
        {
            foreach(string text in new[]{Origin,Origin+"?join=102030",Origin+"?m#x","https://example.org/?m",
                "http://127.0.0.1:37690/?m","file:///game.html","http://user@127.0.0.1:37691/?m"})
                Assert.IsNull(PhonePeer.From(text));
            using var client=PhonePeer.From(Origin+"?m");
            Assert.IsNotNull(client);
            Assert.IsFalse(client.Active);
            Assert.IsFalse(Net.Wire.Address(Origin+"?m",out _,out _));
        }

        [TestCase("1.0.0|")]
        [TestCase("")]
        public void MismatchedReleaseCannotChangeSettingsOrStartPreview(string prefix)
        {
            using var phone=PhonePeer.From(Origin+"?m");
            var prefs=new Preferences{Quality=1};
            phone.Pair();
            phone.Receive(prefix+"ok|1|1|Q"+MobileProfile.Pack(new Preferences{Quality=3}),prefs);
            Assert.AreEqual("version",phone.Message);
            Assert.IsFalse(phone.Active || phone.Sharing);
            Assert.AreEqual(1,prefs.Quality);
        }

        [Test]
        public void PairedChangesApplyOnceAndPreserveUnrelatedPhoneSettings()
        {
            using var client=PhonePeer.From(Origin+"?m");
            var prefs=new Preferences{Quality=1,View=2,Music=1,Class=1,Course=3};
            string changes="";
            client.Applied=key=>changes+=key;
            client.Pair();
            Assert.IsTrue(Net.Wire.IsCode(client.Code));
            client.Receive(Net.Wire.Prefix+"pending|0|0|",prefs);
            Assert.IsFalse(client.Linked);
            var text=MobileProfile.Pack(new Preferences{Quality=3,View=1,Muted=true,Class=2,Music=9,Course=0});
            client.Receive(Net.Wire.Prefix+"ok|1|1|Q"+text,prefs);
            Assert.IsTrue(client.Linked && client.Sharing);
            Assert.AreEqual(3,prefs.Quality);
            Assert.AreEqual(2,prefs.View);
            Assert.IsFalse(prefs.Muted);
            prefs.Quality=0;
            client.Receive(Net.Wire.Prefix+"ok|0|1|Q"+text,prefs);
            Assert.AreEqual(0,prefs.Quality);
            Assert.IsFalse(client.Sharing);
            client.Receive(Net.Wire.Prefix+"ok|0|2|V"+text,prefs);
            client.Receive(Net.Wire.Prefix+"ok|0|3|M"+text,prefs);
            Assert.AreEqual(1,prefs.View);
            Assert.IsTrue(prefs.Muted);
            Assert.AreEqual(1,prefs.Music);
            client.Receive(Net.Wire.Prefix+"ok|0|4|P"+text,prefs);
            Assert.AreEqual(9,prefs.Music);
            Assert.AreEqual(3,prefs.Course);
            Assert.AreEqual(4,client.Acknowledgement);
            client.Receive(Net.Wire.Prefix+"ok|0|5|Pbroken",prefs);
            Assert.AreEqual(-5,client.Acknowledgement);
            client.Receive(Net.Wire.Prefix+"closed|0|0|",prefs);
            Assert.IsFalse(client.Active);
            client.Receive(Net.Wire.Prefix+"ok|0|6|P"+text,prefs);
            Assert.AreEqual("QVMP",changes);
        }

        [TestCase(1_260,900,0)]
        [TestCase(700,1_350,0)]
        [TestCase(1_850,900,1)]
        public void PairingExplainsControlOnceAndLeavesADisconnectButton(int width,int height,int language)
        {
            var owner=new GameObject("Phone settings");
            var ui=new Canvas2D(owner.transform);
            var deck=new Deck(ui,new Preferences{Language=language});
            using var peer=PhonePeer.From(Origin+"?m");
            string path=System.Environment.GetEnvironmentVariable("TIDEBREAK_SAMPLE_MOBILE");
            try
            {
                Op Draw(string suffix,int side=0)
                {
                    deck.Begin(Vector2.zero,false);
                    ui.Begin(width,height,new Vector2(width*.5f+side*162,height*.5f-267),side!=0);
                    deck.PhonePanel(peer);deck.End();
                    if(!string.IsNullOrEmpty(path) && side==0)
                        GhostHudChecks.Preview(System.IO.Path.ChangeExtension(path,$"{width}.phone-{suffix}.png"),
                            ui.InkMaterial,ui.Batch,width,height);
                    return deck.Command;
                }
                Draw("ask");Assert.AreEqual(Op.PhonePair,Draw("",1));
                peer.Pair();Draw("check");
                peer.Receive(Net.Wire.Prefix+"ok|1|1|P"+MobileProfile.Pack(new Preferences()),new Preferences());
                Assert.AreEqual(1,peer.Acknowledgement);
                Assert.AreEqual(Op.Back,Draw("",1));
                Draw("linked");Assert.AreEqual(Op.PhoneEnd,Draw("",-1));
            }
            finally {Object.DestroyImmediate(ui.InkMaterial);Object.DestroyImmediate(ui.Batch);Object.DestroyImmediate(owner);}
        }

        [Test]
        public void PreviewChecksDimensionsBeforeLoading()
        {
            bool IsPreview(int w)
            {
                var image=new Texture2D(w,100,TextureFormat.RGB24,false);
                try {return Regatta.SmallJpeg(image.EncodeToJPG(60));}
                finally {Object.DestroyImmediate(image);}
            }
            Assert.IsTrue(IsPreview(480));
            Assert.IsFalse(IsPreview(481));
            Assert.IsFalse(Regatta.SmallJpeg(new byte[]{255,216,255,217}));
            Assert.IsFalse(Regatta.SmallJpeg(new byte[131_073]));
        }
    }
}
