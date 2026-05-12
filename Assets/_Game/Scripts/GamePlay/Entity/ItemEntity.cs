using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Entities
{
    public class ItemEntity : BaseEntity
    {
        public override EntityType EntityType => EntityType.Item;

        /// <summary>
        /// Power của item dưới góc nhìn IMapEntity.
        /// CombatResolver không dùng giá trị này trực tiếp —
        /// nó đọc ItemType và Value riêng để apply đúng cách.
        /// </summary>
        public override int Power => _itemData?.value ?? 0;

        public ItemType ItemType    => _itemData?.itemType ?? ItemType.Buff;
        public int Value            => _itemData?.value ?? 0;

        /// <summary>
        /// Nếu true: tự collect khi player đi qua node (không cần tap).
        /// Hiện tại default = false, đổi trong ItemDataSO nếu cần.
        /// PlayerController sẽ check flag này khi resolve movement.
        /// </summary>
        public bool AutoCollect     => _itemData?.autoCollect ?? false;

        private ItemDataSO _itemData;

        // ─── Init ────────────────────────────────────────────────────────────────

        public void Initialize(ItemDataSO data, MapNode node)
        {
            base.Initialize(data);
            _itemData = data;
            MapController.Current?.RegisterEntity(node, this);
        }

        // ─── Collection ──────────────────────────────────────────────────────────

        /// <summary>
        /// Gọi bởi PlayerController khi player đến node này.
        /// Works cho cả tap-to-collect và auto-collect.
        /// </summary>
        public void Collect()
        {
            if (!IsActive) return;

            EventBus<ItemCollectedEvent>.Raise(new ItemCollectedEvent
            {
                ItemType = _itemData.itemType,
                Value    = _itemData.value,
                NodeId   = OccupiedNode?.NodeId
            });

            OnRemoved();
            PlayCollectEffect();
        }

        private void PlayCollectEffect()
        {
            // TODO: play collect animation/VFX → return to ObjectPool
            gameObject.SetActive(false);
        }
    }
}
