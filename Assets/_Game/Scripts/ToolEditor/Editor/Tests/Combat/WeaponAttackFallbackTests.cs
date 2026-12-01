using System.Collections.Generic;
using HeroTower.Entities;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.Combat
{
    public class WeaponAttackFallbackTests
    {
        private WeaponDataSO _weapon;

        [SetUp]
        public void SetUp()
        {
            _weapon = ScriptableObject.CreateInstance<WeaponDataSO>();
            _weapon.attackA = Sequence("a_anim");
            _weapon.attackB = Sequence("b_anim");
            _weapon.attackC = Sequence("c_anim");
            _weapon.attackChest = Sequence();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_weapon);

        private static WeaponAttackSequence Sequence(params string[] anims)
        {
            var sequence = new WeaponAttackSequence { steps = new List<WeaponAttackStep>() };
            foreach (var anim in anims)
                sequence.steps.Add(new WeaponAttackStep { animationName = anim });
            return sequence;
        }

        private string FirstAnim(AttackVariant variant) =>
            _weapon.GetAttackSequence(variant).steps[0].animationName;

        [Test]
        public void Chest_UsesChestWhenFilled()
        {
            _weapon.attackChest = Sequence("chest_anim");
            Assert.AreEqual("chest_anim", FirstAnim(AttackVariant.Chest));
        }

        [Test]
        public void Chest_EmptyFallsBackToC()
        {
            Assert.AreEqual("c_anim", FirstAnim(AttackVariant.Chest));
        }

        [Test]
        public void Chest_AndC_EmptyFallBackToA()
        {
            _weapon.attackC = Sequence();
            Assert.AreEqual("a_anim", FirstAnim(AttackVariant.Chest));
        }

        [Test]
        public void C_EmptyFallsBackToA()
        {
            _weapon.attackC = Sequence();
            Assert.AreEqual("a_anim", FirstAnim(AttackVariant.C));
        }

        [Test]
        public void B_EmptyFallsBackToA()
        {
            _weapon.attackB = Sequence();
            Assert.AreEqual("a_anim", FirstAnim(AttackVariant.B));
        }

        [Test]
        public void Trap_UsesTrapWhenFilled()
        {
            _weapon.attackTrap = Sequence("trap_anim");
            Assert.AreEqual("trap_anim", FirstAnim(AttackVariant.Trap));
        }

        [Test]
        public void Trap_EmptyFallsBackToB()
        {
            _weapon.attackTrap = Sequence();
            Assert.AreEqual("b_anim", FirstAnim(AttackVariant.Trap));
        }

        [Test]
        public void Trap_AndB_EmptyFallBackToA()
        {
            _weapon.attackTrap = Sequence();
            _weapon.attackB = Sequence();
            Assert.AreEqual("a_anim", FirstAnim(AttackVariant.Trap));
        }

        [Test]
        public void A_B_C_FilledReturnThemselves()
        {
            Assert.AreEqual("a_anim", FirstAnim(AttackVariant.A));
            Assert.AreEqual("b_anim", FirstAnim(AttackVariant.B));
            Assert.AreEqual("c_anim", FirstAnim(AttackVariant.C));
        }
    }
}
