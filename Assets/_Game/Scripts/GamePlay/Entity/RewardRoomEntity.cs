using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Entities
{
    public class RewardRoomEntity : BaseEntity
    {
        [SerializeField] private float openDelay = 0.2f;
        [SerializeField] private ChestSpineAnimator chestAnimator;
        [SerializeField] private RewardRoomVisual visual;

        private RewardRoomDataSO _rewardRoomData;

        public override EntityType EntityType => EntityType.RewardRoom;
        public override int Power => 0;
        public IReadOnlyList<RewardRoomRewardEntry> Rewards => _rewardRoomData != null
            ? _rewardRoomData.rewards
            : System.Array.Empty<RewardRoomRewardEntry>();

        public void Initialize(RewardRoomDataSO data, MapNode node)
        {
            base.Initialize(data);
            _rewardRoomData = data;
            chestAnimator?.Init();
            visual?.ResetVisual();
            MapController.Current?.RegisterEntity(node, this);
        }

        public UniTask PlayOpenAsync(CancellationToken ct)
        {
            return PlayOpenAsync(Rewards, ct);
        }

        public async UniTask PlayOpenAsync(
            IReadOnlyList<RewardRoomRewardEntry> rewards,
            CancellationToken ct,
            System.Action<RewardRoomRewardEntry> onRewardShown = null,
            System.Action<RewardRoomRewardEntry> onRewardHidden = null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxOpenChest);

            if (chestAnimator != null)
            {
                chestAnimator.ShowVfxOpenChest(true);
                await chestAnimator.PlayClickOpenAsync(ct);
            }

            if (visual != null)
            {
                await visual.PlayOpenAsync(rewards, ct, onRewardShown, onRewardHidden);
                chestAnimator.ShowVfxOpenChest(false);
                return;
            }

            if (openDelay > 0f)
                await UniTask.Delay(System.TimeSpan.FromSeconds(openDelay), cancellationToken: ct);
        }

        public void Collect()
        {
            if (!IsActive) return;

            OnRemoved();
            RequestDespawn();
        }
    }
}
