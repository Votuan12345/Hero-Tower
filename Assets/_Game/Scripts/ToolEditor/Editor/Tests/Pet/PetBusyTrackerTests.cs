using System;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Pet;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HeroTower.Tests.Pet
{
    public class PetBusyTrackerTests
    {
        [Test]
        public void BeginThenEnd_NotBusy()
        {
            var t = new PetBusyTracker();

            var g = t.Begin();
            Assert.IsTrue(t.IsBusy);

            t.End(g);
            Assert.IsFalse(t.IsBusy);
        }

        [Test]
        public void StaleEndAfterReset_DoesNotEndNewRunWork()
        {
            var t = new PetBusyTracker();
            var oldRun = t.Begin();

            t.Reset();
            var newRun = t.Begin();
            t.End(oldRun);

            Assert.IsTrue(t.IsBusy);
            t.End(newRun);
            Assert.IsFalse(t.IsBusy);
        }

        [Test]
        public void StaleEndAfterReset_NeverGoesNegative()
        {
            var t = new PetBusyTracker();
            var oldRun = t.Begin();

            t.Reset();
            t.End(oldRun);
            var g = t.Begin();

            Assert.IsTrue(t.IsBusy);
            t.End(g);
            Assert.IsFalse(t.IsBusy);
        }

        [Test]
        public void SafeRun_SwallowsAndLogsException()
        {
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            var task = PetSafeRun.RunAsync(() => throw new InvalidOperationException("boom"));

            Assert.DoesNotThrow(() => task.GetAwaiter().GetResult());
        }

        [Test]
        public void SafeRun_PropagatesCancellation()
        {
            var task = PetSafeRun.RunAsync(() => throw new OperationCanceledException());

            Assert.Throws<OperationCanceledException>(() => task.GetAwaiter().GetResult());
        }
    }
}
