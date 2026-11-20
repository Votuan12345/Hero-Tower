using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Map;
using UnityEngine;
using UnityEngine.Serialization;

namespace HeroTower.Entities
{
    public class RewardRoomEntity : BaseEntity, HeroTower.Hero.IHeroItemVisualTarget
    {
        public void ApplyHeroItemVisual(HeroTower.Hero.HeroLoadout loadout) =>
            visual?.SetItemIconResolver(loadout != null ? loadout.ResolveMapSprite : null);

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

        [Header("Coin Fly")] [SerializeField] protected Transform coinFlySpawnPoint;

        [Header("Ambush Orb")] [SerializeField]
        protected Transform orbVisual;

        [SerializeField] protected float orbMinDistanceToSpawn = 3f;
        [SerializeField] protected float orbLiftOffsetY = 3f;
        [SerializeField] protected float orbRiseDuration = 0.2f;
        [SerializeField] protected float orbHoldDelay = 0.1f;
        [SerializeField] protected float orbFlyDuration = 0.3f;
        [SerializeField] protected float orbCurveDropY = 0.85f;
        [SerializeField] protected float orbCurveSideOffset = 0.25f;
        [SerializeField] protected Ease orbRiseEase = Ease.OutQuad;
        [SerializeField] protected Ease orbFlyEase = Ease.InQuad;

        protected RewardRoomDataSO _rewardRoomData;
        protected GameObject _smokeVfx;

        protected Tween _orbTween;
        protected Vector3 _orbInitialLocalPosition;
        protected bool _isCachedOrbLocalPosition;

        public override EntityType EntityType => EntityType.RewardRoom;
        public override int Power => 0;

        private RewardRoomDataSO _ownedDataClone;

        public IReadOnlyList<RewardRoomRewardEntry> Rewards => _rewardRoomData != null
                                                               && _rewardRoomData.IsRewardsMode
            ? _rewardRoomData.rewards
            : System.Array.Empty<RewardRoomRewardEntry>();

        public bool IsEnemyAmbush => _rewardRoomData != null && _rewardRoomData.HasAmbushEnemy;
        public bool SkipKeyRewardView => _rewardRoomData != null && _rewardRoomData.skipKeyRewardView;
        public EnemyDataSO AmbushEnemyData => IsEnemyAmbush ? _rewardRoomData.ambushEnemyData : null;
        public int AmbushEnemyPower => IsEnemyAmbush ? _rewardRoomData.GetAmbushEnemyPower() : 0;
        public int AmbushPowerOverride => IsEnemyAmbush ? _rewardRoomData.ambushPowerOverride : -1;
        public Vector2 AmbushSpawnOffset => IsEnemyAmbush ? _rewardRoomData.ambushSpawnOffset : Vector2.zero;
        public float AmbushDelayVFX => IsEnemyAmbush ? ambushDelayVFX : 0f;
        public float DelayCombat => IsEnemyAmbush ? delayCombat : 0f;

        public bool AmbushChestOpened { get; private set; }
        public bool AmbushResolved { get; private set; }
        public bool IsFaceRight => model != null && model.localScale.x < 0;
        public Vector3 CoinFlyWorldPosition => coinFlySpawnPoint.position;
        public bool SupportsDirectionalOpen => chestAnimator != null  && chestAnimator.SupportsDirectionalOpen;

        public virtual void Initialize(RewardRoomDataSO data, MapNode node, float stopOffsetOverride = -1f)
        {
            DestroyOwnedDataClone();

            ShowModel();
            _rewardRoomData = data;
            base.Initialize(data, stopOffsetOverride);
            chestAnimator?.Init();
            visual?.ResetVisual();
            AmbushChestOpened = false;
            AmbushResolved = false;
            HideOrb();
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

                await chestAnimator.PlayOpenAsync(ct);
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

        public virtual UniTask PlayOpenAsync(ChestOpenDirection direction, CancellationToken ct)
        {
            return PlayOpenAsync(direction, Rewards, ct);
        }

        public virtual async UniTask PlayOpenAsync(
            ChestOpenDirection direction,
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

                await chestAnimator.PlayOpenAsync(direction, ct);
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

                await UniTask.Delay(System.TimeSpan.FromSeconds(vfxLifeTime), ignoreTimeScale: true,
                    cancellationToken: ct);
            }

            catch (System.OperationCanceledException)
            {
            }

            DestroyAmbushVfx();
        }

        public virtual void ShowAmbushVfx(Vector3 worldPosition)
        {
            if (ambushVfxPrefab == null) return;

            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxSmokePoof);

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


        public virtual bool ShouldPlayOrbToSpawn(Vector3 spawnWorldPosition)
            => orbVisual != null
               && (transform.position - spawnWorldPosition).sqrMagnitude >=
               orbMinDistanceToSpawn * orbMinDistanceToSpawn;

        public virtual async UniTask PlayOrbToSpawnAsync(Vector3 spawnWorldPosition, CancellationToken ct)
        {
            if (orbVisual == null) return;

            CacheOrbInitialLocalPosition();
            KillOrbTween();

            orbVisual.localPosition = _orbInitialLocalPosition;
            var startPosition = orbVisual.position;
            var liftedPosition = startPosition + Vector3.up * orbLiftOffsetY;

            orbVisual.gameObject.SetActive(true);

            try
            {
                _orbTween = orbVisual.DOMove(liftedPosition, orbRiseDuration).SetEase(orbRiseEase);
                await _orbTween.ToUniTask(cancellationToken: ct);
                _orbTween = null;

                if (orbHoldDelay > 0f)
                    await UniTask.Delay(System.TimeSpan.FromSeconds(orbHoldDelay), cancellationToken: ct);

                var path = BuildOrbFlyPath(liftedPosition, spawnWorldPosition);
                _orbTween = orbVisual.DOPath(path, orbFlyDuration, PathType.CatmullRom).SetEase(orbFlyEase);
                await _orbTween.ToUniTask(cancellationToken: ct);
                _orbTween = null;
            }
            finally
            {
                HideOrb();
            }
        }

        protected virtual Vector3[] BuildOrbFlyPath(Vector3 startPosition, Vector3 targetPosition)
        {
            var mid = Vector3.Lerp(startPosition, targetPosition, 0.55f);
            var side = targetPosition.x >= startPosition.x ? 1f : -1f;
            mid.x += side * orbCurveSideOffset;
            mid.y -= orbCurveDropY;

            return new[] { startPosition, mid, targetPosition };
        }

        protected virtual void HideOrb()
        {
            KillOrbTween();
            if (orbVisual == null) return;

            orbVisual.gameObject.SetActive(false);
            if (_isCachedOrbLocalPosition)
                orbVisual.localPosition = _orbInitialLocalPosition;
        }

        protected void KillOrbTween()
        {
            if (_orbTween == null) return;
            _orbTween.Kill();
            _orbTween = null;
        }

        protected void CacheOrbInitialLocalPosition()
        {
            if (_isCachedOrbLocalPosition || orbVisual == null) return;
            _isCachedOrbLocalPosition = true;
            _orbInitialLocalPosition = orbVisual.localPosition;
        }

        public void ApplyContentOverride(
            RewardRoomContentMode contentMode,
            bool mystery,
            List<RewardRoomRewardEntry> rewards,
            EnemyDataSO ambushEnemyData,
            int ambushPowerOverride,
            Vector2 ambushSpawnOffset)
        {
            if (_rewardRoomData == null) return;

            _ownedDataClone = CreateContentOverrideClone(_rewardRoomData, contentMode, mystery, rewards,
                ambushEnemyData, ambushPowerOverride, ambushSpawnOffset);

            _rewardRoomData = _ownedDataClone;
            _data = _ownedDataClone;

            UpdateCurrentPowerText();
            RefreshPowerTextVisual();
        }

        private static RewardRoomDataSO CreateContentOverrideClone(
            RewardRoomDataSO source,
            RewardRoomContentMode contentMode,
            bool mystery,
            List<RewardRoomRewardEntry> rewards,
            EnemyDataSO ambushEnemyData,
            int ambushPowerOverride,
            Vector2 ambushSpawnOffset)
        {
            var clone = Object.Instantiate(source);
            clone.contentMode = contentMode;
            clone.mystery = mystery;
            clone.rewards = rewards ?? new List<RewardRoomRewardEntry>();
            clone.ambushEnemyData = ambushEnemyData;
            clone.ambushPowerOverride = ambushPowerOverride;
            clone.ambushSpawnOffset = ambushSpawnOffset;
            return clone;
        }

#if UNITY_EDITOR
        public override void ApplyEditorPowerPreview(EntityDataSO data, HeroTower.Level.EntityEntry entry)
        {
            var source = data as RewardRoomDataSO;
            if (source == null || entry == null || !entry.overrideRewardRoomContent)
            {
                _rewardRoomData = source;
                base.ApplyEditorPowerPreview(data, entry);
                return;
            }

            // Edit mode không dùng được Object.Destroy → clone tạm, hiển thị xong thì hủy ngay.
            var clone = CreateContentOverrideClone(source,
                entry.rewardRoomContentModeOverride,
                entry.rewardRoomMysteryOverride,
                entry.rewardRoomRewardsOverride,
                entry.rewardRoomAmbushEnemyDataOverride,
                entry.rewardRoomAmbushPowerOverride,
                entry.rewardRoomAmbushSpawnOffsetOverride);
            clone.hideFlags = HideFlags.HideAndDontSave;

            _rewardRoomData = clone;
            base.ApplyEditorPowerPreview(clone, entry);

            _rewardRoomData = source;
            _data = source;
            Object.DestroyImmediate(clone);
        }
#endif

        protected override void OnDisable()
        {
            base.OnDisable();
            HideOrb();
            DestroyOwnedDataClone();
        }

        private void DestroyOwnedDataClone()
        {
            if (_ownedDataClone == null) return;
            Object.Destroy(_ownedDataClone);
            _ownedDataClone = null;
        }
    }
}