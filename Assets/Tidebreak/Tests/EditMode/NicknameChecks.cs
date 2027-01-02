using System;
using NUnit.Framework;
using Tidebreak.Net;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class NicknameChecks
    {
        [TestCase("   ", "")]
        [TestCase("夜航_07", "夜航_07")]
        [TestCase("  TIDE  CREW ", "TIDE CREW")]
        [TestCase("SUN.7 · WAKE-2", "SUN.7 · WAKE-2")]
        [TestCase("1234567890ABCDEF", "1234567890ABCDEF")]
        public void PreviewMatchesTheWire(string input,string expected)
        {
            Assert.AreEqual(NameIssue.None,LanNickname.Check(input,out var name));
            Assert.AreEqual(expected,name);
            Assert.AreEqual(name,PilotNames.Clean(name));
        }

        [TestCase("aI4")]
        [TestCase("p1")]
        [TestCase("<b>crew</b>")]
        [TestCase("TIDE@domain")]
        [TestCase("office\\Tide")]
        [TestCase("A\nB")]
        [TestCase("A\u202eB")]
        [TestCase("____")]
        [TestCase("1234567890ABCDEFG")]
        public void InvalidEditsDoNotClearOrReplaceTheSavedName(string text)
        {
            var name=new LanNickname(null);
            name.Begin();name.Insert("JET");
            Assert.IsTrue(name.Commit());
            name.Begin();name.Insert(text);
            Assert.IsFalse(name.Commit());
            Assert.IsTrue(name.Editing);
            name.Cancel();
            Assert.AreEqual("JET",name.Value);
            Assert.IsEmpty(name.Draft);
        }

        [Test]
        public void LocalOnlyChoicePersistsIncludingDeliberatelyBlankAndSurvivesRemoteSettings()
        {
            string key="tb.test.name."+Guid.NewGuid().ToString("N");
            var settings=new Preferences();
            try
            {
                var first=new LanNickname(key);
                Assert.IsFalse(first.Chosen);
                first.Begin();first.Insert("涌浪");
                Assert.IsTrue(first.Commit());
                var next=new LanNickname(key);
                Assert.IsTrue(next.Chosen);
                Assert.AreEqual("涌浪",next.Value);
                string packet=MobileProfile.Pack(settings);
                StringAssert.DoesNotContain(next.Value,packet);
                StringAssert.DoesNotContain(next.Value,JsonUtility.ToJson(settings));
                Assert.IsTrue(MobileProfile.TryRead(packet,out var profile));
                profile.Apply(settings);
                Assert.AreEqual(next.Value,new LanNickname(key).Value);
                next.Begin();next.Replace("");
                Assert.IsTrue(next.Commit());
                var seat=new LanNickname(key);
                Assert.IsTrue(seat.Chosen);
                Assert.IsEmpty(seat.Value);
                PlayerPrefs.SetString(key,"AI5");
                Assert.IsFalse(new LanNickname(key).Chosen);
            }
            finally {PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();}
        }

        [Test]
        public void AKeyboardCanInsertAndDeleteWithinTheName()
        {
            var name=new LanNickname(null);
            name.Begin();name.Insert("瀚海");
            name.Move(1);name.Insert("7");
            Assert.AreEqual("瀚7海",name.Draft);
            name.Erase(true);name.Erase(false);
            Assert.AreEqual("瀚",name.Draft);
            name.SelectAll();name.Insert("夜航");
            Assert.AreEqual("夜航",name.Draft);
            name.Insert("🚤");
            name.Erase(true);
            Assert.AreEqual("夜航",name.Draft);
        }

        [TestCase(1_920,900,false,0)]
        [TestCase(1_260,945,true,1)]
        [TestCase(700,1_210,false,0)]
        public void NameAndCloseStaySeparateOnEachLanPage(int width,int height,bool tablet,int language)
        {
            using var view=new TouchNetworkPanel(width,height,tablet,language);
            float m=width*.5f,b=view.Tap;
            var course=new Course(1);
            var empty=Array.Empty<Listing>();
            foreach(LanRole role in new[]{LanRole.Choose,LanRole.Host,LanRole.Join})
            {
                float rows=174+b+3*((tablet?86:100)+11);
                float panel=role==LanRole.Choose?(width<840?854:762):role==LanRole.Host?
                    tablet?790:878:rows+2*b+69;
                float w=view.Width(role==LanRole.Choose?1_201:role==LanRole.Host?1_206:1_222);
                Op Draw(float dx,bool pending=false)
                {
                    view.Begin(m+w*.5f-dx,(height-panel)*.5f+73);
                    view.Deck.Local(course,"127.0.0.1",false,"","",pending,"",empty,false,false,false,role,"潮汐_07");
                    return view.End();
                }
                Assert.AreEqual(Op.EditName,Draw(211));
                Assert.AreEqual(Op.Back,Draw(63));
                if(role==LanRole.Join) Assert.AreEqual(Op.None,Draw(211,true));
            }
            float top=(height-572)*.5f;
            view.Begin(m+view.Width(1_036)*.5f-211,top+71);
            view.Deck.WebInvitation("invite","",false);
            Assert.AreEqual(Op.EditName,view.End());
            view.Begin(m,top+419+b*.5f);
            view.Deck.WebInvitation("invite","",false);
            Assert.AreEqual(Op.Join,view.End());
            var name=new LanNickname(null);
            name.Begin();name.Replace("航线_07");
            float left=m-view.Width(956)*.5f+43;
            Op Edit(float x,float y,string preview=null)
            {
                view.Begin(x,(height-636)*.5f+y);
                view.Deck.NicknamePanel(name,"",false);
                return view.End(preview);
            }
            Assert.AreEqual(Op.TypeName,Edit(left+66,249,"nickname"));
            Assert.AreEqual(Op.ClearName,Edit(left+66,417));
            Assert.AreEqual(Op.Back,Edit(left+66,541));
            Assert.AreEqual(Op.SaveName,Edit(width-left-88,541));
            name.Replace("P2");
            Assert.AreEqual(Op.None,Edit(width-left-88,541));
            name.Replace("\u3400");
            Assert.AreEqual(NameIssue.MissingGlyph,view.Deck.CheckNickname(name.Draft,out _));
            Assert.AreEqual(Op.None,Edit(width-left-88,541));
            name.Replace("");
            Assert.AreEqual(Op.SaveName,Edit(width-left-88,541));
        }

        [Test]
        public void AClientWithoutNameFieldsStillUsesSeatNumbers()
        {
            var seatGrid=new SeatGrid(3,0);
            var unlabelled=new PilotNames(seatGrid,null);
            Assert.IsNull(unlabelled.Label(0));
            Assert.IsNull(unlabelled.Label(1));
            var room=new Room("142875",Mode.Versus,new Course(0),0);
            var join=new Request {peer=Guid.NewGuid().ToString("N"),code=room.Code,join=true,courseCount=CourseSpec.Count};
            string json=room.Dispatch(JsonUtility.ToJson(join),0);
            var snap=JsonUtility.FromJson<Snapshot>(json);
            snap.names=null;
            using var follower=new Follower("http://127.0.0.1:37691/?join="+room.Code,0);
            follower.Accept(JsonUtility.ToJson(snap),.15);
            Assert.IsNull(follower.Error);
            Assert.IsNull(follower.Roster.Label(1));
            Assert.IsTrue(room.Start());
            Assert.AreEqual("P2",Deck.SeatLabel(room.Run.Race,1));
        }
    }
}
