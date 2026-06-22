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
        [SerializeField] private float openDelay = 0.2f;
        [SerializeField] private ChestSpineAnimator chestAnimator;
        [SerializeField] private RewardRoomVisual visual;
        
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
            _coinReward = coinRewardOverride >= 10 ? coinRewardOverride : data.coinReward;
            
            _coinRewardViewData[0].value = _coinReward;
            visual?.ResetVisual();
            MapController.Current?.RegisterEntity(node, this);
            chestAnimator?.Init();
        }

        public async UniTask PlayOpenAsync(CancellationToken ct)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxOpenChest);

            if (chestAnimator != null)
            {
                chestAnimator.ShowVfxOpenChest(true);
                await chestAnimator.PlayClickOpenAsync(ct);
            }
            
            if (visual != null)
            {
                await visual.PlayOpenAsync(_coinRewardViewData, ct);
                chestAnimator.ShowVfxOpenChest(false);
                return;
            }

            if (openDelay > 0f)
                await UniTask.Delay(System.TimeSpan.FromSeconds(openDelay), cancellationToken: ct);
        }

        public void GrantReward()
        {
            if (_coinReward <= 0) return;

            EventBus<CoinCollectedEvent>.Raise(new CoinCollectedEvent
            {
                Value = _coinReward
            });
        }
    }
}
