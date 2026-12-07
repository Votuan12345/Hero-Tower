using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.Shared;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Pet
{
    public class PetController : MonoBehaviour, IPetActor
    {
        [SerializeField] private PlayerController player;
        [SerializeField, Min(0f)] private float snapDistance = 6f;
        [SerializeField, Min(0f)] private float moveSpeedThreshold = 0.3f;
        [SerializeField, Min(0f)] private float followHysteresis = 0.3f;
        [SerializeField, Min(0.05f)] private float trailRecordStep = 0.2f;
        [SerializeField, Min(0f)] private float followCatchUpGain = 3f;
        [Tooltip("Gần tới khoảng cách giữ: tốc độ tối đa = khoảng còn thiếu × hệ số này (lớn = dừng gắt hơn, nhỏ = trôi êm hơn).")]
        [SerializeField, Min(1f)] private float followArriveGain = 20f;
        [SerializeField, Min(0f)] private float turnHopWait = 0.3f;
        [Tooltip("Pet trước/sau player: chênh lệch sorting (theo công thức map) phải vượt ngưỡng này mới đổi, tránh nháy khi đi ngang qua player.")]
        [SerializeField, Min(0)] private int sortingDeadZone = 5;
        [SerializeField] private Vector2 moveAnimTimeScaleRange = new(0.6f, 2.5f);
        [SerializeField] private Vector3 blockPointOffset = new(0f, 0.5f, 0f);
        [Tooltip("Art spine gốc quay mặt sang phải (quái hiện tại quay trái).")]
        [SerializeField] private bool artFacesRight;

        [Header("Shadow")]
        [Tooltip("Bóng dưới đất (Core/Shadow.prefab). Null = pet không có bóng. Kích thước từng pet: PetDataSO.shadowSize.")]
        [SerializeField] private SpriteRenderer shadowPrefab;
        [Tooltip("Pet cao hơn độ cao bay thường bao nhiêu thì bóng co / nhạt tới mức tối thiểu.")]
        [SerializeField, Min(0.01f)] private float shadowFadeHeight = 4f;
        [SerializeField, Range(0f, 1f)] private float shadowMinScale = 0.5f;
        [SerializeField, Range(0f, 1f)] private float shadowMinAlpha = 0.3f;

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
        [SerializeField] private Color trialZeroColor = new(0.235f, 0.9f, 0.353f, 1f);
        [SerializeField] private Vector3 headPopupOffset = new(0f, 0.3f, 0f);

        private ObjectPool<HeroTower.UI.DamagePopupView> _popupPool;

        private readonly HashSet<string> _loggedMissing = new();
        private readonly Dictionary<string, bool> _hitEventCache = new();

        private PetDataSO _data;
        private GameObject _visual;
        private SkeletonAnimation _skeleton;
        private MeshRenderer _renderer;
        // _visual/_skeleton/_renderer trỏ vào bản đang dùng: chính hoặc win (winVisualPrefab).
        private GameObject _mainVisual;
        private SkeletonAnimation _mainSkeleton;
        private Vector3 _mainBaseScale = Vector3.one;
        private GameObject _winVisual;
        private SkeletonAnimation _winSkeleton;
        private Vector3 _winBaseScale = Vector3.one;
        private GameObject _trail;
        private ParticleSystem[] _trailSystems;
        private Spine.Bone _trailBone;
        private readonly List<ParticleSystemRenderer> _attachedRenderers = new();
        private readonly List<int> _attachedSortingOffsets = new();
        private int _maxAttachedFrontOffset;
        private bool _trailOn;
        private EnemyRangedAttack _shooter;
        private PetFollowLogic _follow;
        private bool _wasBusy;
        private bool _facingRight;
        private bool _inFrontOfPlayer = true;
        private int _hopId;
        private readonly List<Vector3[]> _roads = new();
        private float _idleTime;
        private readonly PetBusyTracker _busy = new();
        private bool _isWin;
        private string _loopAnim;
        private float _lastStepAnimTime = -1f;
        private Spine.TrackEntry _stepEntry;
        private CancellationTokenSource _killCts;
        private readonly List<System.Action> _pendingGains = new();
        private Vector3 _visualBaseScale = Vector3.one;
        private SpriteRenderer _shadow;
        private Vector3 _shadowBaseScale = Vector3.one;
        private Color _shadowColor = Color.white;
        private float _shadowAlpha = 1f;
        // Độ cao pet so với mặt đất khi khác độ cao bay thường (đang nhảy vòng cung / talent bay lên). Null = FlyLift.
        private float? _liftOverride;

        private MushroomGuardVfx _guardVfx;
        private CancellationTokenSource _guardCts;
        private bool _guarding;
        private bool _guardLanded;
        private bool _guardEnding;
        private int _guardBusy;
        private int _bounceId;
        private Vector3 _guardSpot;

        public PetRun Run { get; private set; } = PetRun.None;

        public Vector3 Position => transform.position;
        public Vector3 BlockPoint => transform.position + blockPointOffset;
        public float VisualScale => _data != null ? _data.visualScale : 1f;
        public Vector3 GuardGround => _guarding ? _guardSpot : Position;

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

        private void OnDestroy()
        {
            _popupPool?.Dispose();
            _killCts?.Dispose();
            _guardCts?.Dispose();
        }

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
            UseWinVisual(false);
            CancelKillReactions(false);
            EndGuardNow();
            SetHidden(false);
            _busy.Reset();
            _idleTime = 0f;
            _loopAnim = null;
            Run = data != null ? new PetRun(data.CreateTalent(), talentsEnabled) : PetRun.None;
            gameObject.SetActive(data != null);
            _follow = data != null ? new PetFollowLogic(FollowSettings(data)) : null;
            _wasBusy = false;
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

        // onSwallowed (cộng điểm) chạy đúng 1 lần lúc nuốt; thắng màn giữa chừng thì chạy ngay. Chỉ bỏ qua khi run bị huỷ (BeginRun / huỷ pet).
        public async UniTask PlayKillReactionAsync(IReadOnlyList<Vector3> killedAt, System.Action onSwallowed, CancellationToken ct)
        {
            int bonus = KillRewardBonus(1);
            if (bonus <= 0 || killedAt == null || killedAt.Count == 0)
            {
                onSwallowed?.Invoke();
                return;
            }

            if (_isWin)
            {
                onSwallowed?.Invoke();
                ShowGainsStaggeredAsync(killedAt.Count, bonus, this.GetCancellationTokenOnDestroy()).Forget();
                return;
            }

            _killCts ??= CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            await KillReactionAsync(new List<Vector3>(killedAt), bonus, onSwallowed, _killCts.Token)
                .AttachExternalCancellation(ct).SuppressCancellationThrow();
        }

        // Thắng giữa lúc nuốt: bỏ diễn để sang anim win, vẫn cộng điểm + hiện popup +N.
        private void CancelKillReactions(bool flushGains)
        {
            if (flushGains)
                foreach (var swallow in _pendingGains.ToArray())
                    swallow();
            _pendingGains.Clear();

            _killCts?.Cancel();
            _killCts?.Dispose();
            _killCts = null;
        }

        private async UniTask KillReactionAsync(List<Vector3> killedAt, int bonus, System.Action onSwallowed, CancellationToken ct)
        {
            var destroyCt = this.GetCancellationTokenOnDestroy();
            System.Action swallow = null;
            swallow = () =>
            {
                if (!_pendingGains.Remove(swallow)) return;
                try
                {
                    onSwallowed?.Invoke();
                }
                catch (System.Exception e)
                {
                    Debug.LogException(e);
                }
                ShowGainsStaggeredAsync(killedAt.Count, bonus, destroyCt).Forget();
            };
            _pendingGains.Add(swallow);

            var knight = _data as KnightSlimePetSO;
            var vfx = knight != null ? new SlimeSwallowVfx(knight, _renderer, VisualScale) : null;
            Vector3 Mouth() => knight != null ? GetBonePoint(knight.mouthBone, knight.mouthOffset) : BlockPoint;
            try
            {
                vfx?.StartSuck(Mouth, ct);
                var orbs = vfx?.FlyOrbsAsync(killedAt, Mouth, ct) ?? UniTask.CompletedTask;
                await PlayAnimAsync(PetAnimRole.Skill, ct, () =>
                {
                    vfx?.Gulp(Mouth());
                    swallow();
                });
                await orbs;
            }
            catch (System.OperationCanceledException)
            {
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                swallow();
            }
            finally
            {
                _pendingGains.Remove(swallow);
                vfx?.StopSuck();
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

        // onHit chạy đúng 1 lần; màn diễn lỗi (không phải huỷ) thì vẫn hồi sinh ở cuối để hero không kẹt chết.
        public async UniTask PlayReviveAsync(HeroTower.Camera.CameraController camera, CancellationToken ct, System.Action onHit)
        {
            var show = Run.GetReviveShow();
            if (show == null)
            {
                await PlayDefaultReviveAsync(player.GetCenterPosition(), ct, onHit);
                return;
            }

            bool revived = false;
            void Revive()
            {
                if (revived) return;
                revived = true;
                onHit?.Invoke();
            }

            await RunBusyAsync(() => PetSafeRun.RunAsync(() =>
                show.PlayReviveAsync(new PetReviveContext(player, camera, FollowTarget()), this, Revive, ct)));
            if (!ct.IsCancellationRequested)
                Revive();
        }

        private UniTask PlayDefaultReviveAsync(Vector3 playerCenter, CancellationToken ct, System.Action onHit)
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

        // Cutscene dùng thử: pet hiện dần ở đầu route (cửa), đi theo route rồi dừng cách player đúng khoảng follow.
        // Route rỗng (không tìm được đường) → hiện luôn ở chỗ follow.
        public UniTask PlayTrialEntranceAsync(IReadOnlyList<Vector3> route, UniTask doorOpened, float fadeInDuration,
            float walkSpeed, GameObject heartVfx, bool showZeroPopup, CancellationToken ct)
        {
            if (_data == null || player == null) return UniTask.CompletedTask;

            return RunBusyAsync(() => TrialEntranceAsync(route, doorOpened, fadeInDuration, walkSpeed, heartVfx, showZeroPopup, ct));
        }

        private async UniTask TrialEntranceAsync(IReadOnlyList<Vector3> route, UniTask doorOpened, float fadeInDuration,
            float walkSpeed, GameObject heartVfx, bool showZeroPopup, CancellationToken ct)
        {
            var path = PetTrialPath.TrimEnd(route, FollowDistance);
            if (path.Count == 0)
            {
                SnapToPlayer();
                path.Add(transform.position - FlyLift);
            }

            try
            {
                transform.position = path[0] + FlyLift;
                SetAlpha(0f);
                SetLoop(PetAnimRole.Idle);
                await doorOpened.AttachExternalCancellation(ct);

                float length = PetTrialPath.Length(path);
                float speed = Mathf.Max(0.1f, walkSpeed);
                if (length > 0f) SetLoop(PetAnimRole.Move);
                if (_skeleton != null && _data.moveAnimSpeed > 0f)
                    _skeleton.timeScale = Mathf.Clamp(speed / _data.moveAnimSpeed, moveAnimTimeScaleRange.x, moveAnimTimeScaleRange.y);

                float walked = 0f;
                for (float time = 0f; ; time += Time.deltaTime)
                {
                    SetAlpha(fadeInDuration > 0f ? Mathf.Clamp01(time / fadeInDuration) : 1f);
                    walked = Mathf.Min(length, walked + speed * Time.deltaTime);
                    var ground = PetTrialPath.Evaluate(path, walked, out var direction);
                    if (Mathf.Abs(direction.x) > 0.01f) SetFacing(direction.x > 0f);
                    transform.position = ground + FlyLift;
                    if (_skeleton != null) UpdateSteps();

                    if (walked >= length && time >= fadeInDuration) break;
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                }
            }
            finally
            {
                SetAlpha(1f);
                if (_skeleton != null) _skeleton.timeScale = 1f;
            }

            SetLoop(PetAnimRole.Idle);
            SetFacing(player.IsFacingRight);
            _follow.Reset(transform.position - FlyLift, player.transform.position, player.IsFacingRight);

            var head = HeadPoint();
            if (heartVfx != null)
                PetVfx.MatchSorting(PetVfx.Scale(PetVfx.Spawn(heartVfx, head), VisualScale), _renderer);
            if (showZeroPopup)
                ShowPopup("0", trialZeroColor, head + headPopupOffset);
        }

        private Vector3 HeadPoint()
            => _renderer != null ? new Vector3(transform.position.x, _renderer.bounds.max.y, transform.position.z) : BlockPoint;

        private void SetAlpha(float alpha)
        {
            if (_skeleton != null && _skeleton.Skeleton != null)
                _skeleton.Skeleton.A = alpha;
            _shadowAlpha = alpha;
        }

        // Nấm: nhảy ra đứng giữa player và quái, phồng mũ chờ đạn. Trả về điểm đạn nên nhắm.
        public Vector3 BeginGuard(IReadOnlyList<Vector3> attackers)
        {
            if (_data is not MushroomBuddyPetSO mushroom || player == null) return BlockPoint;

            EndGuardNow();
            _hopId++;
            var xs = new List<float>(attackers?.Count ?? 0);
            if (attackers != null)
                foreach (var a in attackers)
                    xs.Add(a.x);

            var playerPos = player.transform.position;
            float side = MushroomGuardMath.GuardSide(playerPos.x, xs, player.IsFacingRight ? 1f : -1f);
            _guardSpot = MushroomGuardMath.GuardSpot(playerPos, side, mushroom.guardDistance);
            _guarding = true;
            _guardLanded = false;
            _guardEnding = false;
            _guardBusy = _busy.Begin();
            _guardVfx = new MushroomGuardVfx(mushroom, _renderer, VisualScale);
            _guardCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());

            SetFacing(side > 0f);
            GuardHopInAsync(mushroom, _guardCts.Token).Forget();
            return _guardSpot + new Vector3(side * mushroom.capAimOffset.x, mushroom.capAimOffset.y, 0f);
        }

        public void BlockHit(Vector3 from)
        {
            if (!_guarding || _guardEnding || _data is not MushroomBuddyPetSO mushroom)
            {
                FaceTarget(from);
                ShowBlock();
                PlayAnimAsync(PetAnimRole.Protect, this.GetCancellationTokenOnDestroy()).Forget();
                return;
            }

            LandGuard(mushroom);
            var hat = GetBonePoint(mushroom.hatBone, mushroom.hatOffset);
            _guardVfx.Impact(hat, from);
            PlayFeedback(mushroom.protectFeedback);
            ShowPopup(blockText, blockColor, hat);
            BounceAsync(mushroom, from, _guardCts.Token).Forget();
        }

        public void EndGuard()
        {
            if (!_guarding || _guardEnding) return;

            if (_data is not MushroomBuddyPetSO mushroom)
            {
                EndGuardNow();
                return;
            }

            _guardEnding = true;
            GuardHopOutAsync(mushroom, _guardCts.Token).Forget();
        }

        private async UniTaskVoid GuardHopInAsync(MushroomBuddyPetSO mushroom, CancellationToken ct)
        {
            if (await HopAsync(transform.position, () => _guardSpot, mushroom, () => _guardLanded, ct)) return;
            LandGuard(mushroom);
        }

        private void LandGuard(MushroomBuddyPetSO mushroom)
        {
            if (_guardLanded) return;

            _guardLanded = true;
            transform.position = _guardSpot;
            _guardVfx.Land(_guardSpot);

            var protect = ResolveAnim(PetAnimRole.Protect);
            if (protect != null)
            {
                _skeleton.timeScale = 1f;
                _skeleton.AnimationState.SetAnimation(0, protect, false);
                _loopAnim = null;
            }

            _guardVfx.StartAura(() => GetBonePoint(mushroom.hatBone, mushroom.hatOffset), _guardCts.Token);
        }

        private async UniTaskVoid GuardHopOutAsync(MushroomBuddyPetSO mushroom, CancellationToken ct)
        {
            bool landed = _guardLanded;
            _guardLanded = true;
            if (landed)
            {
                _guardVfx.StopAura();
                var idle = ResolveAnim(PetAnimRole.Idle);
                if (idle != null)
                {
                    _skeleton.timeScale = 1f;
                    _skeleton.AnimationState.SetAnimation(0, idle, true).MixDuration = mushroom.deflateDuration;
                    _loopAnim = idle;
                }

                if (await UniTask.Delay(System.TimeSpan.FromSeconds(mushroom.deflateDuration), cancellationToken: ct)
                        .SuppressCancellationThrow())
                    return;
            }

            SetFacing(FollowTarget().x >= transform.position.x);
            if (await HopAsync(transform.position, FollowTarget, mushroom, null, ct)) return;
            EndGuardNow();
        }

        // true = bị huỷ hoặc dừng sớm (stop trả true).
        private async UniTask<bool> HopAsync(Vector3 from, System.Func<Vector3> to, MushroomBuddyPetSO mushroom,
            System.Func<bool> stop, CancellationToken ct)
        {
            var move = ResolveAnim(PetAnimRole.Move);
            if (move != null)
            {
                _skeleton.timeScale = 1f;
                _skeleton.AnimationState.SetAnimation(0, move, true);
                _loopAnim = move;
            }

            try
            {
                for (float t = 0f; t < mushroom.guardHopDuration; t += Time.deltaTime)
                {
                    if (stop != null && stop()) return true;
                    float k = t / mushroom.guardHopDuration;
                    transform.position = PetArc.Evaluate(from, to(), mushroom.guardHopHeight, k);
                    _liftOverride = FlyLift.y + PetArc.Lift(mushroom.guardHopHeight, k);
                    if (await UniTask.Yield(PlayerLoopTiming.Update, ct).SuppressCancellationThrow()) return true;
                }
            }
            finally
            {
                _liftOverride = null;
            }

            if (stop != null && stop()) return true;
            transform.position = to();
            return false;
        }

        private async UniTaskVoid BounceAsync(MushroomBuddyPetSO mushroom, Vector3 from, CancellationToken ct)
        {
            if (_visual == null) return;

            var visual = _visual.transform;
            float push = Mathf.Sign(transform.position.x - from.x) * mushroom.bounceKnockback;
            int id = ++_bounceId;
            for (float t = 0f; t < mushroom.bounceDuration; t += Time.deltaTime)
            {
                float k = Mathf.Sin(t / mushroom.bounceDuration * Mathf.PI);
                ApplyBounce(visual, Vector2.Lerp(Vector2.one, mushroom.bounceScale, k), push * k);
                if (await UniTask.Yield(PlayerLoopTiming.Update, ct).SuppressCancellationThrow() || id != _bounceId) return;
            }

            ApplyBounce(visual, Vector2.one, 0f);
        }

        private void ApplyBounce(Transform visual, Vector2 scale, float offsetX)
        {
            if (visual == null) return;

            float sign = Mathf.Sign(visual.localScale.x);
            visual.localScale = new Vector3(sign * _visualBaseScale.x * scale.x, _visualBaseScale.y * scale.y, _visualBaseScale.z);
            visual.localPosition = new Vector3(offsetX, 0f, 0f);
        }

        private void EndGuardNow()
        {
            if (!_guarding) return;

            _guarding = false;
            _guardEnding = false;
            _guardLanded = false;
            _guardCts?.Cancel();
            _guardCts?.Dispose();
            _guardCts = null;
            _guardVfx?.StopAura();
            _guardVfx = null;
            _bounceId++;
            if (_visual != null)
                ApplyBounce(_visual.transform, Vector2.one, 0f);
            _loopAnim = null;
            _busy.End(_guardBusy);
        }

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

        public Vector3 GetBonePoint(string bone, Vector2 localOffset)
        {
            var spineBone = _skeleton != null && !string.IsNullOrEmpty(bone) ? _skeleton.Skeleton?.FindBone(bone) : null;
            if (spineBone == null)
            {
                LogMissingOnce("bone:" + bone, $"thiếu bone '{bone}' → dùng vị trí pet");
                return Position;
            }

            spineBone.LocalToWorld(localOffset.x, localOffset.y, out float worldX, out float worldY);
            return _skeleton.transform.TransformPoint(worldX, worldY, 0f);
        }

        public void MoveToGuardPosition(Vector3 worldPos)
        {
            transform.position = worldPos;
            _liftOverride = null;
        }

        public void MoveToGuardPosition(Vector3 worldPos, float heightAboveGround)
        {
            transform.position = worldPos;
            _liftOverride = heightAboveGround;
        }

        void IPetActor.PlayMoveLoop() => SetLoop(PetAnimRole.Move);

        public void SetHidden(bool hidden)
        {
            if (_visual != null)
                _visual.SetActive(!hidden);
            if (hidden)
                UpdateTrail(false);
        }

        public async UniTask PlayAnimAsync(PetAnimRole role, CancellationToken ct, System.Action onHit = null,
            System.Action<string> onEvent = null)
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
            Spine.AnimationState.TrackEntryEventDelegate hitListener = null;
            Spine.AnimationState.TrackEntryEventDelegate eventListener = null;
            try
            {
                bool waitEvent = animName != null && feedback != null && HasHitEvent(animName, feedback.hitEvent);
                float speed = role == PetAnimRole.Skill ? Mathf.Max(0.1f, _data.skillAnimSpeed) : 1f;
                if (!waitEvent && feedback != null)
                    FireAfterDelayAsync(gate, feedback.fallbackHitDelay / speed, ct).Forget();

                if (animName == null)
                {
                    await UniTask.Delay(System.TimeSpan.FromSeconds(feedback.fallbackHitDelay / speed), cancellationToken: ct);
                    return;
                }

                _skeleton.timeScale = 1f;
                var entry = _skeleton.AnimationState.SetAnimation(0, animName, false);
                entry.TimeScale = speed;
                _loopAnim = null;
                if (waitEvent)
                {
                    var hitEvent = feedback.hitEvent;
                    hitListener = (e, ev) =>
                    {
                        if (e == entry && ev.Data.Name == hitEvent) gate.Trigger();
                    };
                    _skeleton.AnimationState.Event += hitListener;
                }

                if (onEvent != null)
                {
                    eventListener = (e, ev) =>
                    {
                        if (e != entry) return;
                        try
                        {
                            onEvent(ev.Data.Name);
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogException(ex);
                        }
                    };
                    _skeleton.AnimationState.Event += eventListener;
                }

                var done = new UniTaskCompletionSource();
                entry.Complete += _ => done.TrySetResult();
                entry.Interrupt += _ => done.TrySetResult();
                entry.End += _ => done.TrySetResult();
                await done.Task.AttachExternalCancellation(ct);
            }
            finally
            {
                if (_skeleton != null)
                {
                    if (hitListener != null) _skeleton.AnimationState.Event -= hitListener;
                    if (eventListener != null) _skeleton.AnimationState.Event -= eventListener;
                }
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

        public void PlayFeedback(PetMomentFeedback feedback)
        {
            if (feedback == null) return;

            if (feedback.sfx != null)
                AudioManager.Instance?.PlaySFX(feedback.sfx);
            if (feedback.vibrate)
                EventBus<VibrationRequestedEvent>.Raise(new VibrationRequestedEvent { Type = feedback.vibration });
            if (feedback.cameraShake != CameraShakeType.None)
                EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = feedback.cameraShake });
            PetVfx.Scale(PetVfx.Spawn(feedback.vfx, transform.position), VisualScale);
        }

        public bool HasAnimEvent(PetAnimRole role, string eventName)
        {
            var animName = ResolveAnim(role);
            return animName != null && HasHitEvent(animName, eventName);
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
                LogMissingOnce("event:" + animName + "|" + eventName, $"anim '{animName}' không có event '{eventName}'");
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
            if (_data == null || player == null || _follow == null) return;

            TickFollow();
            UpdateShadow();
        }

        private void TickFollow()
        {
            SyncSortingWithPlayer();

            var playerPos = player.transform.position;
            // Bận (talent / chắn đạn): giữ vị trí talent đặt, kể cả khi ở xa player (Reaper dịch chuyển tới quái).
            if (_busy.IsBusy)
            {
                _follow.Observe(playerPos, player.IsFacingRight);
                _wasBusy = true;
                UpdateTrail(false);
                return;
            }

            if (_wasBusy)
            {
                _wasBusy = false;
                _follow.Resume(transform.position - FlyLift);
            }

            if (_follow.Tick(playerPos, player.IsFacingRight, Time.deltaTime))
                SnapToPlayer();
            transform.position = _follow.Ground + FlyLift;
            _liftOverride = null;

            bool moving = _follow.Speed > moveSpeedThreshold;
            UpdateTrail(moving && !_isWin);

            if (_skeleton == null) return;

            // Đang tương tác (combat, boss gầm…) player đứng yên nhưng chưa xong lượt → không nhảy ra sau lưng.
            if (!_isWin && _follow.WantsTurnHop && !player.IsInputLocked(PlayerInputLock.Busy) && TryTurnHop(playerPos)) return;

            SetFacing(_follow.FacingRight);
            UpdateLoopAnim(moving);
            _skeleton.timeScale = moving ? MoveAnimTimeScale() : 1f;
            UpdateSteps();
        }

        private bool TryTurnHop(Vector3 playerPos)
        {
            _follow.MarkTurnHandled();
            var spot = PetFollowMath.BehindSpot(playerPos, player.IsFacingRight, FollowDistance, CollectRoads());
            if (!spot.HasValue) return false;

            RunBusyAsync(() => TurnHopAsync(spot.Value, this.GetCancellationTokenOnDestroy())).Forget();
            return true;
        }

        private async UniTask TurnHopAsync(Vector3 ground, CancellationToken ct)
        {
            int id = ++_hopId;
            var from = transform.position;
            var to = ground + FlyLift;
            SetFacing(to.x >= from.x);
            SetLoop(PetAnimRole.Move);
            _skeleton.timeScale = 1f;

            try
            {
                for (float t = 0f; t < _data.turnHopDuration; t += Time.deltaTime)
                {
                    float k = t / _data.turnHopDuration;
                    transform.position = PetArc.Evaluate(from, to, _data.turnHopHeight, k);
                    _liftOverride = FlyLift.y + PetArc.Lift(_data.turnHopHeight, k);
                    if (await UniTask.Yield(PlayerLoopTiming.Update, ct).SuppressCancellationThrow() || id != _hopId) return;
                }
            }
            finally
            {
                if (id == _hopId) _liftOverride = null;
            }

            transform.position = to;
            SetFacing(player.IsFacingRight);
            _follow.Reset(ground, player.transform.position, player.IsFacingRight);
        }

        private IReadOnlyList<Vector3[]> CollectRoads()
        {
            _roads.Clear();
            var node = player.CurrentNode;
            var map = MapController.Current;
            if (node == null || map == null) return _roads;

            foreach (var neighbor in node.Neighbors)
            {
                if (neighbor == null) continue;

                var points = new List<Vector3> { node.transform.position };
                points.AddRange(map.GetWaypoints(node, neighbor));
                points.Add(neighbor.transform.position);
                _roads.Add(points.ToArray());
            }

            return _roads;
        }

        private float FollowDistance => Mathf.Max(0.5f, Mathf.Abs(_data.followOffset.x));
        private Vector3 FlyLift => new(0f, _data.followOffset.y, 0f);

        private PetFollowSettings FollowSettings(PetDataSO data) => new()
        {
            Distance = Mathf.Max(0.5f, Mathf.Abs(data.followOffset.x)),
            Hysteresis = followHysteresis,
            RecordStep = trailRecordStep,
            Speed = data.followSpeed,
            MaxSpeed = Mathf.Max(data.followSpeed, data.maxFollowSpeed),
            CatchUpGain = followCatchUpGain,
            ArriveGain = followArriveGain,
            AccelTime = data.followSmoothTime,
            TeleportDistance = snapDistance,
            TurnWait = turnHopWait,
        };

        private void UpdateSteps()
        {
            var entry = _skeleton.AnimationState.GetCurrent(0);
            var animName = entry?.Animation.Name;
            bool isWin = animName == _data.anims.win;
            var vfx = isWin && _data.winStepVfx != null ? _data.winStepVfx : _data.stepVfx;
            var times = isWin ? _data.winStepTimes : animName == _data.anims.move ? _data.moveStepTimes : null;
            if (entry == null || vfx == null || times == null || entry.Animation.Duration <= 0f)
            {
                _stepEntry = null;
                return;
            }

            float time = entry.TrackTime % entry.Animation.Duration;
            if (entry == _stepEntry && PetStepClock.CountCrossed(_lastStepAnimTime, time, entry.Animation.Duration, times) > 0)
            {
                var offset = _data.stepOffset * VisualScale;
                if (!_facingRight)
                    offset.x = -offset.x;
                PetVfx.MatchSorting(PetVfx.Scale(PetVfx.Spawn(vfx, transform.position + (Vector3)offset), VisualScale), _renderer);
                if (!isWin && _data.stepSfx != null)
                    AudioManager.Instance?.PlaySFX(_data.stepSfx);
            }

            _stepEntry = entry;
            _lastStepAnimTime = time;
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
            _hopId++;
            _liftOverride = null;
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

        private void HandleLevelComplete(LevelCompleteEvent evt)
        {
            _isWin = _data != null;
            CancelKillReactions(true);
            EndGuardNow();
            if (_isWin)
            {
                UseWinVisual(true);
                if (_data.winSfx != null)
                    AudioManager.Instance?.PlaySFX(_data.winSfx);
            }
        }

        private void UseWinVisual(bool win)
        {
            if (_data == null || _data.winVisualPrefab == null || _mainVisual == null) return;
            if (win && _winVisual == null)
                CreateWinVisual(_data);
            if (_winVisual == null) return;

            var next = win ? _winVisual : _mainVisual;
            if (_visual == next) return;

            float facing = _visual != null ? Mathf.Sign(_visual.transform.localScale.x) : 1f;
            if (_visual != null)
                _visual.SetActive(false);

            _visual = next;
            _skeleton = win ? _winSkeleton : _mainSkeleton;
            _renderer = _skeleton != null ? _skeleton.GetComponent<MeshRenderer>() : null;
            _visualBaseScale = win ? _winBaseScale : _mainBaseScale;
            _visual.transform.localScale = new Vector3(facing * _visualBaseScale.x, _visualBaseScale.y, _visualBaseScale.z);
            _visual.transform.localPosition = Vector3.zero;
            _visual.SetActive(true);
            _loopAnim = null;
        }

        private void CreateWinVisual(PetDataSO data)
        {
            _winVisual = Instantiate(data.winVisualPrefab, transform);
            _winVisual.transform.localPosition = Vector3.zero;
            var baseScale = _winVisual.transform.localScale * data.visualScale;
            _winBaseScale = new Vector3(Mathf.Abs(baseScale.x), baseScale.y, baseScale.z);
            _winSkeleton = _winVisual.GetComponentInChildren<SkeletonAnimation>();
            if (_winSkeleton == null)
                LogMissingOnce("winSkeleton", "winVisualPrefab không có SkeletonAnimation");

            if (data.winVfx != null)
            {
                var vfx = Instantiate(data.winVfx, _winVisual.transform);
                vfx.transform.localPosition = data.winVfxOffset;
                AttachSorting(vfx);
            }

            _winVisual.SetActive(false);
        }

        private void SnapToPlayer()
        {
            if (player == null || _follow == null) return;

            _hopId++;
            var playerPos = player.transform.position;
            var spot = PetFollowMath.BehindSpot(playerPos, player.IsFacingRight, FollowDistance, CollectRoads());
            if (spot.HasValue) _follow.Reset(spot.Value, playerPos, player.IsFacingRight);
            else _follow.Snap(playerPos, player.IsFacingRight);
            transform.position = _follow.Ground + FlyLift;
            _liftOverride = null;
            SetFacing(player.IsFacingRight);
        }

        private Vector3 FollowTarget()
            => _follow != null ? _follow.RestSpot(player.transform.position) + FlyLift : player.transform.position;

        private float MoveAnimTimeScale()
        {
            if (_data.moveAnimSpeed <= 0f) return 1f;

            return Mathf.Clamp(_follow.Speed / _data.moveAnimSpeed, moveAnimTimeScaleRange.x, moveAnimTimeScaleRange.y);
        }

        // Pet sau lưng player (theo công thức sorting của map: y cao hơn / cùng y mà x nhỏ hơn) → vẽ dưới player.
        // Sau lưng: −1 dành cho vật gắn trên lưng hero (SortingOffsetFollower, vd. cánh Chrono), nên pet ở −2
        // và lùi thêm phần aura vẽ trước pet, để aura cũng không chạm −1 / player.
        private void SyncSortingWithPlayer()
        {
            var playerRenderer = player.SpineAnimator != null ? player.SpineAnimator.MainRenderer : null;
            if (_renderer == null || playerRenderer == null) return;

            var feet = _busy.IsBusy ? transform.position - FlyLift : _follow.Ground;
            int depth = MapNode.GetWorldSortingOrder(feet) - MapNode.GetWorldSortingOrder(player.transform.position);
            if (depth > sortingDeadZone) _inFrontOfPlayer = true;
            else if (depth < -sortingDeadZone) _inFrontOfPlayer = false;

            _renderer.sortingLayerID = playerRenderer.sortingLayerID;
            _renderer.sortingOrder = playerRenderer.sortingOrder + (_inFrontOfPlayer ? 1 : -2 - _maxAttachedFrontOffset);

            for (int i = 0; i < _attachedRenderers.Count; i++)
            {
                _attachedRenderers[i].sortingLayerID = _renderer.sortingLayerID;
                _attachedRenderers[i].sortingOrder = _renderer.sortingOrder + _attachedSortingOffsets[i];
            }
        }

        private void SetFacing(bool faceRight)
        {
            _facingRight = faceRight;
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
            var baseScale = _visual.transform.localScale * data.visualScale;
            _visual.transform.localScale = baseScale;
            _visualBaseScale = new Vector3(Mathf.Abs(baseScale.x), baseScale.y, baseScale.z);
            _skeleton = _visual.GetComponentInChildren<SkeletonAnimation>();
            _renderer = _skeleton != null ? _skeleton.GetComponent<MeshRenderer>() : null;
            _mainVisual = _visual;
            _mainSkeleton = _skeleton;
            _mainBaseScale = _visualBaseScale;
            _shooter = _visual.GetComponentInChildren<EnemyRangedAttack>();
            if (_skeleton == null)
                LogMissingOnce("skeleton", "visualPrefab không có SkeletonAnimation");

            if (data.moveTrailVfx != null)
            {
                _trail = PetVfx.Scale(Instantiate(data.moveTrailVfx, transform), data.visualScale);
                _trailSystems = _trail.GetComponentsInChildren<ParticleSystem>(true);
                if (!string.IsNullOrEmpty(data.trailBone) && _skeleton != null)
                {
                    _trailBone = _skeleton.Skeleton.FindBone(data.trailBone);
                    if (_trailBone == null)
                        LogMissingOnce("trailBone", $"không có bone '{data.trailBone}' cho trail");
                }
                AttachSorting(_trail);
                _trailOn = true;
                UpdateTrail(false);
            }

            // Con của visual: ẩn / lật / nảy cùng pet.
            if (data.auraVfx != null && _visual != null)
            {
                var aura = Instantiate(data.auraVfx, _visual.transform);
                aura.transform.localPosition = data.auraOffset;
                AttachSorting(aura);
            }

            CreateShadow(data);
        }

        private void CreateShadow(PetDataSO data)
        {
            if (data.shadowSize.x <= 0f || data.shadowSize.y <= 0f) return;
            if (shadowPrefab == null)
            {
                LogMissingOnce("shadow", "chưa gán shadowPrefab trên PetController");
                return;
            }

            _shadow = Instantiate(shadowPrefab, transform);
            var spriteSize = _shadow.sprite != null ? (Vector2)_shadow.sprite.bounds.size : Vector2.one;
            var size = data.shadowSize * data.visualScale;
            _shadowBaseScale = new Vector3(size.x / Mathf.Max(0.001f, spriteSize.x), size.y / Mathf.Max(0.001f, spriteSize.y), 1f);
            _shadowColor = _shadow.color;
            _shadowAlpha = 1f;
        }

        private void UpdateShadow()
        {
            if (_shadow == null) return;

            bool show = _visual != null && _visual.activeSelf;
            if (_shadow.gameObject.activeSelf != show)
                _shadow.gameObject.SetActive(show);
            if (!show) return;

            float lift = _liftOverride ?? FlyLift.y;
            var offset = _data.shadowOffset * VisualScale;
            if (!_facingRight)
                offset.x = -offset.x;
            _shadow.transform.position = transform.position + new Vector3(offset.x, offset.y - lift, 0f);

            float fade = PetShadowMath.Fade(lift - FlyLift.y, shadowFadeHeight);
            _shadow.transform.localScale = _shadowBaseScale * Mathf.Lerp(1f, shadowMinScale, fade);
            var color = _shadowColor;
            color.a *= Mathf.Lerp(1f, shadowMinAlpha, fade) * _shadowAlpha;
            _shadow.color = color;
        }

        // sortingOrder trên prefab = độ lệch so với pet; cập nhật mỗi frame trong SyncSortingWithPlayer.
        private void AttachSorting(GameObject vfx)
        {
            foreach (var r in vfx.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                _attachedRenderers.Add(r);
                _attachedSortingOffsets.Add(r.sortingOrder);
                _maxAttachedFrontOffset = Mathf.Max(_maxAttachedFrontOffset, r.sortingOrder);
            }
        }

        private void UpdateTrail(bool on)
        {
            if (_trail == null) return;

            if (_trailBone != null && _skeleton == _mainSkeleton && _visual.activeSelf)
            {
                _trail.transform.position = _trailBone.GetWorldPosition(_skeleton.transform);
            }
            else
            {
                var offset = _data.trailOffset * VisualScale;
                if (!_facingRight)
                    offset.x = -offset.x;
                _trail.transform.localPosition = offset;
            }

            if (_trailOn == on) return;

            _trailOn = on;
            foreach (var system in _trailSystems)
            {
                if (on) system.Play(false);
                else system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void DestroyVisual()
        {
            if (_mainVisual != null)
                Destroy(_mainVisual);
            if (_winVisual != null)
                Destroy(_winVisual);
            if (_trail != null)
                Destroy(_trail);
            if (_shadow != null)
                Destroy(_shadow.gameObject);

            _visual = null;
            _shadow = null;
            _mainVisual = null;
            _mainSkeleton = null;
            _winVisual = null;
            _winSkeleton = null;
            _trail = null;
            _trailSystems = null;
            _trailBone = null;
            _attachedRenderers.Clear();
            _attachedSortingOffsets.Clear();
            _maxAttachedFrontOffset = 0;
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
