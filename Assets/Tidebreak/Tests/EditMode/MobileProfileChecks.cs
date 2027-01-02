using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public class MobileProfileChecks
    {
        [Test]
        public void PortableOptionsRoundTripWithoutProgressDisplayOrRecordData()
        {
            var phone=new Preferences {Quality=1,View=2,Muted=true,Music=10,Fx=0,Language=1,Stats=2,
                LessMotion=true,Hint=false,Bearings=BearingMode.Off,Skin=5,Class=2,Reply="private"};
            for(int i=0;i<(int)Effect.Count;i++) phone.GraphicsLevels[i]=Preferences.MaxLevel((Effect)i)+1;
            var text=MobileProfile.Pack(phone);
            StringAssert.IsMatch(@"^M2\.[0-9A-F]{85}$",text);
            phone.GraphicsLevels[0]=0;
            Assert.IsTrue(MobileProfile.TryRead(text,out var saved));
            saved.Quality=4;saved.View=3;saved.Muted=false;
            Assert.IsTrue(MobileProfile.TryRead(saved.Encode(),out var edit));
            var p=new Preferences {Course=5,Event=2,Reply="keep",Chapter=2,StoryDone=true,ChallengesOff=true,
                RaceGhost=true,TrialGhostOff=true,VSync=true,HdrDisabled=true,White=2,Peak=3,Limit=1};
            p.BestStamps[2]=6;
            edit.Apply(p);
            Assert.AreEqual(4,p.Quality);Assert.AreEqual(3,p.View);Assert.IsFalse(p.Muted);
            Assert.AreEqual(10,p.Music);Assert.AreEqual(0,p.Fx);Assert.AreEqual(1,p.Language);
            Assert.AreEqual(2,p.Stats);Assert.IsTrue(p.LessMotion);Assert.IsFalse(p.Hint);
            Assert.AreEqual(BearingMode.Off,p.Bearings);Assert.AreEqual(5,p.Skin);Assert.AreEqual(2,p.Class);
            for(int i=0;i<(int)Effect.Count;i++)
            {
                var e=(Effect)i;
                Assert.AreEqual(e is Effect.Wear or Effect.Smoke?0:Preferences.MaxLevel(e)+1,p.GraphicsLevels[i]);
            }
            Assert.AreEqual(5,p.Course);Assert.AreEqual(2,p.Event);Assert.AreEqual("keep",p.Reply);
            Assert.AreEqual(2,p.Chapter);Assert.AreEqual(6,p.BestStamps[2]);
            Assert.IsTrue(p.StoryDone && p.ChallengesOff && p.RaceGhost && p.TrialGhostOff && p.VSync && p.HdrDisabled);
            Assert.AreEqual(1,p.Limit);Assert.AreEqual(2,p.White);Assert.AreEqual(3,p.Peak);
            p.GraphicsLevels[1]=0;
            Assert.AreEqual(saved.Encode(),edit.Encode());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LegacyImpactOverridesAreAcceptedAndRemovedFromPhoneBackups(bool extended)
        {
            const int header=23;
            var source=new Preferences();
            source.GraphicsLevels[(int)Effect.Heat]=2;
            if(extended) source.GraphicsLevels[(int)Effect.FarShadows]=1;
            string expected=MobileProfile.Pack(source);
            StringAssert.StartsWith(extended?"M2.":"M1.",expected);
            var text=expected.ToCharArray();
            text[header+39]=text[header+40]='1';
            Assert.IsTrue(MobileProfile.TryRead(new string(text),out var profile));
            Assert.AreEqual(expected,profile.Encode());
            var target=new Preferences();
            profile.Apply(target);
            Assert.IsTrue(target.Enabled(Effect.Wear) && target.Enabled(Effect.Smoke));
            Assert.IsFalse(target.Pinned(Effect.Wear) || target.Pinned(Effect.Smoke));
            Assert.IsTrue(target.Enabled(Effect.Heat) && target.Pinned(Effect.Heat));
            Assert.AreEqual(expected,MobileProfile.Pack(target));
            text[header+40]='3';
            Assert.IsFalse(MobileProfile.TryRead(new string(text),out _));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(Race.Master)]
        public void RivalSkillSurvivesPhoneBackup(int level)
        {
            var settings=new Preferences {Class=level};
            string text=MobileProfile.Pack(settings);
            Assert.IsTrue(MobileProfile.TryRead(text,out var backup));
            var restored=new Preferences();
            backup.Apply(restored);
            Assert.AreEqual(level,restored.Class);
            var invalid=text.ToCharArray();
            invalid[14]='4';
            Assert.IsFalse(MobileProfile.TryRead(new string(invalid),out _));
        }

        [Test]
        public void LegacyPhoneSlotsPreserveTheirDistanceAndDefaultTheNewShadowSwitches()
        {
            var p=new Preferences();
            p.GraphicsLevels[(int)Effect.Range]=4;
            string old=MobileProfile.Pack(p);
            StringAssert.IsMatch(@"^M1\.[0-9A-F]{81}$",old);
            Assert.IsTrue(MobileProfile.TryRead(old,out var profile));
            p.ChangeEffect((int)Effect.ShadowBlend);
            string current=MobileProfile.Pack(p);
            StringAssert.StartsWith("M2.",current);
            Assert.IsFalse(MobileProfile.TryRead(current.Substring(0,old.Length),out _));
            Assert.IsFalse(MobileProfile.TryRead(current.Substring(0,current.Length-1)+"3",out _));
            profile.Apply(p);
            Assert.AreEqual(145,Preferences.ShadowMetres(p.Level(Effect.Range)));
            Assert.IsFalse(p.Pinned(Effect.ShadowBlend));
            Assert.AreEqual(old,MobileProfile.Pack(p));
            p.ChangeEffect((int)Effect.Range,1);
            string longer=MobileProfile.Pack(p);
            StringAssert.StartsWith("M2.",longer);
            Assert.IsFalse(MobileProfile.TryRead("M1."+longer.Substring(3,old.Length-3),out _));
        }

        [Test]
        public void LegacyOverridesCanStillFollowThePresetWithoutAnExplicitLevel()
        {
            var source=new Preferences {GraphicsOverrides=8191,GraphicsValues=4097,GraphicsLevels=null};
            Assert.IsTrue(MobileProfile.TryRead(MobileProfile.Pack(source),out var saved));
            var target=new Preferences();
            target.ChangeEffect((int)Effect.Shadows);
            saved.Apply(target);
            Assert.IsTrue(target.Enabled(Effect.Light));
            Assert.IsFalse(target.Enabled(Effect.Shadows));
            Assert.IsTrue(target.Enabled(Effect.Adaptive));
            Assert.AreEqual(0,target.GraphicsLevels[(int)Effect.Shadows]);
            Assert.AreEqual(8191,target.GraphicsOverrides);
            Assert.AreEqual(4097,target.GraphicsValues);
        }

        [Test]
        public void RejectTruncatedUnknownAndOutOfRangeFields()
        {
            string text=MobileProfile.Pack(new Preferences());
            foreach(string bad in new[]{null,"",text.Substring(1),text+"0",text.Replace("M1.","M2."),
                text.Substring(0,3)+"5"+text.Substring(4),text.Substring(0,5)+"2"+text.Substring(6),
                text.Substring(0,19)+"0001"+text.Substring(23),text.Substring(0,15)+"2"+text.Substring(16),
                text.Substring(0,23)+"3"+text.Substring(24),text.Substring(0,83)+"|",text.Substring(0,83)+"F"})
            {
                Assert.IsFalse(MobileProfile.TryRead(bad,out var result));
                Assert.IsNull(result);
            }
        }

        [Test]
        public void ThreeSlotsStaySeparateAndRejectInvalidWrites()
        {
            var previous=new string[3];
            for(int i=0;i<3;i++)
                if(PlayerPrefs.HasKey(MobileProfile.SlotPrefix+i))
                    previous[i]=PlayerPrefs.GetString(MobileProfile.SlotPrefix+i);
            try
            {
                for(int i=0;i<3;i++) MobileProfile.Save(i,MobileProfile.Pack(new Preferences {View=i}));
                MobileProfile.Save(1,"bad");
                MobileProfile.Save(-1,MobileProfile.Load(0));
                Assert.AreEqual("",MobileProfile.Load(-1));
                Assert.AreEqual("",MobileProfile.Load(3));
                for(int i=0;i<3;i++) Assert.AreEqual(MobileProfile.Pack(new Preferences {View=i}),MobileProfile.Load(i));
                PlayerPrefs.SetString(MobileProfile.SlotPrefix+2,"bad");
                Assert.AreEqual("",MobileProfile.Load(2));
            }
            finally
            {
                for(int i=0;i<3;i++)
                    if(previous[i]==null) PlayerPrefs.DeleteKey(MobileProfile.SlotPrefix+i);
                    else PlayerPrefs.SetString(MobileProfile.SlotPrefix+i,previous[i]);
                PlayerPrefs.Save();
            }
        }
    }
}
