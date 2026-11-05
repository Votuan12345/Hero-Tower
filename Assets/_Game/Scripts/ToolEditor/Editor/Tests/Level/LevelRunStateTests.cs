using HeroTower.Level;
using NUnit.Framework;

namespace HeroTower.Tests.Level
{
    public class LevelRunStateTests
    {
        private static LevelRunState Lost(int maxRevives = 3)
        {
            var s = new LevelRunState();
            s.BeginRun(maxRevives, false);
            s.TryLose(LevelLoseReason.EnemyOrTrap);
            return s;
        }

        [Test]
        public void New_IsPlayingNoRevives()
        {
            var s = new LevelRunState();
            Assert.AreEqual(LevelOutcome.Playing, s.Outcome);
            Assert.IsFalse(s.IsEnded);
            Assert.AreEqual(0, s.MaxRevives);
            Assert.IsFalse(s.CanRevive);
        }

        [Test]
        public void BeginRun_ResetsRunAndPhase()
        {
            var s = new LevelRunState();
            s.BeginRun(1, false);
            s.TryLose(LevelLoseReason.Timeout);
            s.TryBeginRevive();
            s.MarkTreasurePending();
            s.MarkPlayStarted(5f);

            s.BeginRun(3, false);

            Assert.AreEqual(LevelOutcome.Playing, s.Outcome);
            Assert.AreEqual(LevelLoseReason.EnemyOrTrap, s.LoseReason);
            Assert.AreEqual(0, s.ReviveCount);
            Assert.AreEqual(3, s.MaxRevives);
            Assert.IsFalse(s.HasPendingTreasure);
            Assert.AreEqual(0, s.GetPlayDurationSec(10f));
        }

        [Test]
        public void BeginRun_TreasureFlag()
        {
            var s = new LevelRunState();
            s.BeginRun(3, true);
            Assert.IsTrue(s.HasPendingTreasure);
        }

        [Test]
        public void TryWin_OnlyOnce()
        {
            var s = new LevelRunState();
            Assert.IsTrue(s.TryWin());
            Assert.IsFalse(s.TryWin());
            Assert.AreEqual(LevelOutcome.Won, s.Outcome);
            Assert.IsTrue(s.IsEnded);
        }

        [Test]
        public void TryLose_SetsReason()
        {
            var s = new LevelRunState();
            Assert.IsTrue(s.TryLose(LevelLoseReason.Timeout));
            Assert.AreEqual(LevelLoseReason.Timeout, s.LoseReason);
            Assert.AreEqual(LevelOutcome.Lost, s.Outcome);
        }

        [Test]
        public void TryLose_AfterWin_False()
        {
            var s = new LevelRunState();
            s.TryWin();
            Assert.IsFalse(s.TryLose(LevelLoseReason.EnemyOrTrap));
            Assert.AreEqual(LevelOutcome.Won, s.Outcome);
        }

        [Test]
        public void TryWin_AfterLose_False()
        {
            var s = Lost();
            Assert.IsFalse(s.TryWin());
            Assert.AreEqual(LevelOutcome.Lost, s.Outcome);
        }

        [Test]
        public void TryLose_Twice_KeepsFirstReason()
        {
            var s = new LevelRunState();
            s.TryLose(LevelLoseReason.EnemyOrTrap);
            Assert.IsFalse(s.TryLose(LevelLoseReason.Timeout));
            Assert.AreEqual(LevelLoseReason.EnemyOrTrap, s.LoseReason);
        }

        [Test]
        public void TryBeginRevive_WhilePlaying_False()
        {
            var s = new LevelRunState();
            s.BeginRun(3, false);
            Assert.IsFalse(s.TryBeginRevive());
            Assert.AreEqual(0, s.ReviveCount);
        }

        [Test]
        public void TryBeginRevive_AfterLose_ReturnsToPlaying()
        {
            var s = Lost(2);
            Assert.IsTrue(s.TryBeginRevive());
            Assert.AreEqual(LevelOutcome.Playing, s.Outcome);
            Assert.AreEqual(1, s.ReviveCount);
        }

        [Test]
        public void TryBeginRevive_NoRevivesLeft_False()
        {
            var s = Lost(1);
            s.TryBeginRevive();
            s.TryLose(LevelLoseReason.EnemyOrTrap);

            Assert.IsFalse(s.CanRevive);
            Assert.IsFalse(s.TryBeginRevive());
            Assert.AreEqual(LevelOutcome.Lost, s.Outcome);
            Assert.AreEqual(1, s.ReviveCount);
        }

        [Test]
        public void TryBeginRevive_Twice_CountsOnce()
        {
            var s = Lost();
            Assert.IsTrue(s.TryBeginRevive());
            Assert.IsFalse(s.TryBeginRevive());
            Assert.AreEqual(1, s.ReviveCount);
        }

        [Test]
        public void BeginPhase_ResetsPhaseData()
        {
            var s = new LevelRunState();
            s.BeginRun(3, false);
            s.TryLose(LevelLoseReason.Timeout);
            s.MarkPhaseGoalSequenceDone();
            s.SetMovementPausedForTimeout(true);

            s.BeginPhase();

            Assert.AreEqual(LevelOutcome.Playing, s.Outcome);
            Assert.AreEqual(LevelLoseReason.EnemyOrTrap, s.LoseReason);
            Assert.IsFalse(s.PhaseGoalSequenceDone);
            Assert.IsFalse(s.MovementPausedForTimeout);
        }

        [Test]
        public void BeginPhase_KeepsRunData()
        {
            var s = new LevelRunState();
            s.BeginRun(3, true);
            s.MarkPlayStarted(1f);
            s.TryLose(LevelLoseReason.EnemyOrTrap);
            s.TryBeginRevive();

            s.BeginPhase();

            Assert.AreEqual(1, s.ReviveCount);
            Assert.AreEqual(3, s.MaxRevives);
            Assert.IsTrue(s.HasPendingTreasure);
            Assert.AreEqual(3, s.GetPlayDurationSec(4f));
        }

        [Test]
        public void Clear_ResetsAll()
        {
            var s = Lost();
            s.MarkTreasurePending();
            s.MarkPlayStarted(1f);

            s.Clear();

            Assert.AreEqual(LevelOutcome.Playing, s.Outcome);
            Assert.AreEqual(0, s.ReviveCount);
            Assert.AreEqual(0, s.MaxRevives);
            Assert.IsFalse(s.HasPendingTreasure);
            Assert.AreEqual(0, s.GetPlayDurationSec(10f));
        }

        [Test]
        public void ConsumePendingTreasure_ClearsAfterRead()
        {
            var s = new LevelRunState();
            s.MarkTreasurePending();
            Assert.IsTrue(s.ConsumePendingTreasure());
            Assert.IsFalse(s.ConsumePendingTreasure());
            Assert.IsFalse(s.HasPendingTreasure);
        }

        [Test]
        public void ConsumeMovementPausedForTimeout_ClearsAfterRead()
        {
            var s = new LevelRunState();
            s.SetMovementPausedForTimeout(true);
            Assert.IsTrue(s.MovementPausedForTimeout);
            Assert.IsTrue(s.ConsumeMovementPausedForTimeout());
            Assert.IsFalse(s.ConsumeMovementPausedForTimeout());
        }

        [Test]
        public void MarkPlayStarted_OnlyFirstCall()
        {
            var s = new LevelRunState();
            s.MarkPlayStarted(2f);
            s.MarkPlayStarted(8f);
            Assert.AreEqual(10, s.GetPlayDurationSec(12f));
        }

        [Test]
        public void GetPlayDurationSec_Rounds()
        {
            var s = new LevelRunState();
            s.MarkPlayStarted(0f);
            Assert.AreEqual(3, s.GetPlayDurationSec(2.6f));
        }
    }
}
