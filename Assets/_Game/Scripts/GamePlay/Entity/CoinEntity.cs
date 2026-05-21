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

        public void Initialize(CoinEntityDataSO data, MapNode node, int overrideValue = -1)
        {
            base.Initialize(data);
            _coinData = data;
            _value = overrideValue > 0 ? overrideValue : data.coinValue;

            UpdateCurrentPowerText();
            MapController.Current?.RegisterEntity(node, this);
        }

        protected override void UpdateCurrentPowerText()
        {
            if (currentPowerText == null) return;
            currentPowerText.SetText(_value <= 0 ? string.Empty : ZString.Concat("+", _value));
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
            gameObject.SetActive(false);
        }
    }
}