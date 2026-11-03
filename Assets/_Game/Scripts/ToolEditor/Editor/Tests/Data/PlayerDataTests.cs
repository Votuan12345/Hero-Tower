using System;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Data
{
    public class PlayerDataTests
    {
        [Test]
        public void CompleteTutorial_EachId_OnlyThatIdDone()
        {
            foreach (TutorialId id in Enum.GetValues(typeof(TutorialId)))
            {
                var d = new PlayerData();
                d.CompleteTutorial(id);

                foreach (TutorialId other in Enum.GetValues(typeof(TutorialId)))
                    Assert.AreEqual(other == id, d.IsTutorialDone(other), $"Complete {id} → check {other}");
            }
        }

        [Test]
        public void IsTutorialDone_ReadsLegacyJsonField()
        {
            var d = JsonUtility.FromJson<PlayerData>("{\"isLeverTutorialDone\":true}");
            Assert.IsTrue(d.IsTutorialDone(TutorialId.Lever));
            Assert.IsFalse(d.IsTutorialDone(TutorialId.PhaseDoor));
        }

        [Test]
        public void UnknownTutorialId_IsFalseAndNoOp()
        {
            var d = new PlayerData();
            Assert.DoesNotThrow(() => d.CompleteTutorial((TutorialId)99));
            Assert.IsFalse(d.IsTutorialDone((TutorialId)99));
        }

        [Test]
        public void SetVolume_Clamps_AndSyncsOnFlag()
        {
            var d = new PlayerData();
            d.SetSoundVolume(1.5f); d.SetMusicVolume(1.5f);
            Assert.AreEqual(1f, d.SoundVolume); Assert.IsTrue(d.IsSoundOn);
            Assert.AreEqual(1f, d.MusicVolume); Assert.IsTrue(d.IsMusicOn);

            d.SetSoundVolume(-1f); d.SetMusicVolume(-1f);
            Assert.AreEqual(0f, d.SoundVolume); Assert.IsFalse(d.IsSoundOn);
            Assert.AreEqual(0f, d.MusicVolume); Assert.IsFalse(d.IsMusicOn);
        }

        [Test]
        public void SetVibrate_And_MarkFirstTreasure()
        {
            var d = new PlayerData();
            d.SetVibrate(false);
            Assert.IsFalse(d.IsVibrateOn);

            d.MarkFirstTreasurePopupDone();
            Assert.IsTrue(d.IsFirstTreasurePopupDone);
        }
    }
}
