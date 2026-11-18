using HeroTower.Pet;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Pet
{
    public class PetCollectionRecordTests
    {
        [Test]
        public void New_IsEmpty()
        {
            var r = new PetCollectionRecord();

            Assert.AreEqual(0, r.OwnedPetIds.Count);
            Assert.AreEqual(string.Empty, r.EquippedPetId);
        }

        [Test]
        public void Unlock_AddsOnce()
        {
            var r = new PetCollectionRecord();

            Assert.IsTrue(r.Unlock("a"));
            Assert.IsFalse(r.Unlock("a"));
            Assert.AreEqual(1, r.OwnedPetIds.Count);
            Assert.IsTrue(r.IsOwned("a"));
        }

        [Test]
        public void Equip_RequiresOwned()
        {
            var r = new PetCollectionRecord();

            Assert.IsFalse(r.Equip("a"));
            Assert.AreEqual(string.Empty, r.EquippedPetId);

            r.Unlock("a");
            Assert.IsTrue(r.Equip("a"));
            Assert.AreEqual("a", r.EquippedPetId);
            Assert.IsFalse(r.Equip("a"));
        }

        [Test]
        public void Unequip_ClearsEquipped()
        {
            var r = new PetCollectionRecord();
            r.Unlock("a");
            r.Equip("a");

            Assert.IsTrue(r.Unequip());
            Assert.AreEqual(string.Empty, r.EquippedPetId);
            Assert.IsFalse(r.Unequip());
        }

        [Test]
        public void ClearDebug_RemovesAll()
        {
            var r = new PetCollectionRecord();
            r.Unlock("a");
            r.Equip("a");

            r.ClearDebug();

            Assert.AreEqual(0, r.OwnedPetIds.Count);
            Assert.AreEqual(string.Empty, r.EquippedPetId);
        }

        [Test]
        public void JsonRoundTrip_KeepsState()
        {
            var r = new PetCollectionRecord();
            r.Unlock("a");
            r.Unlock("b");
            r.Equip("b");

            var loaded = JsonUtility.FromJson<PetCollectionRecord>(JsonUtility.ToJson(r));

            Assert.IsTrue(loaded.IsOwned("a"));
            Assert.IsTrue(loaded.IsOwned("b"));
            Assert.AreEqual("b", loaded.EquippedPetId);
        }

        [Test]
        public void PlayerData_OldSaveWithoutField_HasEmptyRecord()
        {
            var data = JsonUtility.FromJson<PlayerData>("{}");

            Assert.IsNotNull(data.PetCollection);
            Assert.AreEqual(0, data.PetCollection.OwnedPetIds.Count);
            Assert.AreEqual(string.Empty, data.PetCollection.EquippedPetId);
        }
    }
}
