using HeroTower.Level;
using NUnit.Framework;

namespace HeroTower.Tests.Level
{
    public class LevelAttemptRecordTests
    {
        private static LevelAttemptEnd End(LevelAttemptRecord r, LevelAttemptResult resultIfNotLost)
        {
            Assert.IsTrue(r.TryEndAttempt(resultIfNotLost, out var end));
            return end;
        }

        [Test]
        public void FirstAttempt_PlayIndexOne_LoseIndexZero()
        {
            var r = new LevelAttemptRecord();

            var start = r.BeginAttempt(4);

            Assert.AreEqual(4, start.LevelId);
            Assert.AreEqual(1, start.PlayIndex);
            Assert.AreEqual(0, start.LoseIndex);
            Assert.IsTrue(r.HasActiveAttempt);
        }

        [Test]
        public void LoseThenRestart_EndLoseIndexOne_NextStartLoseIndexOne()
        {
            var r = new LevelAttemptRecord();
            r.BeginAttempt(2);
            r.MarkLost(LevelLoseReason.Timeout);

            var end = End(r, LevelAttemptResult.Quit);
            var start = r.BeginAttempt(2);

            Assert.AreEqual(LevelAttemptResult.Lose, end.Result);
            Assert.AreEqual(LevelLoseReason.Timeout, end.LoseReason);
            Assert.AreEqual(1, end.LoseIndex);
            Assert.AreEqual(2, start.PlayIndex);
            Assert.AreEqual(1, start.LoseIndex);
        }

        [Test]
        public void Quit_DoesNotIncreaseLoseIndex()
        {
            var r = new LevelAttemptRecord();
            r.BeginAttempt(0);

            var end = End(r, LevelAttemptResult.Quit);
            var start = r.BeginAttempt(0);

            Assert.AreEqual(LevelAttemptResult.Quit, end.Result);
            Assert.AreEqual(0, end.LoseIndex);
            Assert.AreEqual(0, start.LoseIndex);
            Assert.AreEqual(2, start.PlayIndex);
        }

        [Test]
        public void Revive_CountsAndClearsLost_WinAfterRevive()
        {
            var r = new LevelAttemptRecord();
            r.BeginAttempt(0);
            r.MarkLost(LevelLoseReason.EnemyOrTrap);
            r.MarkRevived();
            r.MarkLost(LevelLoseReason.EnemyOrTrap);
            r.MarkRevived();

            var end = End(r, LevelAttemptResult.Win);

            Assert.AreEqual(LevelAttemptResult.Win, end.Result);
            Assert.AreEqual(2, end.ReviveCount);
            Assert.AreEqual(0, end.LoseIndex);
        }

        [Test]
        public void NewLevel_ResetsCounters()
        {
            var r = new LevelAttemptRecord();
            r.BeginAttempt(0);
            r.MarkLost(LevelLoseReason.EnemyOrTrap);
            End(r, LevelAttemptResult.Quit);
            r.BeginAttempt(0);
            End(r, LevelAttemptResult.Win);

            var start = r.BeginAttempt(1);

            Assert.AreEqual(1, start.LevelId);
            Assert.AreEqual(1, start.PlayIndex);
            Assert.AreEqual(0, start.LoseIndex);
        }

        [Test]
        public void InterruptedAttempt_Playing_EndsAsExit()
        {
            var r = new LevelAttemptRecord();
            r.BeginAttempt(3);
            r.MarkLost(LevelLoseReason.EnemyOrTrap);
            r.MarkRevived();

            var end = End(r, LevelAttemptResult.Exit);

            Assert.AreEqual(LevelAttemptResult.Exit, end.Result);
            Assert.AreEqual(3, end.LevelId);
            Assert.AreEqual(1, end.ReviveCount);
            Assert.AreEqual(0, end.LoseIndex);
        }

        [Test]
        public void InterruptedAttempt_OnLosePopup_EndsAsLose()
        {
            var r = new LevelAttemptRecord();
            r.BeginAttempt(3);
            r.MarkLost(LevelLoseReason.EnemyOrTrap);

            var end = End(r, LevelAttemptResult.Exit);

            Assert.AreEqual(LevelAttemptResult.Lose, end.Result);
            Assert.AreEqual(1, end.LoseIndex);
        }

        [Test]
        public void EndWithoutActiveAttempt_ReturnsFalse_AndEndsOnlyOnce()
        {
            var r = new LevelAttemptRecord();
            Assert.IsFalse(r.TryEndAttempt(LevelAttemptResult.Quit, out _));

            r.BeginAttempt(0);
            End(r, LevelAttemptResult.Win);

            Assert.IsFalse(r.TryEndAttempt(LevelAttemptResult.Quit, out _));
            Assert.IsFalse(r.HasActiveAttempt);
        }

        [Test]
        public void MarkLostOrRevived_WithoutActiveAttempt_Ignored()
        {
            var r = new LevelAttemptRecord();
            r.MarkLost(LevelLoseReason.Timeout);
            r.MarkRevived();

            var start = r.BeginAttempt(0);
            var end = End(r, LevelAttemptResult.Win);

            Assert.AreEqual(0, start.LoseIndex);
            Assert.AreEqual(0, end.ReviveCount);
        }
    }
}
