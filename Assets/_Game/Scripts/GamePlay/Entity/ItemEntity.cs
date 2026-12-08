using Cysharp.Text;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Shared;
using System.Threading;
using UnityEngine;

namespace HeroTower.Entities
{
    public class ItemEntity : BaseEntity, HeroTower.Hero.IHeroItemVisualTarget
    {
        [SerializeField] protected GameObject adsObject;
        [SerializeField] protected SpriteRenderer adsSpriteRenderer;

        [Header("Idle Bob")]
        [SerializeField] protected bool enableIdleBob = false;
        [SerializeField, Min(0f)] protected float idleBobOffsetY = 0.5f;
        [SerializeField, Min(0.01f)] protected float idleBobDuration = 0.6f;
        [SerializeField] protected Ease idleBobEase = Ease.InOutSine;

        protected Tween _idleBobTween;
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

        private SpriteRenderer _itemSpriteRenderer;
        private Sprite _originalItemSprite;

        public static Sprite PickSprite(Sprite original, Sprite heroOverride) =>
            heroOverride != null ? heroOverride : original;

        public static SpriteRenderer PickItemSpriteRenderer(Transform model, SpriteRenderer adsRenderer)
        {
            if (model == null) return null;
            var renderer = model.GetComponent<SpriteRenderer>();
            return renderer != adsRenderer ? renderer : null;
        }

        public void ApplyHeroItemVisual(HeroTower.Hero.HeroLoadout loadout)
        {
            if (_itemData == null || !_itemData.IsEquipment || model == null) return;

            if (_itemSpriteRenderer == null)
            {
                _itemSpriteRenderer = PickItemSpriteRenderer(model, adsSpriteRenderer);
                if (_itemSpriteRenderer == null) return;
                _originalItemSprite = _itemSpriteRenderer.sprite;
            }

            _itemSpriteRenderer.sprite = PickSprite(_originalItemSprite, loadout?.ResolveMapSprite(_itemData));
        }


        public virtual void Initialize(ItemDataSO data, MapNode node, int overriderValue = -1, float stopOffsetOverride = -1f, ItemType? overrideType = null,
            bool requireRewardedAd = false)
        {
            base.Initialize(data, stopOffsetOverride);
            _itemData = data;
            _value = overriderValue > 0 ? overriderValue : data.value;
            _type = overrideType ?? data.itemType;
            RequireRewardedAd = requireRewardedAd;
            ApplyAdsVisual();

            StartIdleBob();

            UpdateCurrentPowerText();
            MapController.Current?.RegisterEntity(node, this);
        }

        private void ApplyAdsVisual()
        {
            if (adsObject != null)
            {
                adsObject.SetActive(RequireRewardedAd);
            }

            if (adsSpriteRenderer != null && powerDisplay != null)
            {
                adsSpriteRenderer.sortingOrder = powerDisplay.TextOrderSorting + 1;
                adsSpriteRenderer.sortingLayerName = GameConst.TextSortingLayer;
            }
        }

#if UNITY_EDITOR
        public override void ApplyEditorPowerPreview(EntityDataSO data, HeroTower.Level.EntityEntry entry)
        {
            _itemData = data as ItemDataSO;
            var overrideValue = entry != null ? entry.GetEffectiveValue() : -1;
            _value = overrideValue > 0 ? overrideValue : _itemData != null ? _itemData.value : 0;
            _type = entry?.GetEffectiveItemType() ?? (_itemData != null ? _itemData.itemType : default);
            RequireRewardedAd = entry != null && entry.requireRewardedAd;
            ApplyAdsVisual();
            base.ApplyEditorPowerPreview(data, entry);
        }
#endif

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
            p.y = powerDisplay.transform.localPosition.y;
            adsObject.transform.localPosition = p;
        }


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

        protected virtual void StartIdleBob()
        {
            if (!enableIdleBob || model == null) return;

            StopIdleBob();

            _idleBobTween = model
                .DOLocalMoveY(_initialModelLocalPosition.y + idleBobOffsetY, idleBobDuration)
                .SetEase(idleBobEase)
                .SetLoops(-1, LoopType.Yoyo);
        }

        protected virtual void StopIdleBob()
        {
            if (_idleBobTween == null) return;
            _idleBobTween.Kill();
            _idleBobTween = null;
        }

        protected override void KillTween()
        {
            StopIdleBob();

            base.KillTween();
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
