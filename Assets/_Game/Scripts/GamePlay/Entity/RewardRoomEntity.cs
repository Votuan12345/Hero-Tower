using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Map;
using UnityEngine;
using UnityEngine.Serialization;

namespace HeroTower.Entities
{
    public class RewardRoomEntity : BaseEntity
    {
        [SerializeField] private float openDelay = 0.2f;
        [SerializeField] private ChestSpineAnimator chestAnimator;
        [SerializeField] private RewardRoomVisual visual;

        [FormerlySerializedAs("ambushVfx")] [SerializeField]
        private GameObject ambushVfxPrefab;

        [SerializeField] private Vector3 offset = new Vector3(0f, 1.74f, 0f);
        [SerializeField] private float delayShowAmbushVfx = 0.7f;
        [SerializeField] private float ambushDelayVFX = 0.1f;
        [SerializeField] private float delayCombat = 0.35f;
        [SerializeField] private float vfxLifeTime = 2f;

        private RewardRoomDataSO _rewardRoomData;
        private GameObject _smokeVfx;
        private bool _isRefreshPowerDisplay;
        
        public override EntityType EntityType => EntityType.RewardRoom;
        public override int Power => 0;

        public IReadOnlyList<RewardRoomRewardEntry> Rewards => _rewardRoomData != null
                                                               && _rewardRoomData.IsRewardsMode
            ? _rewardRoomData.rewards
            : System.Array.Empty<RewardRoomRewardEntry>();

        public bool IsEnemyAmbush => _rewardRoomData != null && _rewardRoomData.HasAmbushEnemy;
        public EnemyDataSO AmbushEnemyData => IsEnemyAmbush ? _rewardRoomData.ambushEnemyData : null;
        public int AmbushEnemyPower => IsEnemyAmbush ? _rewardRoomData.GetAmbushEnemyPower() : 0;
        public int AmbushPowerOverride => IsEnemyAmbush ? _rewardRoomData.ambushPowerOverride : -1;
        public Vector2 AmbushSpawnOffset => IsEnemyAmbush ? _rewardRoomData.ambushSpawnOffset : Vector2.zero;
        public float AmbushDelayVFX => IsEnemyAmbush ? ambushDelayVFX : 0f;
        public float DelayCombat => IsEnemyAmbush ? delayCombat : 0f;
        
        public bool AmbushChestOpened { get; private set; }
        public bool AmbushResolved { get; private set; }
        
        public void Initialize(RewardRoomDataSO data, MapNode node)
        {
            ShowModel();
            _rewardRoomData = data;
            base.Initialize(data);
            chestAnimator?.Init();
            visual?.ResetVisual();
            AmbushChestOpened = false;
            AmbushResolved = false;
            _isRefreshPowerDisplay = true;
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
            _isRefreshPowerDisplay = false;
            
            if (chestAnimator != null)
            {
                if (!IsEnemyAmbush) chestAnimator.ShowVfxOpenChest(true);

                await chestAnimator.PlayClickOpenAsync(ct);
            }

            if (visual != null)
            {
                await visual.PlayOpenAsync(rewards, ct, onRewardShown, onRewardHidden);
                chestAnimator?.ShowVfxOpenChest(false);
                return;
            }

            if (openDelay > 0f)
                await UniTask.Delay(System.TimeSpan.FromSeconds(openDelay), cancellationToken: ct);

            chestAnimator?.ShowVfxOpenChest(false);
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
            
            _powerDisplay.Show("?");
        }

        public override void SetLocalPositionPower()
        {
        }

        public override void SetPowerTextVisible(bool visible)
        {
            if (!_isRefreshPowerDisplay) return;
            
            base.SetPowerTextVisible(visible);
        }

        public void MarkAmbushChestOpened()
        {
            AmbushChestOpened = true;
        }

        public void MarkAmbushResolved()
        {
            AmbushResolved = true;
        }

        public UniTask PlayAmbushVFXAsync(CancellationToken ct)
        {
            return PlayAmbushOpenVFXAsync(transform.position, ct);
        }

        public async UniTask PlayAmbushOpenVFXAsync(Vector3 worldPosition, CancellationToken ct)
        {
            if (ambushVfxPrefab == null) return;

            try
            {
                await UniTask.Delay(System.TimeSpan.FromSeconds(delayShowAmbushVfx), cancellationToken: ct);
            }
            catch (System.OperationCanceledException)
            {
                return;
            }

            ShowAmbushVfx(worldPosition);
        }

        public async UniTask PlayAmbushCloseVFXAsync(CancellationToken ct)
        {
            try
            {
                ShowAmbushVfx(transform.position);
                
                await UniTask.Delay(System.TimeSpan.FromSeconds(vfxLifeTime), ignoreTimeScale: true, cancellationToken: ct);
            }
            
            catch(System.OperationCanceledException){}
            
            DestroyAmbushVfx();
        }

        public void ShowAmbushVfx(Vector3 worldPosition)
        {
            if (ambushVfxPrefab == null) return;
            
            if (_smokeVfx == null)
                _smokeVfx = Instantiate(ambushVfxPrefab, worldPosition + offset, Quaternion.identity);
            else
            {
                _smokeVfx.transform.position = worldPosition + offset;
                _smokeVfx.gameObject.SetActive(true);
            }
        }

        public void HideAmbushVfx()
        {
            if (_smokeVfx == null) return;
            
            _smokeVfx.gameObject.SetActive(false);
        }

        public void ShowModel()
        {
            if(!model.gameObject.activeSelf) model.gameObject.SetActive(true);
        }

        public void HideModel()
        {
            if(model.gameObject.activeSelf) model.gameObject.SetActive(false);
        }

        public void DestroyAmbushVfx()
        {
            if (_smokeVfx == null) return;
            Destroy(_smokeVfx);
            _smokeVfx = null;
        }
    }
}