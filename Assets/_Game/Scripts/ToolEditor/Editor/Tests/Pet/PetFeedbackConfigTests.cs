using HeroTower.Pet;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Pet
{
    public class PetFeedbackConfigTests
    {
        private FrostFoxPetSO _so;

        [SetUp]
        public void SetUp() => _so = ScriptableObject.CreateInstance<FrostFoxPetSO>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_so);

        [Test]
        public void Gain_PrefixesPlus() => Assert.AreEqual("+10", PetPopupText.Gain(10));

        [Test]
        public void Loss_PrefixesMinus() => Assert.AreEqual("-5", PetPopupText.Loss(5));

        [Test]
        public void GetFeedback_MapsRoles()
        {
            Assert.AreSame(_so.skillFeedback, _so.GetFeedback(PetAnimRole.Skill));
            Assert.AreSame(_so.protectFeedback, _so.GetFeedback(PetAnimRole.Protect));
            Assert.AreSame(_so.attackFeedback, _so.GetFeedback(PetAnimRole.Attack));
            Assert.AreSame(_so.reviveFeedback, _so.GetFeedback(PetAnimRole.Revive));
            Assert.IsNull(_so.GetFeedback(PetAnimRole.Idle));
            Assert.IsNull(_so.GetFeedback(PetAnimRole.Move));
            Assert.IsNull(_so.GetFeedback(PetAnimRole.Win));
            Assert.IsNull(_so.GetFeedback(PetAnimRole.IdleExtra));
        }

        [Test]
        public void NewFeedback_Defaults()
        {
            var f = new PetMomentFeedback();

            Assert.AreEqual("hit", f.hitEvent);
            Assert.AreEqual(0.3f, f.fallbackHitDelay, 1e-5f);
            Assert.IsFalse(f.vibrate);
            Assert.AreEqual(CameraShakeType.None, f.cameraShake);
        }

        [Test]
        public void OldAsset_GetsDefaults()
        {
            JsonUtility.FromJsonOverwrite("{}", _so);

            Assert.IsNotNull(_so.skillFeedback);
            Assert.AreEqual("hit", _so.skillFeedback.hitEvent);
            Assert.AreEqual(0.3f, _so.skillFeedback.fallbackHitDelay, 1e-5f);
        }
    }
}
