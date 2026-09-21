using System;
using System.Collections.Generic;

namespace HeroTower.Entities
{
    /// <summary>
    /// Đếm các trigger id đã fire cho 1 target ILeverTriggerable.
    /// Hỗ trợ cả 1:1 và N:1 (nhiều Lever cùng yêu cầu) mà không cần
    /// target tự viết logic đếm.
    /// </summary>
    public sealed class LeverTriggerGroup
    {
        private readonly HashSet<int> _requiredIds;
        private readonly HashSet<int> _firedIds = new();

        public bool IsSatisfied { get; private set; }

        public LeverTriggerGroup(IEnumerable<int> requiredIds)
        {
            _requiredIds = new HashSet<int>(requiredIds ?? Array.Empty<int>());
        }

        /// <summary>Trả về true CHỈ ở lần gọi khiến group vừa đủ điều kiện.</summary>
        public bool RegisterActivation(int triggerId)
        {
            if (IsSatisfied || !_requiredIds.Contains(triggerId))
                return false;

            _firedIds.Add(triggerId);
            if (_firedIds.Count < _requiredIds.Count)
                return false;

            IsSatisfied = true;
            return true;
        }

        /// <summary>Peek thuần, không mutate state — biết trước 1 trigger CÓ làm group đủ điều kiện hay không.</summary>
        public bool WouldSatisfy(int triggerId)
        {
            if (IsSatisfied || !_requiredIds.Contains(triggerId))
                return false;

            var firedCount = _firedIds.Contains(triggerId) ? _firedIds.Count : _firedIds.Count + 1;
            return firedCount >= _requiredIds.Count;
        }
    }
}