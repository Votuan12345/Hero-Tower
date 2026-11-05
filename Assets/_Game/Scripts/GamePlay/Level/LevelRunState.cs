using System;

namespace HeroTower.Level
{
    public enum LevelOutcome
    {
        Playing,
        Won,
        Lost
    }

    public enum LevelLoseReason
    {
        EnemyOrTrap,
        Timeout
    }

    public sealed class LevelRunState
    {
        private const float NotStarted = -1f;

        private float _playStartTime = NotStarted;

        public int ReviveCount { get; private set; }
        public int MaxRevives { get; private set; }
        public bool CanRevive => ReviveCount < MaxRevives;
        public bool HasPendingTreasure { get; private set; }

        public LevelOutcome Outcome { get; private set; }
        public bool IsEnded => Outcome != LevelOutcome.Playing;
        public LevelLoseReason LoseReason { get; private set; }
        public bool PhaseGoalSequenceDone { get; private set; }
        public bool MovementPausedForTimeout { get; private set; }

        public void BeginRun(int maxRevives, bool hasPendingTreasure)
        {
            ReviveCount = 0;
            MaxRevives = maxRevives;
            HasPendingTreasure = hasPendingTreasure;
            _playStartTime = NotStarted;
            BeginPhase();
        }

        public void Clear() => BeginRun(0, false);

        public void BeginPhase()
        {
            Outcome = LevelOutcome.Playing;
            LoseReason = LevelLoseReason.EnemyOrTrap;
            PhaseGoalSequenceDone = false;
            MovementPausedForTimeout = false;
        }

        public bool TryWin()
        {
            if (IsEnded) return false;

            Outcome = LevelOutcome.Won;
            return true;
        }

        public bool TryLose(LevelLoseReason reason)
        {
            if (IsEnded) return false;

            Outcome = LevelOutcome.Lost;
            LoseReason = reason;
            return true;
        }

        public bool TryBeginRevive()
        {
            if (Outcome != LevelOutcome.Lost || !CanRevive) return false;

            ReviveCount++;
            Outcome = LevelOutcome.Playing;
            return true;
        }

        public void MarkTreasurePending() => HasPendingTreasure = true;

        public bool ConsumePendingTreasure()
        {
            var pending = HasPendingTreasure;
            HasPendingTreasure = false;
            return pending;
        }

        public void MarkPhaseGoalSequenceDone() => PhaseGoalSequenceDone = true;

        public void SetMovementPausedForTimeout(bool paused) => MovementPausedForTimeout = paused;

        public bool ConsumeMovementPausedForTimeout()
        {
            var paused = MovementPausedForTimeout;
            MovementPausedForTimeout = false;
            return paused;
        }

        public void MarkPlayStarted(float now)
        {
            if (_playStartTime < 0f)
                _playStartTime = now;
        }

        public long GetPlayDurationSec(float now)
        {
            if (_playStartTime < 0f) return 0;
            return (long)Math.Round(now - _playStartTime);
        }
    }
}
