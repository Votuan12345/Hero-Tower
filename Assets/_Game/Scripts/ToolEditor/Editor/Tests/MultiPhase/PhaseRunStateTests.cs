using System.Collections.Generic;
using HeroTower.Level;
using HeroTower.Shared;
using NUnit.Framework;
using UnityEngine;

namespace HeroTower.Tests.MultiPhase
{
    public class PhaseRunStateTests
    {
        private static LevelConfigSO Cfg(params LevelConfigSO[] next)
        {
            var c = ScriptableObject.CreateInstance<LevelConfigSO>();
            c.nextPhases = new List<LevelConfigSO>(next);
            return c;
        }

        [Test]
        public void NormalLevel_IsSinglePhase()
        {
            var s = new PhaseRunState(Cfg());
            Assert.AreEqual(1, s.PhaseCount); Assert.IsTrue(s.IsLastPhase); Assert.IsFalse(s.IsMultiPhase);
            Assert.IsNull(s.NextConfig); Assert.IsFalse(s.TryCompletePhase());
        }

        [Test]
        public void TwoNextPhases_MakeThreePhases_NullSkipped()
        {
            var p2 = Cfg(); var p3 = Cfg();
            var s = new PhaseRunState(Cfg(p2, null, p3));
            Assert.AreEqual(3, s.PhaseCount); Assert.AreSame(p2, s.NextConfig);
        }

        [Test]
        public void CompleteBeginEnter_AdvancesAndResetsFlags()
        {
            var p2 = Cfg(); var s = new PhaseRunState(Cfg(p2));
            Assert.IsFalse(s.TryBeginTransition(), "chưa completed");
            Assert.IsTrue(s.TryCompletePhase()); Assert.IsFalse(s.TryCompletePhase());
            Assert.IsTrue(s.TryBeginTransition()); Assert.IsFalse(s.TryBeginTransition(), "đang transition");
            s.EnterNextPhase();
            Assert.AreEqual(1, s.CurrentPhaseIndex); Assert.AreSame(p2, s.CurrentConfig);
            Assert.IsFalse(s.IsPhaseCompleted); Assert.IsFalse(s.IsTransitioning); Assert.IsTrue(s.IsLastPhase);
            s.EnterNextPhase();
            Assert.AreEqual(1, s.CurrentPhaseIndex, "không vượt phase cuối");
        }

        [Test]
        public void CancelTransition_AllowsBeginAgain_IndexUnchanged()
        {
            var s = new PhaseRunState(Cfg(Cfg()));
            s.TryCompletePhase(); s.TryBeginTransition(); s.CancelTransition();
            Assert.AreEqual(0, s.CurrentPhaseIndex); Assert.IsTrue(s.TryBeginTransition());
        }

        [Test]
        public void OnlyRootNextPhasesRead()
        {
            var nested = Cfg(Cfg());
            var s = new PhaseRunState(Cfg(nested));
            Assert.AreEqual(2, s.PhaseCount);
        }

        [Test]
        public void IsRescueLevel_TrueWhenAnyPhaseIsSaveTheGirl()
        {
            var last = Cfg(); last.levelType = LevelType.SaveTheGirl;
            Assert.IsTrue(new PhaseRunState(Cfg(Cfg(), last)).IsRescueLevel);
            Assert.IsFalse(new PhaseRunState(Cfg(Cfg())).IsRescueLevel);
        }
    }
}
