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
        [SerializeField] protected float openDelay = 0.2f;
        [SerializeField] protected ChestSpineAnimator chestAnimator;
        [SerializeField] protected RewardRoomVisual visual;

        [FormerlySerializedAs("ambushVfx")] [SerializeField]
        protected GameObject ambushVfxPrefab;

        [SerializeField] protected Vector3 offset = new Vector3(0f, 1.74f, 0f);
        [SerializeField] protected float delayShowAmbushVfx = 0.7f;
        [SerializeField] protected float ambushDelayVFX = 0.1f;
        [SerializeField] protected float delayCombat = 0.35f;
        [SerializeField] protected float vfxLifeTime = 2f;
        
        [Header("Coin Fly")]
        [SerializeField] protected Transform coinFlySpawnPoint;

        protected RewardRoomDataSO _rewardRoomData;
        protected GameObject _smokeVfx;
        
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
        public Vector3 CoinFlyWorldPosition => coinFlySpawnPoint.position;

        public virtual void Initialize(RewardRoomDataSO data, MapNode node, float stopOffsetOverride = -1f)
        {
            ShowModel();
            _rewardRoomData = data;
            base.Initialize(data, stopOffsetOverride);
            chestAnimator?.Init();
            visual?.ResetVisual();
            AmbushChestOpened = false;
            AmbushResolved = false;
            MapController.Current?.RegisterEntity(node, this);
        }

        public virtual UniTask PlayOpenAsync(CancellationToken ct)
        {
            return PlayOpenAsync(Rewards, ct);
        }

        public virtual async UniTask PlayOpenAsync(
            IReadOnlyList<RewardRoomRewardEntry> rewards,
            CancellationToken ct,
            System.Action<RewardRoomRewardEntry> onRewardShown = null,
            System.Action<RewardRoomRewardEntry> onRewardHidden = null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxOpenChest);
            SetPowerTextVisible(false);
            _isSetPowerDisplay = false;
            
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

        public virtual void Collect()
        {
            if (!IsActive) return;

            OnRemoved();
            RequestDespawn();
        }

        protected override void UpdateCurrentPowerText()
        {
            if (powerDisplay == null) return;
            
            powerDisplay.Show(_rewardRoomData != null ? _rewardRoomData.GetPreviewPowerLabel() : "?");
        }

        public override void SetLocalPositionPower()
        {
        }

        public virtual void MarkAmbushChestOpened()
        {
            AmbushChestOpened = true;
        }

        public virtual void MarkAmbushResolved()
        {
            AmbushResolved = true;
        }

        public virtual UniTask PlayAmbushVFXAsync(CancellationToken ct)
        {
            return PlayAmbushOpenVFXAsync((Vector3)_rewardRoomData.ambushSpawnOffset + transform.position, ct);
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

        public virtual async UniTask PlayAmbushCloseVFXAsync(Vector3 worldPosition, CancellationToken ct)
        {
            try
            {
                ShowAmbushVfx(worldPosition);

                await UniTask.Delay(System.TimeSpan.FromSeconds(vfxLifeTime), ignoreTimeScale: true, cancellationToken: ct);
            }
            
            catch(System.OperationCanceledException){}
            
            DestroyAmbushVfx();
        }

        public virtual void ShowAmbushVfx(Vector3 worldPosition)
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

        public virtual void HideAmbushVfx()
        {
            if (_smokeVfx == null) return;
            
            _smokeVfx.gameObject.SetActive(false);
        }

        public virtual void ShowModel()
        {
            if (!model.gameObject.activeSelf)
            {
                model.gameObject.SetActive(true);
                NotifyVisibilityChanged(true);
            }
        }

        public virtual void HideModel()
        {
            if (model.gameObject.activeSelf)
            {
                model.gameObject.SetActive(false);
                NotifyVisibilityChanged(false);
            }
        }

        public virtual void DestroyAmbushVfx()
        {
            if (_smokeVfx == null) return;
            Destroy(_smokeVfx);
            _smokeVfx = null;
        }
    }
}
