using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEngine;
using EPOOutline;

namespace HeroTower.Entities
{
    public class ItemEntity : BaseEntity
    {
        [SerializeField] protected Outlinable outline;
        [SerializeField] protected GameObject adsObject;
        
        protected int _value;
        protected ItemType _type;
        protected IItemInteractVisual _interactVisual;
        
        public override EntityType EntityType => EntityType.Item;
        public override int Power => _value;

        public ItemType ItemType    => _type;
        public int Value            => _value;
        public bool RequireRewardedAd { get; private set; }
        
        public bool AutoCollect     => _itemData?.autoCollect ?? false;

        protected ItemDataSO _itemData;
        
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
            if(adsObject != null) adsObject.SetActive(requireRewardedAd);
            CacheInteractVisual();
            _interactVisual?.ResetInteractVisual();
            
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
            else if(ItemType == ItemType.DeBuff) txt = "-";
            
            _powerDisplay.Show(ZString.Concat(txt, Power));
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
                Value    = _value,
                NodeId   = OccupiedNode?.NodeId
            });

            OnRemoved();
            PlayCollectEffect();
        }

        public virtual UniTask PlayInteractVisualAsync(CancellationToken ct)
        {
            CacheInteractVisual();
            return _interactVisual != null
                ? _interactVisual.PlayInteractVisualAsync(ct)
                : UniTask.CompletedTask;
        }

        public override void SetOutline(bool enabled)
        {
            base.SetOutline(enabled);
            if (outline == null)
                return;

            outline.enabled = !HasSpineHighlightTargets && enabled;
        }

        protected virtual void PlayCollectEffect()
        {
            RequestDespawn();
        }

        protected virtual void CacheInteractVisual()
        {
            _interactVisual = null;
        }
    }
}
