using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class PhoneChecks
    {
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

        [Test]
        public void AProposalWaitsForApprovalAndDoesNotRollbackUnrelatedPhoneChanges()
        {
            using var client=PhonePeer.From(Origin+"?m");
            client.Pair();
            Assert.IsTrue(Net.Wire.IsCode(client.Code));
            client.Receive("pending|0|0|");
            Assert.IsFalse(client.Linked);
            var prefs=new Preferences{Quality=1,View=2,Music=1,Class=1,Course=3};
            var text=MobileProfile.Pack(new Preferences{Quality=3,View=1,Class=2,Music=9,Course=0});
            client.Receive("ok|1|1|Q"+text);
            Assert.IsTrue(client.Linked && client.Sharing);
            Assert.AreEqual(1,prefs.Quality);
            client.Apply(prefs);client.Resolve(true);
            Assert.AreEqual(3,prefs.Quality);
            Assert.AreEqual(2,prefs.View);
            Assert.AreEqual(1,prefs.Music);
            client.Receive("ok|0|1|Q"+text);
            Assert.IsNull(client.Offer);
            Assert.IsFalse(client.Sharing);
            client.Receive("ok|0|2|P"+text);
            client.Resolve(false);
            client.Apply(prefs);
            Assert.AreEqual(1,prefs.Music);
            client.Receive("ok|0|3|P"+text);
            client.Apply(prefs);client.Resolve(true);
            Assert.AreEqual(9,prefs.Music);
            Assert.AreEqual(3,prefs.Course);
            client.Receive("gone|0|0|");
            Assert.IsFalse(client.Active);
        }

        [TestCase(1_260,900,0)]
        [TestCase(700,1_350,0)]
        [TestCase(1_850,900,1)]
        public void PhoneOffersStayInTheMenuUntilTheUserAccepts(int width,int height,int language)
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
                peer.Receive("ok|1|1|P"+MobileProfile.Pack(new Preferences()));
                Draw("review");Assert.AreEqual(Op.PhoneDecline,Draw("",-1));
                Assert.AreEqual(Op.PhoneApply,Draw("",1));
                peer.Resolve(false);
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
