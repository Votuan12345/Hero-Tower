using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Gameplay;
using HeroTower.Map;
using Lean.Touch;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using HeroTower.Shared;

namespace HeroTower.Player
{
    public class PlayerController : MonoBehaviour
    {
        // ─── Inspector ───────────────────────────────────────────────────────────
        #region Inspector Fields
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 7.25f;
        [SerializeField] private PathType pathType = PathType.Linear;
        [SerializeField] private float powerDuration = 0.35f;

        [Header("References")]
        [SerializeField] private PathVisualizer pathVisualizer;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private PowerDisplay powerDisplay;

        [Header("Input")]
        [SerializeField] private LayerMask nodeLayerMask = ~0;

        [Header("Attack Anim (Phase 1 stub)")]
        [SerializeField] private float playerAttackDuration = 0.5f;
        [SerializeField] private float playerHurtDuration   = 0.3f;
        [SerializeField] private float playerDieDuration    = 0.8f;

        [Header("Hit Reaction")]
        [SerializeField] private Color hitFlashColor = new(1f, 0.15f, 0.1f, 1f);
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.12f;

        [Header("Spine")]
        [SerializeField] private PlayerSpineAnimator spineAnimator;
        [SerializeField] private PlayerAppearanceController appearanceController;

        [Header("Bow")]
        [SerializeField] private float bowStopOffsetBonus = 1.5f;

        [Header("Default Weapon")]
        [SerializeField] private WeaponDataSO unarmedWeaponData;

        [Header("Default Skin")]
        [SerializeField] private SkinDataSO defaultSkinData;

        [Header("VFX Booster")]
        [SerializeField] private GameObject godBlessingVFX;

        [Header("VFX Level Up")]
        [SerializeField] private GameObject vfxPowerUp;

        [Header("VFX Collected")]
        [SerializeField] private GameObject vfxWeaponCollected;
        [SerializeField] private GameObject vfxKey;
        [SerializeField] private GameObject vfxCoin;
        [SerializeField] private GameObject vfxRevive;

        [Header("Rewarded Ads Mock")]
        [SerializeField] private bool mockRewardedAdSuccess = true;
        [SerializeField] private float mockRewardedAdDelay = 0.25f;

        [Header("Slot VFX")]
        [SerializeField] private Transform vfxSlot;

        #endregion

        // ─── Dependencies ─────────────────────────────

        #region  Dependencies
        public PlayerSpineAnimator SpineAnimator => spineAnimator;
        public NodeEffectController NodeEffectController { get; private set; }
        public PathVisualizer PathVisualizer => pathVisualizer;
        public WeaponDataSO CurrentWeaponData { get; private set; }
        public SkinDataSO CurrentSkinData { get; private set; }
        // ─── State ───────────────────────────────────────────────────────────────

        public PlayerStateMachine StateMachine { get; private set; }
        public MapNode CurrentNode { get; private set; }
        public event Action MovementStarted;
        public event Action MovementCompleted;

        [ShowInInspector, ReadOnly] public int CurrentPower { get; private set; }
        public bool IsInputEnabled => _inputEnabled;
        public int GodGuidesPower => _hasProjectedPower ? _projectedPower : CurrentPower;
        public bool MockRewardedAdSuccess => mockRewardedAdSuccess;
        public float MockRewardedAdDelay => mockRewardedAdDelay;

        private Tween _moveTween;
        private Tween _powerTween;
        private bool _isFacingRight;
        private bool _inputEnabled = true;
        private MapNode _hoveredNode;
        private bool _hoveredPathIsValid;
        private Quaternion _initialRotation;
        private Vector3[] _currentWorldPath;
        private Vector3 _lastPosition;
        private Vector3 _currentMoveAnchorWorld;
        private const float PathPointEpsilon = 0.001f;
        private int _projectedPower;
        private bool _hasProjectedPower;

        private readonly Dictionary<WeaponAttackVFXEvent, GameObject> _weaponVfxInstances = new();
        private readonly HashSet<WeaponAttackVFXEvent> _endedStepVfxEvents = new();

        // Weapon
        public WeaponType CurrentWeapon => CurrentWeaponData?.weaponType ?? WeaponType.Unarmed;
        private bool _lastAttackWasA = false;

        // CancellationToken cho combat sequence
        private CancellationTokenSource _interactionCts;
        private CancellationTokenSource _hurtReactionCts;
        private int _hurtReactionVersion;
        private bool _isDying;
        public CancellationToken InteractionToken => _interactionCts?.Token ?? CancellationToken.None;
        private PlayerInteractionHandler _interactionHandler;
        // ─── Helper — Divine Sword mode check ────────────────────────────────────
        public bool LastAttackWasA => _lastAttackWasA;
        private bool IsDivineSwordMode =>
            BoosterManager.Instance != null && BoosterManager.Instance.IsDivineSwordActive;

        #endregion

        #region Lifecycle / Init
        // ─── Lifecycle ───────────────────────────────────────────────────────────
        private void Awake()
        {
            _initialRotation = transform.rotation;
            StateMachine = new PlayerStateMachine(this);
            _interactionHandler = new PlayerInteractionHandler(this);
        }

        private void Start()
        {
            NodeEffectController = GameManager.Instance?.NodeEffectController;
            vfxPowerUp?.SetActive(false);
            vfxRevive?.SetActive(false);
            godBlessingVFX?.SetActive(false);
            vfxKey?.SetActive(false);
            vfxCoin?.SetActive(false);
            vfxWeaponCollected?.SetActive(false);
        }

        private void OnDestroy()
        {
            _moveTween?.Kill();
            _powerTween?.Kill();
            _interactionCts?.Cancel();
            _interactionCts?.Dispose();
            _hurtReactionCts?.Cancel();
            _hurtReactionCts?.Dispose();
        }

        private void Update() => StateMachine.OnUpdate();

        // ─── Init ────────────────────────────────────────────────────────────────

        public void Initialize(MapNode startNode, int startPower, bool isPlayerFaceRight = true)
        {
            _moveTween?.Kill();
            CurrentNode = startNode;
            ClearProjectedPower();
            SetStartPower(startPower);
            transform.position = startNode.transform.position;
            _lastPosition = transform.position;
            _currentMoveAnchorWorld = transform.position;

            _lastAttackWasA = false;
            CurrentWeaponData = unarmedWeaponData;
            CurrentSkinData = defaultSkinData;
            SetInputEnabled(true);
            appearanceController?.Initialize(CurrentSkinData, CurrentWeaponData);
            SwapCombatVFX(CurrentWeaponData);
            ResetInteractionCts();
            ResetHurtReaction();
            _isDying = false;

            SetFacing(isPlayerFaceRight);
            spineAnimator?.PlayIdle();
            spineAnimator?.ShowIdleArrow(false);

            StateMachine.ChangeState(StateMachine.IdleState, force: true);
            RefreshSortingForNode(CurrentNode);

            GameManager.Instance.CheckInteractableSwordBooster();
        }

        // ─── LeanTouch ───────────────────────────────────────────────────────────

        private void OnEnable()
        {
            LeanTouch.OnFingerDown += HandleFingerDown;
            LeanTouch.OnFingerTap += HandleFingerTap;
            LeanTouch.OnFingerUp += HandleFingerUp;
        }

        private void OnDisable()
        {
            LeanTouch.OnFingerDown -= HandleFingerDown;
            LeanTouch.OnFingerTap -= HandleFingerTap;
            LeanTouch.OnFingerUp -= HandleFingerUp;
        }
        #endregion

        #region Event
        private void HandleFingerDown(LeanFinger finger)
        {
            if (!_inputEnabled || finger.IsOverGui) return;

            // ── Divine Sword mode ─────────────────────────────────────────────────
            if (IsDivineSwordMode)
            {
                if (!StateMachine.IsState<PlayerIdleState>()) return;
                var node = GetNodeAtScreenPos(finger.ScreenPosition);
                if (node == null) return;
                if (!node.IsInteractable) return;

                if (BoosterManager.Instance.OnDivineSwordHover(node))
                    BeginHover(node);

                return;
            }

            // ── Normal mode ───────────────────────────────────────────────────────
            var normalNode = GetNodeAtScreenPos(finger.ScreenPosition);
            if (normalNode == null || normalNode == CurrentNode) return;
            if (!normalNode.IsInteractable) return;
            if (!StateMachine.IsState<PlayerIdleState>()) return;
            BeginHover(normalNode);
        }

        private void HandleFingerTap(LeanFinger finger)
        {
            if (!_inputEnabled || finger.IsOverGui) return;

            // ── Divine Sword mode ─────────────────────────────────────────────────
            if (IsDivineSwordMode)
            {
                if (!StateMachine.IsState<PlayerIdleState>()) return;
                var node = GetNodeAtScreenPos(finger.ScreenPosition);
                if (node == null) return;
                BoosterManager.Instance.OnDivineSwordTap(node);
                ClearHover();
                return;
            }

            // ── Normal mode ───────────────────────────────────────────────────────
            if (!StateMachine.IsState<PlayerIdleState>()) return;
            if (_hoveredNode == null) return;
            var hoveredNode = _hoveredNode;
            var isValid = _hoveredPathIsValid;

            if (!isValid)
            {
                NodeEffectController?.ShowInvalidTapEffect(hoveredNode);
                ClearHover();
                return;
            }

            var path = MapController.Current.FindPath(CurrentNode, hoveredNode);
            if (path == null)
            {
                NodeEffectController?.ShowInvalidTapEffect(hoveredNode);
                ClearHover();
                return;
            }

            NodeEffectController?.ShowTapConfirmEffect(hoveredNode);
            ClearHover();
            StartMovement(path);
        }

        private void HandleFingerUp(LeanFinger finger)
        {
            if (!_inputEnabled) return;

            // ── Divine Sword mode ─────────────────────────────────────────────────
            if (IsDivineSwordMode)
            {
                BoosterManager.Instance.OnDivineSwordHoverEnd();
                ClearHover();
                return;
            }

            // ── Normal mode ───────────────────────────────────────────────────────
            ClearHover();
        }
        #endregion

        // ─── Movement  ───────────────────────────
        #region Movement
        private void SetFacing(bool faceRight)
        {
            if (_isFacingRight == faceRight)
                return;

            _isFacingRight = faceRight;

            Vector3 scale = visualRoot.localScale;
            scale.x = Mathf.Abs(scale.x) * (_isFacingRight ? -1 : 1);
            visualRoot.localScale = scale;
        }

        public void FaceTarget(Vector3 targetPosition)
        {
            bool targetIsRight = targetPosition.x >= transform.position.x;
            SetFacing(targetIsRight);
        }

        public void RefreshSortingForCurrentNode() => RefreshSortingForNode(CurrentNode);

        private void RefreshSortingForNode(MapNode node)
        {
            if (node == null) return;
            appearanceController?.SetLayerSorting(GameConst.EntitySortingLayer, node.GetPlayerSortingOrder());
        }

        public void StartMovement(List<MapNode> nodePath, bool resolveOnComplete = true, Action onComplete = null)
        {
            var destination = nodePath[^1];
            StateMachine.MovingState.Setup(nodePath);
            StateMachine.ChangeState(StateMachine.MovingState);
            MovementStarted?.Invoke();
            RefreshSortingForNode(destination);

            foreach (var node in nodePath)
                node.MarkVisited();

            SetProjectedPower(CalculateProjectedPower(destination, CurrentPower));
            _currentMoveAnchorWorld = transform.position;
            var worldPath = MapController.Current.GetFullMovePath(nodePath);
            AlignPathStartToCurrentAnchor(ref worldPath);

            ApplyDestinationStopOffset(destination, ref worldPath);
            AlignFinalPointYToDestination(destination, ref worldPath);

            _currentWorldPath = worldPath;

            var visualPath = BuildVisualPath(transform.position, worldPath);
            pathVisualizer?.ShowPath(visualPath);

            if (worldPath.Length <= 1)
            {
                OnMovementComplete(destination, resolveOnComplete, onComplete);
                return;
            }

            _moveTween?.Kill();
            _moveTween = transform
                .DOPath(worldPath, moveSpeed, pathType)
                .SetSpeedBased()
                .SetEase(Ease.Linear)
                .OnUpdate(() =>
                {
                    pathVisualizer?.UpdateDotsByPlayerPosition(transform.position);

                    Vector3 delta = transform.position - _lastPosition;

                    if (Mathf.Abs(delta.x) > 0.001f)
                    {
                        SetFacing(delta.x > 0);
                    }

                    _lastPosition = transform.position;
                })
                .OnComplete(() => OnMovementComplete(destination, resolveOnComplete, onComplete));
        }

        public void TeleportToNode(MapNode node, bool forceIdle = true)
        {
            if (node == null) return;

            _moveTween?.Kill();
            pathVisualizer?.HidePath();
            ClearHover();
            ClearProjectedPower();

            CurrentNode = node;
            node.MarkVisited();

            transform.position = node.transform.position;
            transform.rotation = _initialRotation;
            _lastPosition = transform.position;
            _currentMoveAnchorWorld = transform.position;
            _currentWorldPath = Array.Empty<Vector3>();
            RefreshSortingForNode(CurrentNode);

            spineAnimator?.PlayIdle();

            if (forceIdle && !StateMachine.IsState<PlayerDeadState>())
                StateMachine.ChangeState(StateMachine.IdleState, force: true);
        }

        private void OnMovementComplete(MapNode destination, bool resolveInteraction = true, Action onComplete = null)
        {
            transform.rotation = _initialRotation;
            CurrentNode = destination;
            _currentMoveAnchorWorld = transform.position;
            MovementCompleted?.Invoke();
            RefreshSortingForNode(CurrentNode);

            if (resolveInteraction)
            {
                ResolveDestinationInteraction();
                onComplete?.Invoke();
                return;
            }

            spineAnimator?.PlayIdle();
            pathVisualizer?.HidePath();
            onComplete?.Invoke();
        }

        private static Vector3[] BuildVisualPath(Vector3 startPos, Vector3[] worldPath)
        {
            if (worldPath == null || worldPath.Length == 0)
                return new[] { startPos };

            var result = new Vector3[worldPath.Length + 1];
            result[0] = startPos;
            worldPath.CopyTo(result, 1);
            return result;
        }

        private void AlignPathStartToCurrentAnchor(ref Vector3[] worldPath)
        {
            if (worldPath == null || worldPath.Length == 0) return;

            var anchor = _currentMoveAnchorWorld;
            if (Vector3.Distance(worldPath[0], anchor) <= PathPointEpsilon)
            {
                worldPath[0] = anchor;
                return;
            }

            var adjusted = new Vector3[worldPath.Length + 1];
            adjusted[0] = anchor;
            Array.Copy(worldPath, 0, adjusted, 1, worldPath.Length);
            worldPath = adjusted;

            CompactConsecutivePathPoints(ref worldPath);
        }

        private static void CompactConsecutivePathPoints(ref Vector3[] path)
        {
            if (path == null || path.Length <= 1) return;

            var compact = new List<Vector3>(path.Length) { path[0] };
            for (int i = 1; i < path.Length; i++)
            {
                if (Vector3.Distance(path[i], compact[^1]) <= PathPointEpsilon) continue;
                compact.Add(path[i]);
            }

            path = compact.ToArray();
        }

        private void ApplyDestinationStopOffset(MapNode destination, ref Vector3[] worldPath)
        {
            if (destination == null || worldPath == null || worldPath.Length < 2) return;

            float entityOffset = destination.GetStopOffset();
            float bowBonus     = destination.HasCombatEntity() ? GetBowStopOffsetBonus() : 0;

            float totalLength = 0f;
            for (int i = 1; i < worldPath.Length; i++)
                totalLength += Vector3.Distance(worldPath[i - 1], worldPath[i]);

            float offset = Mathf.Min(entityOffset + bowBonus, totalLength * 0.8f);
            if (offset <= 0f) return;

            float targetLength = totalLength - offset;
            if (targetLength <= 0f)
            {
                TrimWorldPath(ref worldPath, 1);
                return;
            }

            float accumulated = 0f;
            for (int i = 1; i < worldPath.Length; i++)
            {
                float segLen = Vector3.Distance(worldPath[i - 1], worldPath[i]);
                if (accumulated + segLen >= targetLength)
                {
                    float t = (targetLength - accumulated) / segLen;
                    worldPath[i] = Vector3.Lerp(worldPath[i - 1], worldPath[i], t);
                    TrimWorldPath(ref worldPath, i);
                    return;
                }
                accumulated += segLen;
            }
        }

        private static void AlignFinalPointYToDestination(MapNode destination, ref Vector3[] worldPath)
        {
            if (destination == null || worldPath == null || worldPath.Length == 0) return;

            int lastIndex = worldPath.Length - 1;
            var finalPos = worldPath[lastIndex];
            finalPos.y = destination.transform.position.y;
            worldPath[lastIndex] = finalPos;
        }

        private static void TrimWorldPath(ref Vector3[] path, int newLastIndex)
        {
            if (newLastIndex >= path.Length - 1) return;
            System.Array.Resize(ref path, newLastIndex + 1);
        }
        #endregion

        // ─── Private API ──────────────────────────────────────────────────────────
        private void SetStartPower(int startPower)
        {
            var oldPower = 0;
            CurrentPower = Mathf.Max(0, startPower);

            if (oldPower == CurrentPower) return;

            EventBus<PlayerPowerChangedEvent>.Raise(new PlayerPowerChangedEvent
            {
                OldPower = oldPower,
                NewPower = CurrentPower
            });

            UpdateCurrentPowerTxt(oldPower, false);
        }

        private void UpdateCurrentPowerTxt(int oldPower, bool isAnimated = false)
        {
            if (powerDisplay == null) return;

            _powerTween?.Kill();

            if (!isAnimated)
            {
                powerDisplay.Show(CurrentPower.ToString());
                return;
            }

            var from = oldPower;
            _powerTween = DOTween.To(() => from, x =>
                {
                    from = x;
                    powerDisplay.Show(x.ToString());
                }, CurrentPower, powerDuration)
                .SetEase(Ease.OutCubic);
        }

        private void SwapCombatVFX(WeaponDataSO weaponData)
        {
            DestroySequenceVFX();

            if (weaponData == null) return;

            SpawnSequenceVFX(weaponData.attackA);
            SpawnSequenceVFX(weaponData.attackB);
        }

        private static void DestroyVFX(ref GameObject go)
        {
            if (go == null) return;
            Destroy(go);
            go = null;
        }

        private void SpawnSequenceVFX(WeaponAttackSequence sequence)
        {
            if (sequence?.steps == null) return;

            foreach (var step in sequence.steps)
            {
                if (step == null) continue;

                SpawnVFXEvents(step.vfxEvents);
                SpawnVFXEvents(step.motion?.vfxEvents);
            }
        }

        private void SpawnVFXEvents(IReadOnlyList<WeaponAttackVFXEvent> events)
        {
            if (events == null) return;

            foreach (var evt in events)
            {
                if (evt?.vfxPrefab == null || _weaponVfxInstances.ContainsKey(evt)) continue;

                var go = Instantiate(evt.vfxPrefab, vfxSlot);
                go.transform.localPosition = evt.offset;
                go.transform.localRotation = Quaternion.Euler(evt.localRotation);
                go.transform.localScale = evt.localScale;

                go.SetActive(false);
                _weaponVfxInstances.Add(evt, go);
            }
        }

        private void DestroySequenceVFX()
        {
            foreach (var pair in _weaponVfxInstances)
            {
                if (pair.Value != null)
                    Destroy(pair.Value);
            }

            _weaponVfxInstances.Clear();
            _endedStepVfxEvents.Clear();
        }

        private void PlayAttackStepVFX(WeaponAttackStep step, bool hasSequenceData, bool isAttackA, CancellationToken ct)
        {
            if (hasSequenceData)
            {
                PlayVFXEvents(step?.vfxEvents, ct);
                return;
            }

        }

        private void PlayAttackMotionVFX(WeaponAttackStep step, CancellationToken ct)
        {
            PlayVFXEvents(step?.motion?.vfxEvents, ct);
        }

        private void PlayVFXEvents(IReadOnlyList<WeaponAttackVFXEvent> events, CancellationToken ct)
        {
            if (events == null) return;

            foreach (var evt in events)
            {
                if (evt != null)
                    _endedStepVfxEvents.Remove(evt);

                PlaySequenceVFXAsync(evt, ct).Forget();
            }
        }

        private async UniTaskVoid PlaySequenceVFXAsync(WeaponAttackVFXEvent evt, CancellationToken ct)
        {
            if (evt == null || !_weaponVfxInstances.TryGetValue(evt, out var instance) || instance == null)
                return;

            try
            {
                if (evt.delay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(evt.delay), cancellationToken: ct);

                if (evt.disableOnStepEnd && _endedStepVfxEvents.Contains(evt))
                    return;

                instance.transform.localPosition = evt.offset;
                instance.transform.localRotation = Quaternion.Euler(evt.localRotation);
                instance.transform.localScale = evt.localScale;
                DisableWeaponVFXInstance(instance);
                instance.SetActive(true);

                if (evt.autoDisableAfter > 0f)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(evt.autoDisableAfter), cancellationToken: ct);
                    DisableWeaponVFXInstance(instance);
                }
            }
            catch (OperationCanceledException)
            {
                if (evt.disableOnStepEnd || evt.autoDisableAfter > 0f)
                    DisableWeaponVFXInstance(instance);
            }
        }

        private void DisableStepEndVFX(WeaponAttackStep step)
        {
            DisableStepEndVFXEvents(step?.vfxEvents);
            DisableStepEndVFXEvents(step?.motion?.vfxEvents);
        }

        private void DisableStepEndVFXEvents(IReadOnlyList<WeaponAttackVFXEvent> events)
        {
            if (events == null) return;

            foreach (var evt in events)
                DisableStepEndVFXEvent(evt);
        }

        private void DisableStepEndVFXEvent(WeaponAttackVFXEvent evt)
        {
            if (evt == null || !evt.disableOnStepEnd) return;
            _endedStepVfxEvents.Add(evt);

            if (_weaponVfxInstances.TryGetValue(evt, out var instance) && instance != null)
                DisableWeaponVFXInstance(instance);
        }

        private static void DisableWeaponVFXInstance(GameObject instance)
        {
            if (instance == null) return;
            instance.SetActive(false);
        }

        // ─── Public API ──────────────────────────────────────────────────────────

        public void SetInputEnabled(bool enabled) => _inputEnabled = enabled;

        public void SetPower(int power, bool isVFX = true)
        {
            if (power > 0 && isVFX)
            {
                vfxPowerUp?.SetActive(true);
                AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxGetPoint);
            }

            var oldPower = CurrentPower;
            CurrentPower = Mathf.Max(0, power);

            if (oldPower == CurrentPower) return;

            EventBus<PlayerPowerChangedEvent>.Raise(new PlayerPowerChangedEvent
            {
                OldPower = oldPower,
                NewPower = CurrentPower
            });

            UpdateCurrentPowerTxt(oldPower, true);
        }

        public void ClearProjectedPower()
        {
            _hasProjectedPower = false;
            _projectedPower = 0;
        }

        public void Revive(int revivePower)
        {
            if (!StateMachine.IsState<PlayerDeadState>()) return;
            ResetInteractionCts();
            ResetHurtReaction();
            _isDying = false;

            SetPower(revivePower, false);
            StateMachine.DeadState.OnRevived();
            spineAnimator.PlayIdle();
        }

        public void ShowRevivePowerVFX()
        {
            if (vfxRevive == null) return;
            vfxRevive.SetActive(true);
        }

        public void ForceStop()
        {
            _moveTween?.Kill();
            ResetInteractionCts();
            ClearHover();
            StateMachine.ChangeState(StateMachine.IdleState, force: true);
        }

        public void SetGodBlessingSkin()
        {
            appearanceController.SetGodBlessing(true);
        }

        public void ShowGodBlessingVFX(bool show)
        {
            if (godBlessingVFX == null) return;

            godBlessingVFX.SetActive(show);
        }

        public void ResetInteractionCts()
        {
            _interactionCts?.Cancel();
            _interactionCts?.Dispose();
            _interactionCts = new CancellationTokenSource();
        }

        public void PlayDanceWinLoop()
        {
            spineAnimator?.PlayDanceWinLoop();
        }

        public async UniTask PlayAttackAsync(
            CancellationToken ct,
            Vector3? arrowTarget = null,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit = null)
        {
            AudioManager.Instance.PlayPlayerAttack(CurrentWeapon);
            var hitTasks = new List<UniTask>();

            if (spineAnimator != null)
            {
                bool isA = !_lastAttackWasA;
                bool hasSequenceData = CurrentWeaponData?.GetAttackSequence(isA)?.HasSteps == true;

                void OnStepStarted(WeaponAttackStep step, CancellationToken token)
                {
                    PlayAttackStepVFX(step, hasSequenceData, isA, token);
                    ScheduleAttackStepHits(step, onHit, hitTasks, token);
                }

                void OnStepEnded(WeaponAttackStep step)
                {
                    DisableStepEndVFX(step);
                }

                void OnMotionStarted(WeaponAttackStep step, CancellationToken token)
                {
                    PlayAttackMotionVFX(step, token);
                }

                _lastAttackWasA = !_lastAttackWasA;

                var trigger = (CurrentWeapon == WeaponType.Bow && arrowTarget.HasValue)
                    ? spineAnimator.PlayBowAttackAsync(CurrentWeaponData, isA, arrowTarget.Value, ct, OnStepStarted,
                        OnStepEnded, OnMotionStarted)
                    : spineAnimator.PlayAttackAsync(CurrentWeaponData, isA, ct, OnStepStarted, OnStepEnded,
                        OnMotionStarted);

                await trigger;
            }
            else
            {
                _lastAttackWasA = !_lastAttackWasA;
                ScheduleAttackHit(new AttackHitEvent(), onHit, hitTasks, ct);
                await UniTask.Delay(TimeSpan.FromSeconds(playerAttackDuration), cancellationToken: ct);
            }

            if (hitTasks.Count > 0)
                await UniTask.WhenAll(hitTasks);
        }

        private static void ScheduleAttackStepHits(
            WeaponAttackStep step,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            List<UniTask> hitTasks,
            CancellationToken ct)
        {
            if (onHit == null || hitTasks == null)
                return;

            if (step?.hitEvents == null || step.hitEvents.Count == 0)
                return;

            foreach (var hitEvent in step.hitEvents)
                ScheduleAttackHit(hitEvent, onHit, hitTasks, ct);
        }

        private static void ScheduleAttackHit(
            AttackHitEvent hitEvent,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            List<UniTask> hitTasks,
            CancellationToken ct)
        {
            if (onHit == null || hitTasks == null)
                return;

            hitTasks.Add(PlayAttackHitAsync(hitEvent ?? new AttackHitEvent(), onHit, ct));
        }

        private static async UniTask PlayAttackHitAsync(
            AttackHitEvent hitEvent,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            CancellationToken ct)
        {
            var delay = Mathf.Max(0f, hitEvent?.delay ?? AttackHitEvent.DefaultDelay);
            if (delay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct);

            ct.ThrowIfCancellationRequested();
            await onHit(hitEvent, ct);
        }

        public async UniTask PlayHurtAsync(CancellationToken ct)
        {
            if (_isDying)
                return;

            AudioManager.Instance.PlayPlayerHurt();

            var reactionToken = BeginHurtReaction(ct, out var version);

            try
            {
                if (spineAnimator != null)
                {
                    spineAnimator.PlayHitFlashAsync(hitFlashColor, hitFlashDuration, reactionToken).Forget();
                    await spineAnimator.PlayHurtAsync(reactionToken, returnToIdle: false);
                }
                else
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(playerHurtDuration), cancellationToken: reactionToken);
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (IsCurrentHurtReaction(version) && !_isDying)
                    spineAnimator?.PlayIdle();
            }
        }

        public async UniTask PlayDieAsync(CancellationToken ct)
        {
            _isDying = true;
            CancelHurtReaction();

            AudioManager.Instance.PlayPlayerDie();
            if (spineAnimator != null)
            {
                await spineAnimator.PlayDieAsync(ct);
            }
            else
            {
                await UniTask.Delay(TimeSpan.FromSeconds(playerDieDuration), cancellationToken: ct);
            }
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

        #region SetItem: Weapon/Armor
        public float GetBowStopOffsetBonus() =>
            CurrentWeapon == WeaponType.Bow ? bowStopOffsetBonus : 0f;

        public void SetWeapon(WeaponDataSO weaponData)
        {
            CurrentWeaponData = weaponData != null ? weaponData : unarmedWeaponData;
            appearanceController?.SetWeapon(CurrentWeaponData);

            // Swap VFX
            SwapCombatVFX(CurrentWeaponData);
        }

        public void SetSkin(SkinDataSO skinData)
        {
            CurrentSkinData = skinData != null ? skinData : defaultSkinData;
            appearanceController?.SetSkin(CurrentSkinData);
        }

        public void ResolveCurrentNode()
        {
            ResolveDestinationInteraction();
        }
        #endregion

        // ─── Helpers ─────────────────────────────────────────────────────────────

        private MapNode GetNodeAtScreenPos(Vector2 screenPos)
        {
            var worldPos = UnityEngine.Camera.main.ScreenToWorldPoint(screenPos);
            var hit = Physics2D.OverlapPoint(worldPos, nodeLayerMask);
            return hit?.GetComponent<MapNode>();
        }

        #region Hover
        private void BeginHover(MapNode node)
        {
            ClearHover();

            _hoveredNode = node;
            _hoveredPathIsValid = MapController.Current != null && MapController.Current.HasValidPath(CurrentNode, node);
            NodeEffectController?.ShowHoverEffect(node, _hoveredPathIsValid);
        }

        private void ClearHover()
        {
            if (_hoveredNode != null)
                NodeEffectController?.HideHoverEffect(_hoveredNode);

            _hoveredNode = null;
            _hoveredPathIsValid = false;
        }
        #endregion

        private void ResolveDestinationInteraction()
        {
            _interactionHandler.ResolveDestinationInteraction();
        }


        #region Interaction API
        public void SetProjectedPower(int power)
        {
            _projectedPower = Mathf.Max(0, power);
            _hasProjectedPower = true;
        }

        private int CalculateProjectedPower(MapNode node, int startPower)
        {
            return _interactionHandler.CalculateProjectedPower(node, startPower);
        }

        public void PlayCollectVFX(InteractionResultType type, ItemDataSO itemData)
        {
            if (itemData != null)
            {
                if (itemData.IsEquipment)
                {
                    AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCollectItem);
                    vfxWeaponCollected?.SetActive(true);
                    return;
                }
            }

            switch (type)
            {
                case InteractionResultType.KeyCollected:
                    AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCollectKey);
                    vfxKey?.SetActive(true);
                    break;
                case InteractionResultType.DeBuffCollected:
                case InteractionResultType.Empty:
                    break;
                default:
                    AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCollectItem);
                    vfxCoin?.SetActive(true);
                    break;
            }
        }
        #endregion
    }
}
