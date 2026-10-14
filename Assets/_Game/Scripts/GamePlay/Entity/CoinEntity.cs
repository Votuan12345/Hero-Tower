using Cysharp.Text;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Entities
{
    public class CoinEntity : BaseEntity
    {
        private int _value;
        private CoinEntityDataSO _coinData;

        public override EntityType EntityType => EntityType.Coin;
        public override int Power => 0;
        public int Value => _value;

        public override bool IsDecorTarget => false;
        
        public void Initialize(CoinEntityDataSO data, MapNode node, int overrideValue = -1, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, stopOffsetOverride);
            _coinData = data;
            _value = overrideValue > 0 ? overrideValue : data.coinValue;

            UpdateCurrentPowerText();
            MapController.Current?.RegisterEntity(node, this);
        }

#if UNITY_EDITOR
        public override void ApplyEditorPowerPreview(EntityDataSO data, HeroTower.Level.EntityEntry entry)
        {
            _coinData = data as CoinEntityDataSO;
            var overrideValue = entry != null ? entry.GetEffectCoinValue() : -1;
            _value = overrideValue > 0 ? overrideValue : _coinData != null ? _coinData.coinValue : 0;
            base.ApplyEditorPowerPreview(data, entry);
        }
#endif

        protected override void UpdateCurrentPowerText()
        {
            if (powerDisplay == null) return;
            powerDisplay.Show(_value <= 0 ? string.Empty : ZString.Concat("+", _value));
        }

        public void Collect()
        {
            if (!IsActive) return;

            EventBus<CoinCollectedEvent>.Raise(new CoinCollectedEvent
            {
                Value = _value
            });

            OnRemoved();
            PlayCollectEffect();
        }

        private void PlayCollectEffect()
        {
            // TODO: VFX → ObjectPool
            RequestDespawn();
        }
    }
}
