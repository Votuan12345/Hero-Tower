using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Entities
{
    public class EnemyEntity : BaseEntity
    {
        [Header("Attack VFX")]
        [SerializeField] private Transform vfxSlot;
        [Tooltip("Transform co BoneFollower bam bone diem tu luc (tat followBoneRotation neu chi can bam vi tri). " +
                 "Dung cho EnemyAttackVFXConfig.attachToBowAnchor.")]
        [SerializeField] private Transform bowVfxAnchor;
        [Tooltip("VFX debuff relic đặt sẵn trong vfxSlot (để tắt), chỉnh tay vừa model. Trống = RelicPowerFeedback tự tạo.")]
        [SerializeField] private GameObject relicDebuffVfx;
        [SerializeField] protected EnemySpineAnimator _spineAnimator;
        
        [Header("Hit Reaction")]
        [SerializeField] private Color hitFlashColor = new(1f, 0.15f, 0.1f, 1f);
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.2f;
        
        public override EntityType EntityType => EntityType.Enemy;
        public override int Power => _power;
        public bool HasConfiguredAttackHitEvents => _enemyData?.attackHitEvents != null && _enemyData.attackHitEvents.Count > 0;
        public int PowerOrbCount => _enemyData != null ? Mathf.Max(0, _enemyData.powerOrbCount) : 0;
        public EnemyEnergyTier EnergyTier => _enemyData != null ? _enemyData.energyTier : EnemyEnergyTier.I;

        protected MapNode _nodeParent;
        protected int _power;
        protected EnemyDataSO _enemyData;
        private EnemyRangedAttack _rangedAttack;

        private const float CrushSquashRatio = 0.35f;
        private Tween _crushTween;
        private Vector3 _modelBaseScaleAbs;
        private bool _hasModelBaseScale;
        public Vector3 PowerOrbSpawnPosition => transform.position;
        public Transform VfxSlot => vfxSlot != null ? vfxSlot : transform;
        public GameObject RelicDebuffVfx => relicDebuffVfx;
        private CancellationTokenSource _hurtReactionCts;
        private int _hurtReactionVersion;
        private bool _isDying;
        private bool _showPowerAsPenalty;
        private readonly Dictionary<EnemyAttackVFXConfig, GameObject> _attackVfxInstances = new();
        private readonly Dictionary<GameObject, GameObject> _weaponHitVfxInstances = new();

        public virtual void Initialize(EnemyDataSO data, MapNode node, int overridePower = -1, int order = 0, float stopOffsetOverride = -1f)
        {
            _enemyData     = data;
            _power         = overridePower > 0 ? overridePower : data.power;
            _showPowerAsPenalty = false;
            _nodeParent = node;
            
            base.Initialize(data, stopOffsetOverride);
            _isDying = false;
            ResetHurtReaction();
            
            if (_spineAnimator == null)
            {
                GameLogger.LogError($"EnemyEntity '{data.entityId}' is missing EnemySpineAnimator component.");
                return;
            }
            _spineAnimator.Init();
            
            UpdateCurrentPowerText();
            MapController.Current?.RegisterEntity(node, this);

            SpawnDataAttackVFXs();
            DisableVFX();
            DisableHitVfx();

            _rangedAttack = GetComponent<EnemyRangedAttack>();
            _rangedAttack?.ResetVisuals();
        }

        public bool IsRangedAttacker => _enemyData != null && _enemyData.IsRangedAttacker;

        public virtual async UniTask PlayRangedAttackAsync(
            Vector3 groundPosition,
            Vector3 aimPosition,
            Func<EnemyEntity, CancellationToken, UniTask> onHit,
            CancellationToken ct)
        {
            FaceTarget(groundPosition);

            UniTask OnArrivedAsync(CancellationToken hitCt) =>
                onHit != null ? onHit(this, hitCt) : UniTask.CompletedTask;

            if (_rangedAttack == null || _enemyData?.rangedAttack == null)
            {
                GameLogger.LogWarning($"[EnemyEntity] '{name}' đánh xa nhưng thiếu component EnemyRangedAttack.");
                await UniTask.WhenAll(PlayAttackAsync(ct), DelayedHitAsync(OnArrivedAsync, ct));
                return;
            }

            AudioManager.Instance?.PlayEnemyAttack(AudioProfileId);
            PlayAttackVFX(ct);

            await _rangedAttack.PlayAsync(_spineAnimator, _enemyData.rangedAttack, groundPosition, aimPosition,
                ResolveFirstHitDelay(), OnArrivedAsync, ct);
        }

        private async UniTask DelayedHitAsync(Func<CancellationToken, UniTask> onArrived, CancellationToken ct)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(ResolveFirstHitDelay()), cancellationToken: ct);
            await onArrived(ct);
        }

        private float ResolveFirstHitDelay()
        {
            var hitEvents = GetAttackHitEvents();
            return hitEvents != null && hitEvents.Count > 0
                ? Mathf.Max(0f, hitEvents[0]?.delay ?? AttackHitEvent.DefaultDelay)
                : AttackHitEvent.DefaultDelay;
        }

#if UNITY_EDITOR
        public override void ApplyEditorPowerPreview(EntityDataSO data, HeroTower.Level.EntityEntry entry)
        {
            _enemyData = data as EnemyDataSO;
            var overridePower = entry != null ? entry.GetEffectivePower() : -1;
            _power = overridePower > 0 ? overridePower : _enemyData != null ? _enemyData.power : 0;
            _showPowerAsPenalty = false;
            base.ApplyEditorPowerPreview(data, entry);
        }
#endif

        public void SetPowerDisplayAsPenalty(bool showAsPenalty)
        {
            _showPowerAsPenalty = showAsPenalty;
            UpdateCurrentPowerText();
            RefreshPowerTextVisual();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            CancelHurtReaction();
            DisableVFX();
            ResetCrushScale();
        }

        public void FaceTarget(Vector3 targetPosition)
        {
            bool targetIsRight = targetPosition.x >= transform.position.x;
            SetFacing(targetIsRight);
        }

        [Button("Test Enemy Dead")]
        // Điểm hội tụ Relic Kill: gọi trước OnRemoved() (cần IsActive để chặn đếm 2 lần).
        // Power Sacrifice: giảm Power enemy lúc runtime và cập nhật hiển thị.
        public void SetRuntimePower(int power)
        {
            _power = Mathf.Max(1, power);
            UpdateCurrentPowerText();
            RefreshPowerTextVisual();
            OccupiedNode?.RefreshPowerDisplay();
        }

        protected void ReportRelicKill() => RelicManager.Instance?.ReportEnemyDefeated(this);

        public virtual void OnDefeated(bool raiseEvent = true)
        {
            ReportRelicKill();

            if (raiseEvent)
            {
                EventBus<EnemyDefeatedEvent>.Raise(new EnemyDefeatedEvent
                {
                    NodeId      = OccupiedNode?.NodeId,
                    PowerGained = _power
                });
            }
            
            OnRemoved();
            RequestDespawn();
        }
        
        [Button("Attack")]
        public virtual async UniTask PlayAttackAsync(CancellationToken ct)
        {
            PlayAttackVFX(ct);
            
            AudioManager.Instance.PlayEnemyAttack(AudioProfileId);
            
            if (_spineAnimator != null)
            {
                await _spineAnimator.PlayAttackAsync(ct);
            }
            else
            {
                await UniTask.Delay(TimeSpan.FromSeconds(0.5f), cancellationToken: ct);
            }
        }

        public virtual void PlayIdle()
        {
            _spineAnimator.PlayIdle();
        }

        public virtual async UniTask PlayHurtAsync(CancellationToken ct)
        {
            if (_isDying)
                return;
            
            var reactionToken = BeginHurtReaction(ct, out var version);

            try
            {
                if (_spineAnimator != null)
                {
                    _spineAnimator.PlayHitFlashAsync(hitFlashColor, hitFlashDuration, reactionToken).Forget();
                    await _spineAnimator.PlayHurtAsync(reactionToken, returnToIdle: false);
                }
                else
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(0.3f), cancellationToken: reactionToken);
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (IsCurrentHurtReaction(version) && !_isDying)
                    _spineAnimator?.PlayIdle();
            }
        }

        public virtual async UniTask PlayHitFeedbackAsync(CancellationToken ct)
        {
            AudioManager.Instance.PlayEnemyHit(AudioProfileId);
            
            if (_spineAnimator != null)
                await _spineAnimator.PlayHitFlashAsync(hitFlashColor, hitFlashDuration, ct);
        }

        public virtual async UniTask PlayDieAsync(
            CancellationToken ct,
            Func<EnemyEntity, CancellationToken, UniTask> onFallen = null)
        {
            if (_isDying)
                return;

            _isDying = true;
            CancelHurtReaction();

            AudioManager.Instance?.PlayEnemyDie(AudioProfileId);
            
            if (_spineAnimator != null)
                await _spineAnimator.PlayDieAsync(ct, () => HandleEnemyFallenAsync(onFallen, ct));
            else
            {
                await UniTask.Delay(TimeSpan.FromSeconds(0.6f), cancellationToken: ct);
                await HandleEnemyFallenAsync(onFallen, ct);
            }
        }

        public void SetActiveVfxPaused(bool paused)
        {
            foreach (var pair in _attackVfxInstances)
                SetInstanceVfxPaused(pair.Value, paused);

            foreach (var pair in _weaponHitVfxInstances)
                SetInstanceVfxPaused(pair.Value, paused);
        }

        private static void SetInstanceVfxPaused(GameObject instance, bool paused)
        {
            if (instance == null || !instance.activeSelf) return;

            foreach (var ps in instance.GetComponentsInChildren<ParticleSystem>())
            {
                if (paused)
                {
                    if (ps.IsAlive(true)) ps.Pause(true);
                }
                else if (ps.isPaused)
                    ps.Play(true);
            }
        }

        public void SetAnimationTimeScale(float scale) => _spineAnimator?.SetTimeScale(scale);

        // Trả false khi không hất (mode None / multiplier 0) để caller fallback về PlayKnockback thường.
        // Slide/Jump không trả model về chỗ cũ — BaseEntity.OnDisable reset localPosition khi pool tái sử dụng.
        public bool TryPlayDeathLaunch(Vector3 awayFromWorldPosition, DeathLaunchSettings settings)
        {
            if (settings == null || !settings.HasLaunch || model == null) return false;

            var multiplier = _enemyData != null ? _enemyData.deathLaunchMultiplier : 1f;
            if (multiplier <= 0f) return false;

            if (settings.mode == DeathLaunchMode.Crush)
                return TryPlayCrush(settings, multiplier);

            var distance = settings.distance * multiplier;
            if (distance <= 0f) return false;

            var side = transform.position.x >= awayFromWorldPosition.x ? 1f : -1f;
            var endLocal = _initialModelLocalPosition + Vector3.right * (side * distance);

            _knockbackTween?.Kill();
            model.localPosition = _initialModelLocalPosition;

            _knockbackTween = settings.mode == DeathLaunchMode.Jump
                ? model.DOLocalJump(endLocal, settings.height * multiplier, 1, settings.duration)
                : model.DOLocalMove(endLocal, settings.duration);

            _knockbackTween
                .SetEase(settings.ease)
                .OnComplete(() => _knockbackTween = null);

            return true;
        }

        // Ép dẹt rồi nảy về. Giữ dấu localScale.x vì SetFacing dùng dấu đó để lật mặt.
        private bool TryPlayCrush(DeathLaunchSettings settings, float multiplier)
        {
            CacheModelBaseScale();

            var scaleX = Mathf.LerpUnclamped(1f, settings.crushScaleX, multiplier);
            var scaleY = Mathf.LerpUnclamped(1f, settings.crushScaleY, multiplier);
            if (Mathf.Approximately(scaleX, 1f) && Mathf.Approximately(scaleY, 1f)) return false;

            _knockbackTween?.Kill();
            _crushTween?.Kill();
            model.localPosition = _initialModelLocalPosition;

            var sign = Mathf.Sign(model.localScale.x);
            var baseScale = new Vector3(sign * _modelBaseScaleAbs.x, _modelBaseScaleAbs.y, _modelBaseScaleAbs.z);
            var crushedScale = new Vector3(baseScale.x * scaleX, baseScale.y * scaleY, baseScale.z);
            model.localScale = baseScale;

            _crushTween = DOTween.Sequence()
                .Append(model.DOScale(crushedScale, settings.duration * CrushSquashRatio).SetEase(settings.ease))
                .Append(model.DOScale(baseScale, settings.duration * (1f - CrushSquashRatio)).SetEase(Ease.OutBack))
                .OnComplete(() => _crushTween = null);

            return true;
        }

        private void CacheModelBaseScale()
        {
            if (_hasModelBaseScale || model == null) return;

            var s = model.localScale;
            _modelBaseScaleAbs = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            _hasModelBaseScale = true;
        }

        private void ResetCrushScale()
        {
            _crushTween?.Kill();
            _crushTween = null;

            if (!_hasModelBaseScale || model == null) return;

            var sign = Mathf.Sign(model.localScale.x);
            model.localScale = new Vector3(sign * _modelBaseScaleAbs.x, _modelBaseScaleAbs.y, _modelBaseScaleAbs.z);
        }
        
        public IReadOnlyList<AttackHitEvent> GetAttackHitEvents()
        {
            if (HasConfiguredAttackHitEvents)
                return _enemyData.attackHitEvents;

            return DefaultAttackHitEvents;
        }

        protected override void UpdateCurrentPowerText()
        {
            if (powerDisplay == null) return;

            if (Power <= 0)
            {
                powerDisplay.Show(string.Empty);
                return;
            }

            powerDisplay.Show(_showPowerAsPenalty ? ZString.Concat("-", Power) : Power.ToString());
        }

        public void PlayPowerDrain(int fromPower, int toPower, bool isFinal)
        {
            if (powerDisplay == null || _showPowerAsPenalty || fromPower == toPower) return;
            powerDisplay.PlayDrain(fromPower, toPower, isFinal, FormatPowerText);
        }

        protected virtual string FormatPowerText(int value) => value.ToString();

        private static readonly IReadOnlyList<AttackHitEvent> DefaultAttackHitEvents =
            new[] { new AttackHitEvent() };

        private UniTask InvokeFallenCallbackAsync(
            Func<EnemyEntity, CancellationToken, UniTask> onFallen,
            CancellationToken ct)
        {
            return onFallen != null ? onFallen(this, ct) : UniTask.CompletedTask;
        }
        
        private async UniTask HandleEnemyFallenAsync(
            Func<EnemyEntity, CancellationToken, UniTask> onFallen,
            CancellationToken ct)
        {
            SetPowerTextVisible(false);
            DisableObjectsWhenDead(true);
            _nodeParent?.SetActivePowerDisplay(false);
            
            _isSetPowerDisplay = false;
            
            await InvokeFallenCallbackAsync(onFallen, ct);
        }

        private CancellationToken BeginHurtReaction(CancellationToken externalToken, out int version)
        {
            CancelHurtReaction();
            _hurtReactionCts = CancellationTokenSource.CreateLinkedTokenSource(externalToken);
            version = ++_hurtReactionVersion;
            return _hurtReactionCts.Token;
        }

        private bool IsCurrentHurtReaction(int version)
            => version == _hurtReactionVersion && _hurtReactionCts != null && !_hurtReactionCts.IsCancellationRequested;

        private void ResetHurtReaction()
        {
            CancelHurtReaction();
            _hurtReactionVersion++;
        }

        private void CancelHurtReaction()
        {
            if (_hurtReactionCts == null)
                return;

            _hurtReactionCts.Cancel();
            _hurtReactionCts.Dispose();
            _hurtReactionCts = null;
        }

        protected void PlayAttackVFX(CancellationToken ct)
        {
            DisableVFX();

            var configs = GetAttackVFXConfigs();
            if (configs != null && configs.Count > 0)
            {
                foreach (var hit in configs)
                    PlayAttackVFXHitAsync(hit, ct).Forget();
            }
        }

        private async UniTask PlayAttackVFXHitAsync(EnemyAttackVFXConfig config, CancellationToken ct)
        {
            var instance = GetAttackVFXInstance(config, out var useOffset);
            if (instance == null) return;

            var didActivate = false;

            try
            {
                if (config.delay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(config.delay), cancellationToken: ct);

                if (useOffset)
                    instance.transform.localPosition = config.offset;

                instance.SetActive(false);
                instance.SetActive(true);
                didActivate = true;

                if (config.autoStopDelay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(config.autoStopDelay), cancellationToken: ct);
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (didActivate && config.autoStopDelay > 0f && instance != null)
                    instance.SetActive(false);
            }
        }

        private void DisableVFX()
        {
            foreach (var pair in _attackVfxInstances)
            {
                if (pair.Value != null)
                    pair.Value.SetActive(false);
            }
        }

        private IReadOnlyList<EnemyAttackVFXConfig> GetAttackVFXConfigs()
        {
            if (_enemyData?.attackVFXs != null && _enemyData.attackVFXs.Count > 0)
                return _enemyData.attackVFXs;

            return null;
        }

        private void SpawnDataAttackVFXs()
        {
            if (_enemyData?.attackVFXs == null)
                return;

            foreach (var config in _enemyData.attackVFXs)
            {
                if (config?.vfxPrefab == null || _attackVfxInstances.ContainsKey(config))
                    continue;

                var parent = config.attachToBowAnchor && bowVfxAnchor != null
                    ? bowVfxAnchor
                    : vfxSlot != null ? vfxSlot : transform;
                var instance = Instantiate(config.vfxPrefab, parent);
                instance.transform.localPosition = config.offset;
                instance.transform.localScale = config.localScale;
                instance.transform.localRotation = Quaternion.Euler(config.rotation);
                instance.SetActive(false);
                _attackVfxInstances.Add(config, instance);
            }
        }

        private GameObject GetAttackVFXInstance(EnemyAttackVFXConfig config, out bool useOffset)
        {
            useOffset = false;
            if (config == null) return null;

            if (_attackVfxInstances.TryGetValue(config, out var instance) && instance != null)
            {
                useOffset = true;
                return instance;
            }

            return null;
        }
        
        /// <param name="worldScale">&gt; 0 = độ lớn scale world mong muốn (bù scale của quái, giữ dấu lật); 0 = scale prefab như cũ.</param>
        public void PlayWeaponHitVfx(GameObject vfxPrefab, Vector3 hitPosition, float worldScale = 0f)
        {
            if (vfxPrefab == null) return;

            if (!_weaponHitVfxInstances.TryGetValue(vfxPrefab, out var instance) || instance == null)
            {
                var parent = vfxSlot != null  ? vfxSlot : transform;
                instance = Instantiate(vfxPrefab, parent);
                _weaponHitVfxInstances[vfxPrefab] = instance;
            }

            instance.transform.position = hitPosition;
            var baseScale = vfxPrefab.transform.localScale;
            if (worldScale > 0f && instance.transform.parent != null)
            {
                var p = instance.transform.parent.lossyScale;
                baseScale = new Vector3(
                    baseScale.x * worldScale / Mathf.Max(0.0001f, Mathf.Abs(p.x)),
                    baseScale.y * worldScale / Mathf.Max(0.0001f, Mathf.Abs(p.y)),
                    baseScale.z * worldScale / Mathf.Max(0.0001f, Mathf.Abs(p.z)));
            }
            instance.transform.localScale = baseScale;
            
            if(instance != null && instance.activeSelf) instance.SetActive(false);
            instance.SetActive(true);
        }

        protected virtual void DisableHitVfx()
        {
            foreach (var hit in _weaponHitVfxInstances)
            {
                hit.Value.SetActive(false);
            }
        }
    }
}
