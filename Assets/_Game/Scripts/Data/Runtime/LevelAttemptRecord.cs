using System;
using UnityEngine;

namespace HeroTower.Level
{
    public enum LevelAttemptResult
    {
        Win,
        Lose,
        Quit,
        Exit
    }

    public readonly struct LevelAttemptStart
    {
        public readonly int LevelId;
        public readonly int PlayIndex;
        public readonly int LoseIndex;

        public LevelAttemptStart(int levelId, int playIndex, int loseIndex)
        {
            LevelId = levelId;
            PlayIndex = playIndex;
            LoseIndex = loseIndex;
        }
    }

    public readonly struct LevelAttemptEnd
    {
        public readonly int LevelId;
        public readonly int LoseIndex;
        public readonly LevelAttemptResult Result;
        public readonly int ReviveCount;
        public readonly LevelLoseReason LoseReason;

        public LevelAttemptEnd(int levelId, int loseIndex, LevelAttemptResult result, int reviveCount,
            LevelLoseReason loseReason)
        {
            LevelId = levelId;
            LoseIndex = loseIndex;
            Result = result;
            ReviveCount = reviveCount;
            LoseReason = loseReason;
        }
    }

    // Đếm lượt chơi của level đang chơi dở (game chỉ đi tiến nên chỉ cần 1 level).
    // Lượt chơi còn mở khi app bị kill được kết thúc ở lần bắt đầu level kế tiếp.
    [Serializable]
    public class LevelAttemptRecord
    {
        [SerializeField] private int trackedLevelId;
        [SerializeField] private int playCount;
        [SerializeField] private int loseCount;

        [SerializeField] private bool hasActiveAttempt;
        [SerializeField] private bool isActiveAttemptLost;
        [SerializeField] private LevelLoseReason activeLoseReason;
        [SerializeField] private int activeReviveCount;

        public bool HasActiveAttempt => hasActiveAttempt;

        public LevelAttemptStart BeginAttempt(int levelId)
        {
            if (playCount == 0 || trackedLevelId != levelId)
            {
                trackedLevelId = levelId;
                playCount = 0;
                loseCount = 0;
            }

            playCount++;
            hasActiveAttempt = true;
            isActiveAttemptLost = false;
            activeLoseReason = LevelLoseReason.EnemyOrTrap;
            activeReviveCount = 0;

            return new LevelAttemptStart(trackedLevelId, playCount, loseCount);
        }

        public void MarkLost(LevelLoseReason reason)
        {
            if (!hasActiveAttempt) return;

            isActiveAttemptLost = true;
            activeLoseReason = reason;
        }

        public void MarkRevived()
        {
            if (!hasActiveAttempt) return;

            isActiveAttemptLost = false;
            activeReviveCount++;
        }

        // Đang ở trạng thái thua (popup Lose) thì luôn kết thúc là Lose, bất kể resultIfNotLost.
        public bool TryEndAttempt(LevelAttemptResult resultIfNotLost, out LevelAttemptEnd end)
        {
            if (!hasActiveAttempt)
            {
                end = default;
                return false;
            }

            var result = isActiveAttemptLost ? LevelAttemptResult.Lose : resultIfNotLost;
            if (result == LevelAttemptResult.Lose)
                loseCount++;

            hasActiveAttempt = false;
            isActiveAttemptLost = false;

            end = new LevelAttemptEnd(trackedLevelId, loseCount, result, activeReviveCount, activeLoseReason);
            return true;
        }
    }
}
