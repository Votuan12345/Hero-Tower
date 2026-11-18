using System;
using System.Text.RegularExpressions;
using HeroTower.Pet;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HeroTower.Tests.Pet
{
    public class PetHitGateTests
    {
        private int _count;
        private PetHitGate NewGate() => new(() => _count++);

        [SetUp]
        public void SetUp() => _count = 0;

        [Test]
        public void Trigger_FiresOnce()
        {
            var gate = NewGate();

            gate.Trigger();

            Assert.AreEqual(1, _count);
            Assert.IsTrue(gate.HasFired);
        }

        [Test]
        public void HitGate_SecondTriggerIgnored()
        {
            var gate = NewGate();

            gate.Trigger();
            gate.Trigger();

            Assert.AreEqual(1, _count);
        }

        [Test]
        public void Finish_NotFired_Fires()
        {
            NewGate().Finish(cancelled: false);

            Assert.AreEqual(1, _count);
        }

        [Test]
        public void Finish_AfterTrigger_DoesNotRefire()
        {
            var gate = NewGate();

            gate.Trigger();
            gate.Finish(cancelled: false);

            Assert.AreEqual(1, _count);
        }

        [Test]
        public void Trigger_CallbackThrows_LogsAndDoesNotThrow()
        {
            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            var gate = new PetHitGate(() => throw new InvalidOperationException("boom"));

            Assert.DoesNotThrow(gate.Trigger);
            Assert.IsTrue(gate.HasFired);
        }

        [Test]
        public void PopupDelays_StaggerByInterval()
        {
            CollectionAssert.AreEqual(new[] { 0f, 0.12f, 0.24f }, PetPopupText.StaggerDelays(3, 0.12f));
            Assert.AreEqual(0, PetPopupText.StaggerDelays(0, 0.12f).Length);
        }

        [Test]
        public void Finish_Cancelled_DoesNotFire()
        {
            NewGate().Finish(cancelled: true);

            Assert.AreEqual(0, _count);
        }
    }
}
