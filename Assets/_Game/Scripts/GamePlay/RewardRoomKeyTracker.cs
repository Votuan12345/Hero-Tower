using System.Collections.Generic;

namespace HeroTower.Level
{
    public sealed class RewardRoomKeyTracker
    {
        private readonly HashSet<string> _claimedKeys = new();
        private int _cachedLevelId = -1;
        
        public void PrepareForLevel(int progressLevelId)
        {
            if (_cachedLevelId == progressLevelId)
                return;

            _claimedKeys.Clear();
            _cachedLevelId = progressLevelId;
        }

        public bool TryClaim(int levelId, string nodeId, int rewardIndex)
        {
            if (string.IsNullOrWhiteSpace(nodeId) || rewardIndex < 0)
                return false;

            return _claimedKeys.Add(BuildKey(levelId, nodeId, rewardIndex));
        }

        public bool HasClaimed(int levelId, string nodeId, int rewardIndex)
        {
            if (string.IsNullOrWhiteSpace(nodeId) || rewardIndex < 0)
                return false;

            return _claimedKeys.Contains(BuildKey(levelId, nodeId, rewardIndex));
        }

        private static string BuildKey(int levelId, string nodeId, int rewardIndex) =>
            $"{levelId}:{nodeId}:{rewardIndex}";
    }
}