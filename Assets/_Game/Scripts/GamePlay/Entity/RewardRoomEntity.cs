using System.Collections.Generic;
using System.Threading;
using Cysharp.Text;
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
        private int _power = 0;
        private string _powerTypeTxt = "";
        
        public override EntityType EntityType => EntityType.RewardRoom;
        public override int Power => _power;
        public IReadOnlyList<RewardRoomRewardEntry> Rewards => _rewardRoomData != null
            ? _rewardRoomData.rewards
            : System.Array.Empty<RewardRoomRewardEntry>();

        public void Initialize(RewardRoomDataSO data, MapNode node)
        {
            var totalPowerAdd = data.GetTotalPowerAdd();
            var totalPowerMuti = data.GetTotalPowerMultiplier();

            if (totalPowerMuti > 1)
            {
                _power = totalPowerMuti;
                _powerTypeTxt = "x";
            }
            else if (totalPowerAdd > 0)
            {
                _power = totalPowerAdd;
                _powerTypeTxt = "+";
            }
            else
            {
                _power = 0;
                _powerTypeTxt = "";
            }
            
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
            SetPowerTextVisible(false);
            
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
        
        protected override void UpdateCurrentPowerText()
        {
            if (_powerDisplay == null) return;

            if (Power <= 0) _powerDisplay.Show("?");
            else _powerDisplay.Show(ZString.Concat(_powerTypeTxt, Power));
        }
        
        public override void RefreshPowerTextVisual()
        {

        }
    }
}
