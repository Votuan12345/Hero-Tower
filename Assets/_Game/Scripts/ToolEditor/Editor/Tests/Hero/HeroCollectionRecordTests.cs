using HeroTower.Hero;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Hero
{
    public class HeroCollectionRecordTests
    {
        [Test]
        public void NewRecord_EquippedIsEmpty()
        {
            var r = new HeroCollectionRecord();
            Assert.AreEqual(0, r.OwnedHeroIds.Count);
            Assert.AreEqual(string.Empty, r.EquippedHeroId);
        }

        [Test]
        public void Unlock_AddsOnce()
        {
            var r = new HeroCollectionRecord();
            Assert.IsTrue(r.Unlock("Chrono_knight"));
            Assert.IsFalse(r.Unlock("Chrono_knight"));
            Assert.AreEqual(1, r.OwnedHeroIds.Count);
            Assert.IsTrue(r.IsOwned("Chrono_knight"));
        }

        [Test]
        public void Unlock_EmptyId_Fails() => Assert.IsFalse(new HeroCollectionRecord().Unlock(""));

        [Test]
        public void Equip_NotOwned_Fails()
        {
            var r = new HeroCollectionRecord();
            Assert.IsFalse(r.Equip("Chrono_knight"));
            Assert.AreEqual(string.Empty, r.EquippedHeroId);
        }

        [Test]
        public void Equip_Owned_Succeeds()
        {
            var r = new HeroCollectionRecord();
            r.Unlock("Chrono_knight");
            Assert.IsTrue(r.Equip("Chrono_knight"));
            Assert.AreEqual("Chrono_knight", r.EquippedHeroId);
            Assert.IsFalse(r.Equip("Chrono_knight"));
        }

        [Test]
        public void UseDefault_ClearsEquipped()
        {
            var r = new HeroCollectionRecord();
            r.Unlock("Chrono_knight");
            r.Equip("Chrono_knight");
            Assert.IsTrue(r.UseDefault());
            Assert.AreEqual(string.Empty, r.EquippedHeroId);
            Assert.IsFalse(r.UseDefault());
        }

        [Test]
        public void ClearDebug_ResetsAll()
        {
            var r = new HeroCollectionRecord();
            r.Unlock("Chrono_knight");
            r.Equip("Chrono_knight");
            r.ClearDebug();
            Assert.AreEqual(0, r.OwnedHeroIds.Count);
            Assert.AreEqual(string.Empty, r.EquippedHeroId);
        }

        [Test]
        public void JsonRoundTrip_KeepsData()
        {
            var r = new HeroCollectionRecord();
            r.Unlock("Chrono_knight");
            r.Equip("Chrono_knight");

            var copy = JsonUtility.FromJson<HeroCollectionRecord>(JsonUtility.ToJson(r));

            Assert.IsTrue(copy.IsOwned("Chrono_knight"));
            Assert.AreEqual("Chrono_knight", copy.EquippedHeroId);
        }

        [Test]
        public void PlayerDataWithoutField_GivesEmptyRecord()
        {
            var data = JsonUtility.FromJson<PlayerData>("{}");
            Assert.IsNotNull(data.HeroCollection);
            Assert.AreEqual(string.Empty, data.HeroCollection.EquippedHeroId);
        }
    }
}
