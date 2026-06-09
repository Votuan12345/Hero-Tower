using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Entities
{
    public class EndRoomEntity : BaseEntity
    {
        [SerializeField] private GameObject vfxCoin;
        [SerializeField] private RewardRoomVisual visual;
        [SerializeField] private EPOOutline.Outlinable outline;
        
        private readonly List<RewardRoomRewardEntry> _coinRewardViewData = new()
        {
            new RewardRoomRewardEntry
            {
                rewardType = RewardRoomRewardType.Coin,
                value = 0
            }
        };

        private int _coinReward;

        public override EntityType EntityType => EntityType.EndRoom;
        public override int Power => 0;
        public int CoinReward => _coinReward;

        public void Initialize(EndRoomDataSO data, MapNode node, int coinRewardOverride = -1)
        {
            base.Initialize(data);
            _coinReward = coinRewardOverride >= 0 ? coinRewardOverride : data.coinReward;
            _coinRewardViewData[0].value = _coinReward;
            visual?.ResetVisual();
            MapController.Current?.RegisterEntity(node, this);
            if (vfxCoin != null) vfxCoin.SetActive(false);
        }

        public async UniTask PlayOpenAsync(CancellationToken ct)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxOpenChest);
            if (visual != null)
            {
                await visual.PlayOpenAsync(_coinRewardViewData, ct);
                return;
            }

            await UniTask.Delay(System.TimeSpan.FromSeconds(1f), cancellationToken: ct);
        }

        public void GrantReward()
        {
            if (_coinReward <= 0) return;

            EventBus<CoinCollectedEvent>.Raise(new CoinCollectedEvent
            {
                Value = _coinReward
            });
        }
        
        public override void SetOutline(bool enabled)
        {
            base.SetOutline(enabled);
            if (outline != null) outline.enabled = enabled;
        }
    }
}
