using Cysharp.Text;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Entities
{
    public class ItemEntity : BaseEntity
    {
        protected int _value;
        protected ItemType _type;
        
        public override EntityType EntityType => EntityType.Item;
        public override int Power => _value;

        public ItemType ItemType    => _type;
        public int Value            => _value;
        public bool RequireRewardedAd { get; private set; }
        
        public bool AutoCollect     => _itemData?.autoCollect ?? false;

        private ItemDataSO _itemData;
        
        public T GetData<T>() where T : EntityDataSO => _itemData as T;
        
        // ─── Init ────────────────────────────────────────────────────────────────

        public void Initialize(ItemDataSO data, MapNode node, int overriderValue = -1, ItemType? overrideType = null,
            bool requireRewardedAd = false)
        {
            base.Initialize(data);
            _itemData = data;
            _value = overriderValue > 0 ? overriderValue : data.value;
            _type = overrideType ?? data.itemType;
            RequireRewardedAd = requireRewardedAd;
            
            UpdateCurrentPowerText();
            MapController.Current?.RegisterEntity(node, this);
        }
        
        protected override void UpdateCurrentPowerText()
        {
            if(_powerDisplay == null) return;

            if (Power <= 0)
            {
                _powerDisplay.Show(string.Empty);
                return;
            }
            
            string txt = string.Empty;

            if (ItemType == ItemType.Multiplier) txt = "x";
            else if (ItemType == ItemType.Buff) txt = "+";
                
            _powerDisplay.Show(ZString.Concat(txt, Power));
        }

        // ─── Collection ──────────────────────────────────────────────────────────
        
        public void Collect()
        {
            if (!IsActive) return;

            EventBus<ItemCollectedEvent>.Raise(new ItemCollectedEvent
            {
                ItemType = _type,
                Value    = _value,
                NodeId   = OccupiedNode?.NodeId
            });

            OnRemoved();
            PlayCollectEffect();
        }

        private void PlayCollectEffect()
        {
            // TODO: play collect animation/VFX → return to ObjectPool
            RequestDespawn();
        }
    }
}
