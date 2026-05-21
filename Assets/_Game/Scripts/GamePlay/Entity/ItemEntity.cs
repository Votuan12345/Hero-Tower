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
        
        public bool AutoCollect     => _itemData?.autoCollect ?? false;

        private ItemDataSO _itemData;
        
        public T GetData<T>() where T : EntityDataSO => _itemData as T;
        
        // ─── Init ────────────────────────────────────────────────────────────────

        public void Initialize(ItemDataSO data, MapNode node, int overriderValue = -1, ItemType? overrideType = null)
        {
            base.Initialize(data);
            _itemData = data;
            _value = overriderValue > 0 ? overriderValue : data.value;
            _type = overrideType ?? data.itemType;
            
            UpdateCurrentPowerText();
            MapController.Current?.RegisterEntity(node, this);
        }
        
        protected override void UpdateCurrentPowerText()
        {
            if(currentPowerText == null) return;
            
            if(Power <= 0) currentPowerText.text = string.Empty;
            else if (currentPowerText != null)
            {
                string txt = string.Empty;

                if (ItemType == ItemType.Multiplier) txt = "x";
                else if (ItemType == ItemType.Buff) txt = "+";
                
                currentPowerText.SetText(ZString.Concat(txt, Power));
            }
        }

        // ─── Collection ──────────────────────────────────────────────────────────
        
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
