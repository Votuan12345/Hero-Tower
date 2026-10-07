using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Shared;

namespace HeroTower.Relic
{
    // Đếm mechanic còn lại trên map đang mở. Mỗi map chỉ chứa 1 phase nên không cần phaseIndex
    // (phase kế quét tĩnh bằng PhaseContentScanner).
    public class MapContentTracker
    {
        private const int BitCount = 5;

        private readonly Dictionary<object, RelicMechanic> _entries = new();
        private readonly int[] _counts = new int[BitCount];

        public void Register(object key, RelicMechanic mechanics)
        {
            if (key == null) return;

            Unregister(key);
            if (mechanics == RelicMechanic.None) return;

            _entries[key] = mechanics;
            AddCounts(mechanics, 1);
        }

        public void Unregister(object key)
        {
            if (key == null) return;
            if (!_entries.TryGetValue(key, out var mechanics)) return;

            _entries.Remove(key);
            AddCounts(mechanics, -1);
        }

        public RelicMechanic GetAvailable()
        {
            var result = RelicMechanic.None;
            for (int i = 0; i < BitCount; i++)
            {
                if (_counts[i] > 0)
                    result |= (RelicMechanic)(1 << i);
            }

            return result;
        }

        public void Clear()
        {
            _entries.Clear();
            for (int i = 0; i < BitCount; i++)
                _counts[i] = 0;
        }

        private void AddCounts(RelicMechanic mechanics, int delta)
        {
            for (int i = 0; i < BitCount; i++)
            {
                if (((int)mechanics & (1 << i)) != 0)
                    _counts[i] += delta;
            }
        }
    }

    public static class RelicMechanicClassifier
    {
        // Lõi theo data — dùng chung cho entity runtime và quét tĩnh config phase kế.
        public static RelicMechanic Classify(EntityDataSO data, ItemType effectiveType, bool requireRewardedAd)
        {
            switch (data)
            {
                case BomberDataSO:
                    return RelicMechanic.Enemy | RelicMechanic.Bomb;
                case EnemyDataSO:
                    return RelicMechanic.Enemy;
                case ItemDataSO item:
                    return ClassifyItem(item, effectiveType, requireRewardedAd, IsBombTrapPrefab(item));
                default:
                    return RelicMechanic.None;
            }
        }

        public static RelicMechanic Classify(IMapEntity entity)
        {
            switch (entity)
            {
                case BomberEntity:
                    return RelicMechanic.Enemy | RelicMechanic.Bomb;
                case EnemyEntity:
                    return RelicMechanic.Enemy;
                case ItemEntity item:
                    return ClassifyItem(item.GetData<ItemDataSO>(), item.ItemType, item.RequireRewardedAd,
                        item is TrapEntity { IsBomb: true });
                default:
                    return RelicMechanic.None;
            }
        }

        // Quét tĩnh chỉ đọc được prefab trực tiếp (prefab Addressable = null → không biết là bẫy bom).
        private static bool IsBombTrapPrefab(ItemDataSO data) =>
            data.prefab != null && data.prefab.TryGetComponent<TrapEntity>(out var trap) && trap.IsBomb;

        private static RelicMechanic ClassifyItem(ItemDataSO data, ItemType effectiveType, bool requireRewardedAd, bool isBombTrap)
        {
            if (effectiveType == ItemType.Key)
                return RelicMechanic.None;

            var result = RelicMechanic.None;
            if (effectiveType == ItemType.DeBuff) result |= RelicMechanic.NegativeItem;
            if (effectiveType == ItemType.DeBuff && isBombTrap) result |= RelicMechanic.Bomb;
            if (data != null && data.IsWeapon) result |= RelicMechanic.Weapon;
            if (!requireRewardedAd) result |= RelicMechanic.Item;

            return result;
        }
    }
}
