using System.Collections.Generic;
using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEngine;
using EPOOutline;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;

namespace HeroTower.Entities
{
    public class ItemEntity : BaseEntity
    {
        [SerializeField] protected GameObject adsObject;
        [SerializeField] protected SpriteRenderer adsSpriteRenderer;

        protected int _value;
        protected ItemType _type;

        public override EntityType EntityType => EntityType.Item;
        public override int Power => _value;

        public ItemType ItemType => _type;
        public int Value => _value;
        public bool RequireRewardedAd { get; private set; }

        public bool AutoCollect => _itemData?.autoCollect ?? false;

        protected ItemDataSO _itemData;
        
        public override bool IsDecorTarget => true;
        
        public T GetData<T>() where T : EntityDataSO => _itemData as T;

        // ─── Init ────────────────────────────────────────────────────────────────

        public virtual void Initialize(ItemDataSO data, MapNode node, int overriderValue = -1, float stopOffsetOverride = -1f, ItemType? overrideType = null,
            bool requireRewardedAd = false)
        {
            base.Initialize(data, stopOffsetOverride);
            _itemData = data;
            _value = overriderValue > 0 ? overriderValue : data.value;
            _type = overrideType ?? data.itemType;
            RequireRewardedAd = requireRewardedAd;
            if (adsObject != null)
            {
                adsObject.SetActive(requireRewardedAd);
            }

            if (adsSpriteRenderer != null && powerDisplay != null)
            {
                adsSpriteRenderer.sortingOrder = powerDisplay.TextOrderSorting + 1;
                adsSpriteRenderer.sortingLayerName = GameConst.TextSortingLayer;
            }

            UpdateCurrentPowerText();
            MapController.Current?.RegisterEntity(node, this);
        }

        protected override void UpdateCurrentPowerText()
        {
            if (powerDisplay == null) return;

            if (Power <= 0)
            {
                powerDisplay.Show(string.Empty);
                return;
            }

            string txt = string.Empty;

            if (ItemType == ItemType.Multiplier) txt = "x";
            else if (ItemType == ItemType.Buff) txt = "+";
            else if (ItemType == ItemType.DeBuff) txt = "-";

            powerDisplay.Show(ZString.Concat(txt, Power));
        }

        public override void RefreshPowerTextVisual()
        {
            base.RefreshPowerTextVisual();

            if (adsObject == null) return;

            var p = adsObject.transform.localPosition;
            p.y = GetDisplayHeight();
            adsObject.transform.localPosition = p;
        }

        // ─── Collection ──────────────────────────────────────────────────────────

        public virtual void Collect()
        {
            if (!IsActive) return;

            EventBus<ItemCollectedEvent>.Raise(new ItemCollectedEvent
            {
                ItemType = _type,
                Value = _value,
                NodeId = OccupiedNode?.NodeId
            });

            OnRemoved();
            PlayCollectEffect();
        }

        public virtual UniTask PlayInteractVisualAsync(CancellationToken ct)
        {
            return UniTask.CompletedTask;
        }

        protected virtual void PlayCollectEffect()
        {
            RequestDespawn();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if(adsSpriteRenderer == null && adsObject != null)
            {
                adsSpriteRenderer = adsObject.GetComponent<SpriteRenderer>();
            }
        }
#endif
    }
}
