using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Player;
using HeroTower.Shared;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Pet
{
    public class PetController : MonoBehaviour, IPetActor
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Vector3 followOffset = new(-0.8f, 0f, 0f);
        [SerializeField, Min(0.01f)] private float followSmoothTime = 0.15f;
        [SerializeField, Min(0f)] private float snapDistance = 6f;
        [SerializeField, Min(0f)] private float moveSpeedThreshold = 0.3f;
        [SerializeField] private Vector3 blockPointOffset = new(0f, 0.5f, 0f);
        [Tooltip("Art spine gốc quay mặt sang phải (quái hiện tại quay trái).")]
        [SerializeField] private bool artFacesRight;

        [Header("Popup")]
        [SerializeField] private HeroTower.UI.DamagePopupView popupPrefab;
        [SerializeField] private Color lossColor = new(1f, 0.25f, 0.2f, 1f);
        [SerializeField] private Vector3 enemyPopupOffset = new(0f, 0.5f, 0f);
        [SerializeField, Min(0.1f)] private float bossSizeMultiplier = 2.2f;
        [SerializeField] private string blockText = "BLOCK";
        [SerializeField] private Color blockColor = Color.white;
        [SerializeField, Min(0f)] private float debuffVfxDuration = 1f;
        [Tooltip("Knight nhiều kill: khoảng cách giữa các popup +N để không chồng lên nhau.")]
        [SerializeField, Min(0f)] private float gainPopupInterval = 0.12f;

        private ObjectPool<HeroTower.UI.DamagePopupView> _popupPool;

        private readonly HashSet<string> _loggedMissing = new();
        private readonly Dictionary<string, bool> _hitEventCache = new();

        private PetDataSO _data;
        private GameObject _visual;
        private SkeletonAnimation _skeleton;
        private EnemyRangedAttack _shooter;
        private Vector3 _velocity;
        private float _idleTime;
        private readonly PetBusyTracker _busy = new();
        private bool _isWin;
        private string _loopAnim;

        public PetRun Run { get; private set; } = PetRun.None;

        public Vector3 Position => transform.position;
        public Vector3 BlockPoint => transform.position + blockPointOffset;

        public int KillRewardBonus(int killCount) => Run.KillRewardBonus(killCount);
        public bool BlocksSneakShot => Run.BlocksSneakShot;
        public bool ShootsTraps => Run.ShootsTraps;
        public bool GuardsAmbush => Run.GuardsAmbush;
        public bool TryConsumeDeathGuard() => Run.TryConsumeDeathGuard();
        public bool HasEnterTalent(bool isFirstPhase) => Run.GetEnterTalent(isFirstPhase) != null;

        private void Awake()
        {
            if (popupPrefab != null)
                _popupPool = new ObjectPool<HeroTower.UI.DamagePopupView>(popupPrefab, transform.parent, prewarm: 2);
        }

        private void OnDestroy() => _popupPool?.Dispose();

        private void OnEnable() => EventBus<LevelCompleteEvent>.Subscribe(HandleLevelComplete);
        private void OnDisable() => EventBus<LevelCompleteEvent>.Unsubscribe(HandleLevelComplete);

        public void BeginRun(PetDataSO data, bool talentsEnabled)
        {
            if (_data != data)
            {
                DestroyVisual();
                _data = data;
                if (data != null)
                    CreateVisual(data);
            }

            _isWin = false;
            _busy.Reset();
            _idleTime = 0f;
            _loopAnim = null;
            Run = data != null ? new PetRun(data.CreateTalent(), talentsEnabled) : PetRun.None;
            gameObject.SetActive(data != null);
            SnapToPlayer();
        }

        public void OnPhaseEntered() => SnapToPlayer();

        public UniTask RunEnterTalentAsync(bool isFirstPhase, PetEnterContext ctx, CancellationToken ct)
        {
            var talent = Run.GetEnterTalent(isFirstPhase);
            return talent != null
                ? RunBusyAsync(() => PetSafeRun.RunAsync(() => talent.RunAsync(ctx, this, ct)))
                : UniTask.CompletedTask;
        }

        public void PlayKillReaction(IReadOnlyList<Vector3> killedAt)
        {
            int bonus = KillRewardBonus(1);
            if (bonus <= 0 || killedAt == null || killedAt.Count == 0) return;

            KillReactionAsync(new List<Vector3>(killedAt), bonus, this.GetCancellationTokenOnDestroy()).Forget();
        }

        private async UniTaskVoid KillReactionAsync(List<Vector3> killedAt, int bonus, CancellationToken ct)
        {
            try
            {
                if (_data is KnightSlimePetSO knight)
                {
                    var orbs = new List<UniTask>(killedAt.Count);
                    foreach (var pos in killedAt)
                        orbs.Add(PetVfx.FlyAsync(knight.swallowOrbVfx, pos, BlockPoint, knight.orbFlyDuration, ct));
                    await UniTask.WhenAll(orbs);
                }

                await PlayAnimAsync(PetAnimRole.Skill, ct, () => ShowGainsStaggeredAsync(killedAt.Count, bonus, ct).Forget());
            }
            catch (System.OperationCanceledException)
            {
            }
        }

        private async UniTaskVoid ShowGainsStaggeredAsync(int count, int bonus, CancellationToken ct)
        {
            float waited = 0f;
            foreach (var delay in PetPopupText.StaggerDelays(count, gainPopupInterval))
            {
                if (delay > waited)
                {
                    if (await UniTask.Delay(System.TimeSpan.FromSeconds(delay - waited), cancellationToken: ct)
                            .SuppressCancellationThrow())
                        return;
                    waited = delay;
                }

                ShowPlayerGain(bonus);
            }
        }

        public UniTask PlayReviveAsync(Vector3 playerCenter, CancellationToken ct, System.Action onHit)
        {
            FaceTarget(playerCenter);
            return PlayAnimAsync(PetAnimRole.Revive, ct, () =>
            {
                if (_data is RedPhoenixPetSO phoenix)
                    PetVfx.Spawn(phoenix.reviveVfx, playerCenter);
                onHit?.Invoke();
            });
        }

        public void ShowPlayerGain(int amount)
        {
            if (player != null && amount > 0)
                player.ShowGainPopup(amount);
        }

        public void ShowEnemyLoss(EnemyEntity enemy, int amount)
        {
            if (enemy == null || amount <= 0) return;

            var position = enemy.transform.position + Vector3.up * enemy.GetDisplayHeight() + enemyPopupOffset;
            ShowPopup(PetPopupText.Loss(amount), lossColor, position, enemy is BossEntity ? bossSizeMultiplier : 1f);
            PlayDebuffVfxAsync(enemy.RelicDebuffVfx).Forget();
        }

        public void ShowBlock() => ShowPopup(blockText, blockColor, BlockPoint);

        private void ShowPopup(string content, Color color, Vector3 position, float sizeMultiplier = 1f)
        {
            if (_popupPool == null)
            {
                LogMissingOnce("popup", "chưa gán popupPrefab trên PetController");
                return;
            }

            var instance = _popupPool.Get();
            instance.PlayText(content, color, position, () => _popupPool.Release(instance), sizeMultiplier);
        }

        private async UniTaskVoid PlayDebuffVfxAsync(GameObject preset)
        {
            if (preset == null) return;

            preset.SetActive(false);
            preset.SetActive(true);
            await UniTask.Delay(System.TimeSpan.FromSeconds(debuffVfxDuration),
                cancellationToken: this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow();
            if (preset != null)
                preset.SetActive(false);
        }

        public void FaceTarget(Vector3 worldPos) => SetFacing(worldPos.x >= transform.position.x);

        public void MoveToGuardPosition(Vector3 worldPos)
        {
            transform.position = worldPos;
            _velocity = Vector3.zero;
        }

        public async UniTask PlayAnimAsync(PetAnimRole role, CancellationToken ct, System.Action onHit = null)
        {
            var feedback = _data != null ? _data.GetFeedback(role) : null;
            var gate = new PetHitGate(() =>
            {
                PlayFeedback(feedback);
                onHit?.Invoke();
            });

            var animName = ResolveAnim(role);
            if (animName == null && feedback == null)
            {
                gate.Finish(ct.IsCancellationRequested);
                return;
            }

            var generation = _busy.Begin();
            Spine.AnimationState.TrackEntryEventDelegate onEvent = null;
            try
            {
                bool waitEvent = animName != null && feedback != null && HasHitEvent(animName, feedback.hitEvent);
                if (!waitEvent && feedback != null)
                    FireAfterDelayAsync(gate, feedback.fallbackHitDelay, ct).Forget();

                if (animName == null)
                {
                    await UniTask.Delay(System.TimeSpan.FromSeconds(feedback.fallbackHitDelay), cancellationToken: ct);
                    return;
                }

                var entry = _skeleton.AnimationState.SetAnimation(0, animName, false);
                _loopAnim = null;
                if (waitEvent)
                {
                    var hitEvent = feedback.hitEvent;
                    onEvent = (e, ev) =>
                    {
                        if (e == entry && ev.Data.Name == hitEvent) gate.Trigger();
                    };
                    _skeleton.AnimationState.Event += onEvent;
                }

                var done = new UniTaskCompletionSource();
                entry.Complete += _ => done.TrySetResult();
                entry.Interrupt += _ => done.TrySetResult();
                entry.End += _ => done.TrySetResult();
                await done.Task.AttachExternalCancellation(ct);
            }
            finally
            {
                if (onEvent != null && _skeleton != null)
                    _skeleton.AnimationState.Event -= onEvent;
                gate.Finish(ct.IsCancellationRequested);
                _busy.End(generation);
            }
        }

        private static async UniTaskVoid FireAfterDelayAsync(PetHitGate gate, float delay, CancellationToken ct)
        {
            try
            {
                await UniTask.Delay(System.TimeSpan.FromSeconds(delay), cancellationToken: ct);
                gate.Trigger();
            }
            catch (System.OperationCanceledException)
            {
            }
        }

        private void PlayFeedback(PetMomentFeedback feedback)
        {
            if (feedback == null) return;

            if (feedback.sfx != null)
                AudioManager.Instance?.PlaySFX(feedback.sfx);
            if (feedback.vibrate)
                EventBus<VibrationRequestedEvent>.Raise(new VibrationRequestedEvent { Type = feedback.vibration });
            if (feedback.cameraShake != CameraShakeType.None)
                EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = feedback.cameraShake });
            PetVfx.Spawn(feedback.vfx, transform.position);
        }

        private bool HasHitEvent(string animName, string eventName)
        {
            if (string.IsNullOrEmpty(eventName)) return false;

            var key = animName + "|" + eventName;
            if (_hitEventCache.TryGetValue(key, out var has)) return has;

            var animation = _skeleton.Skeleton.Data.FindAnimation(animName);
            if (animation != null)
            {
                foreach (var timeline in animation.Timelines)
                {
                    if (timeline is not Spine.EventTimeline eventTimeline) continue;
                    foreach (var e in eventTimeline.Events)
                    {
                        if (e.Data.Name != eventName) continue;
                        has = true;
                        break;
                    }
                }
            }

            if (!has)
                LogMissingOnce("event:" + animName, $"anim '{animName}' không có event '{eventName}' → dùng fallbackHitDelay");
            _hitEventCache[key] = has;
            return has;
        }

        public async UniTask ShootAsync(Vector3 target, CancellationToken ct)
        {
            FaceTarget(target);
            var config = (_data as IceScorpionPetSO)?.shot;

            bool hasShot = _shooter != null && config != null;
            if (!hasShot)
                LogMissingOnce("shooter", "thiếu EnemyRangedAttack trên visual hoặc config đạn → bẫy nổ ngay lúc hit");

            var arrived = new UniTaskCompletionSource();
            var anim = PlayAnimAsync(PetAnimRole.Attack, ct, () =>
            {
                if (!hasShot)
                {
                    arrived.TrySetResult();
                    return;
                }

                FireShotAsync(config, target, arrived, ct).Forget();
            }).Preserve();

            await UniTask.WhenAny(arrived.Task, anim.ContinueWith(() => arrived.Task));
        }

        private async UniTaskVoid FireShotAsync(EnemyRangedAttackConfig config, Vector3 target,
            UniTaskCompletionSource arrived, CancellationToken ct)
        {
            try
            {
                await _shooter.PlayAsync(null, config, target, target, 0f, _ =>
                {
                    arrived.TrySetResult();
                    return UniTask.CompletedTask;
                }, ct);
            }
            finally
            {
                arrived.TrySetResult();
            }
        }

        private void LateUpdate()
        {
            if (_data == null || player == null) return;

            var target = player.transform.position + followOffset;
            if ((target - transform.position).sqrMagnitude > snapDistance * snapDistance)
                SnapToPlayer();
            else if (!_busy.IsBusy)
                transform.position = Vector3.SmoothDamp(transform.position, target, ref _velocity, followSmoothTime);

            if (_busy.IsBusy || _skeleton == null) return;

            bool moving = _velocity.sqrMagnitude > moveSpeedThreshold * moveSpeedThreshold;
            if (moving)
                SetFacing(_velocity.x >= 0f);

            UpdateLoopAnim(moving);
        }

        private void UpdateLoopAnim(bool moving)
        {
            if (_isWin)
            {
                SetLoop(PetAnimRole.Win);
                return;
            }

            if (moving)
            {
                _idleTime = 0f;
                SetLoop(PetAnimRole.Move);
                return;
            }

            _idleTime += Time.deltaTime;
            float interval = _data.anims.idleExtraInterval;
            if (interval > 0f && _idleTime >= interval)
            {
                _idleTime = 0f;
                PlayAnimAsync(PetAnimRole.IdleExtra, this.GetCancellationTokenOnDestroy()).Forget();
                return;
            }

            SetLoop(PetAnimRole.Idle);
        }

        private void SetLoop(PetAnimRole role)
        {
            var animName = ResolveAnim(role);
            if (animName == null || animName == _loopAnim) return;

            _loopAnim = animName;
            _skeleton.AnimationState.SetAnimation(0, animName, true);
        }

        private string ResolveAnim(PetAnimRole role)
        {
            if (_data == null) return null;

            var animName = _data.anims.Get(role);
            if (_skeleton == null || string.IsNullOrEmpty(animName)
                || _skeleton.Skeleton?.Data.FindAnimation(animName) == null)
            {
                LogMissingOnce(role.ToString(), $"thiếu anim '{animName}'");
                return null;
            }

            return animName;
        }

        private async UniTask RunBusyAsync(System.Func<UniTask> action)
        {
            var generation = _busy.Begin();
            try
            {
                await action();
            }
            finally
            {
                _busy.End(generation);
            }
        }

        private void HandleLevelComplete(LevelCompleteEvent evt) => _isWin = _data != null;

        private void SnapToPlayer()
        {
            if (player == null) return;

            transform.position = player.transform.position + followOffset;
            _velocity = Vector3.zero;
        }

        private void SetFacing(bool faceRight)
        {
            if (_visual == null) return;

            var s = _visual.transform.localScale;
            s.x = Mathf.Abs(s.x) * (faceRight == artFacesRight ? 1f : -1f);
            _visual.transform.localScale = s;
        }

        private void CreateVisual(PetDataSO data)
        {
            if (data.visualPrefab == null)
            {
                LogMissingOnce("visual", "thiếu visualPrefab");
                return;
            }

            _visual = Instantiate(data.visualPrefab, transform);
            _visual.transform.localPosition = Vector3.zero;
            _skeleton = _visual.GetComponentInChildren<SkeletonAnimation>();
            _shooter = _visual.GetComponentInChildren<EnemyRangedAttack>();
            if (_skeleton == null)
                LogMissingOnce("skeleton", "visualPrefab không có SkeletonAnimation");
        }

        private void DestroyVisual()
        {
            if (_visual != null)
                Destroy(_visual);

            _visual = null;
            _skeleton = null;
            _shooter = null;
            _loggedMissing.Clear();
            _hitEventCache.Clear();
        }

        private void LogMissingOnce(string key, string message)
        {
            if (_loggedMissing.Add(key))
                GameLogger.LogWarning($"[Pet] '{_data?.petId}': {message}");
        }
    }
}
