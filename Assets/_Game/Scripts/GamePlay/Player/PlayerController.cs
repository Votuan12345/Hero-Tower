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
using UnityEngine;
using HeroTower.Shared;

namespace HeroTower.Player
{
    public class PlayerController : MonoBehaviour
    {
        // ─── Inspector ───────────────────────────────────────────────────────────
        #region Inspector Field

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 7.25f;
        [SerializeField, Min(1)] private int longPathBoostStartStepCount = 3;
        [SerializeField, Min(1)] private int longPathBoostMaxStepCount = 7;
        [SerializeField, Min(1f)] private float longPathMaxSpeedMultiplier = 3f;
        [SerializeField] private PathType pathType = PathType.Linear;
        [SerializeField, Min(0f)] private float nearNodeCenterThreshold = 0.2f;
        [SerializeField, Min(0f)] private float nearNodeCenterXOffset = 0.5f;
        [SerializeField] private float powerDuration = 0.35f;
        
        [Header("References")]
        [SerializeField] private PathVisualizer pathVisualizer;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private PowerDisplay powerDisplay;

        [Header("Input")]
        [SerializeField] private LayerMask nodeLayerMask = ~0;

        [Header("Attack Anim (Phase 1 stub)")]
        [SerializeField] private float playerAttackDuration = 0.5f;
        [SerializeField] private float playerHurtDuration = 0.3f;
        [SerializeField] private float playerDieDuration = 0.8f;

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
        [SerializeField] private GameObject vfxCollectItem;
        [SerializeField] private GameObject vfxRevive;

        [Header("VFX Die")]
        [SerializeField] private GameObject vfxDeath;
        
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
        private const float SortingMarkerSearchDistance = 0.15f;
        private int _projectedPower;
        private bool _hasProjectedPower;

        private UnityEngine.Camera _mainCamera;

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
        private PlayerWeaponVFXController _weaponVFXController;
        // ─── Helper — Booster mode check ────────────────────────────────────
        private bool _isGodBlessing; 
        public bool LastAttackWasA => _lastAttackWasA;
        private bool IsDivineSwordMode =>
            BoosterManager.Instance != null && BoosterManager.Instance.IsDivineSwordActive;

        private readonly struct PathSortingMarker
        {
            public readonly int WaypointIndex;
            public readonly MapNode Node;

            public PathSortingMarker(int waypointIndex, MapNode node)
            {
                WaypointIndex = waypointIndex;
                Node = node;
            }
        }

        #endregion

        #region Lifecycle / Init
        // ─── Lifecycle ───────────────────────────────────────────────────────────
        private void Awake()
        {
            _initialRotation = transform.rotation;
            StateMachine = new PlayerStateMachine(this);
            _interactionHandler = new PlayerInteractionHandler(this);
            _weaponVFXController = new PlayerWeaponVFXController(vfxSlot);
            _mainCamera = UnityEngine.Camera.main;
        }

        private void Start()
        {
            NodeEffectController = GameManager.Instance?.NodeEffectController;
            vfxPowerUp?.SetActive(false);
            vfxRevive?.SetActive(false);
            godBlessingVFX?.SetActive(false);
            vfxKey?.SetActive(false);
            vfxCollectItem?.SetActive(false);
            vfxWeaponCollected?.SetActive(false);
            vfxDeath?.SetActive(false);
        }

        private void OnDestroy()
        {
            _moveTween?.Kill();
            _powerTween?.Kill();
            _interactionCts?.Cancel();
            _interactionCts?.Dispose();
            _hurtReactionCts?.Cancel();
            _hurtReactionCts?.Dispose();
            _weaponVFXController?.DestroySequenceVFX();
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
            _isGodBlessing = false;
            SetInputEnabled(true);
            appearanceController?.Initialize(CurrentSkinData, CurrentWeaponData);
            _weaponVFXController.SwapCombatVFX(CurrentWeaponData);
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
            EventBus<PlayerTargetSelectedEvent>.Raise(new PlayerTargetSelectedEvent
            {
                NodeId = hoveredNode.NodeId,
                HasCombatEntity = hoveredNode.HasCombatEntity()
            });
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

        public async UniTask MoveToPrincessInteractionPointAsync(PrincessEntity princess, CancellationToken ct)
        {
            if (princess == null) return;

            var targetPosition = GetPrincessInteractionPosition(princess);
            await MoveToWorldPositionAsync(targetPosition, ct);
        }

        private Vector3 GetPrincessInteractionPosition(PrincessEntity princess)
        {
            var princessPosition = princess.transform.position;
            var side = transform.position.x < princessPosition.x ? -1f : 1f;

            if (Mathf.Approximately(transform.position.x, princessPosition.x))
                side = _isFacingRight ? -1f : 1f;

            var targetPosition = princessPosition + Vector3.right * side * Mathf.Max(0f, princess.StopOffset);
            targetPosition.z = transform.position.z;
            return targetPosition;
        }

        private async UniTask MoveToWorldPositionAsync(Vector3 targetPosition, CancellationToken ct)
        {
            _moveTween?.Kill();
            pathVisualizer?.HidePath();
            ClearHover();

            var sqrDistance = (transform.position - targetPosition).sqrMagnitude;
            if (sqrDistance <= PathPointEpsilon * PathPointEpsilon)
            {
                transform.position = targetPosition;
                _lastPosition = targetPosition;
                _currentMoveAnchorWorld = targetPosition;
                return;
            }

            spineAnimator?.PlayMove();
            _lastPosition = transform.position;

            var tween = transform
                .DOMove(targetPosition, moveSpeed)
                .SetSpeedBased()
                .SetEase(Ease.Linear)
                .OnUpdate(() =>
                {
                    var delta = transform.position - _lastPosition;
                    if (Mathf.Abs(delta.x) > 0.001f)
                        SetFacing(delta.x > 0);

                    _lastPosition = transform.position;
                });

            _moveTween = tween;

            try
            {
                await tween.ToUniTask(cancellationToken: ct);
            }
            catch (OperationCanceledException)
            {
                tween.Kill();
                throw;
            }

            transform.rotation = _initialRotation;
            _currentMoveAnchorWorld = transform.position;
        }

        public void RefreshSortingForCurrentNode() => RefreshSortingForNode(CurrentNode);

        private void RefreshSortingForNode(MapNode node)
        {
            if (node == null) return;
            appearanceController?.SetLayerSorting(GameConst.EntitySortingLayer, node.GetPlayerSortingOrder(transform.position));
        }

        public void StartMovement(
            List<MapNode> nodePath,
            bool resolveOnComplete = true,
            Action onComplete = null,
            bool showPath = true,
            bool updateProjectedPower = true)
        {
            var destination = nodePath[^1];
            StateMachine.MovingState.Setup(nodePath);
            StateMachine.ChangeState(StateMachine.MovingState);
            MovementStarted?.Invoke();
            RefreshSortingForNode(CurrentNode);

            foreach (var node in nodePath)
                node.MarkVisited();

            if (updateProjectedPower)
                SetProjectedPower(CalculateProjectedPower(destination, CurrentPower));
            else
                ClearProjectedPower();

            _currentMoveAnchorWorld = transform.position;
            var worldPath = MapController.Current.GetFullMovePath(nodePath);
            AlignPathStartToCurrentAnchor(ref worldPath);

            ApplyDestinationStopOffset(destination, ref worldPath);
            AlignFinalPointYToDestination(destination, ref worldPath);
            PushFinalPointAwayFromDestinationCenter(destination, ref worldPath);

            _currentWorldPath = worldPath;
            var sortingMarkers = BuildPathSortingMarkers(nodePath, worldPath);
            var nextSortingMarkerIndex = 0;

            void ApplySortingMarkersUpTo(int waypointIndex)
            {
                while (nextSortingMarkerIndex < sortingMarkers.Count &&
                       sortingMarkers[nextSortingMarkerIndex].WaypointIndex <= waypointIndex)
                {
                    RefreshSortingForNode(sortingMarkers[nextSortingMarkerIndex].Node);
                    nextSortingMarkerIndex++;
                }
            }

            var visualPath = BuildVisualPath(transform.position, worldPath);
            if (showPath)
                pathVisualizer?.ShowPath(visualPath);
            else
                pathVisualizer?.HidePath();

            if (worldPath.Length <= 1)
            {
                OnMovementComplete(destination, resolveOnComplete, onComplete);
                return;
            }
            
            float effectiveMoveSpeed = GetMoveSpeedForPath(nodePath);
            
            _moveTween?.Kill();
            _moveTween = transform
                .DOPath(worldPath, effectiveMoveSpeed, pathType)
                .SetSpeedBased()
                .SetEase(Ease.Linear)
                .OnWaypointChange(ApplySortingMarkersUpTo)
                .OnUpdate(() =>
                {
                    if (showPath)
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

        public async UniTask MoveToNodeWithoutInteractionAsync(MapNode destination, CancellationToken ct)
        {
            if (destination == null)
                return;

            ct.ThrowIfCancellationRequested();

            if (MapController.Current == null || CurrentNode == null)
            {
                GameLogger.LogWarning("[PlayerController] Missing map/current node. Fallback teleport for booster movement.");
                TeleportToNode(destination, forceIdle: false);
                return;
            }

            var path = MapController.Current.FindPath(CurrentNode, destination);
            if (path == null || path.Count == 0)
            {
                GameLogger.LogWarning($"[PlayerController] Could not find path to {destination.NodeId}. Fallback teleport for booster movement.");
                TeleportToNode(destination, forceIdle: false);
                return;
            }

            var completion = new UniTaskCompletionSource();

            try
            {
                StartMovement(
                    path,
                    resolveOnComplete: false,
                    onComplete: () => completion.TrySetResult(),
                    showPath: true,
                    updateProjectedPower: false);

                await completion.Task.AttachExternalCancellation(ct);
            }
            catch (OperationCanceledException)
            {
                _moveTween?.Kill();
                throw;
            }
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

        private static List<PathSortingMarker> BuildPathSortingMarkers(List<MapNode> nodePath, Vector3[] worldPath)
        {
            var markers = new List<PathSortingMarker>();
            if (nodePath == null || nodePath.Count <= 2) return markers;
            if (worldPath == null || worldPath.Length == 0) return markers;

            var searchStartIndex = 0;
            for (int i = 1; i < nodePath.Count - 1; i++)
            {
                var node = nodePath[i];
                if (node == null) continue;

                if (!TryFindPathPointIndex(worldPath, node.transform.position, searchStartIndex, out var waypointIndex))
                    continue;

                markers.Add(new PathSortingMarker(waypointIndex, node));
                searchStartIndex = Mathf.Min(waypointIndex + 1, worldPath.Length - 1);
            }

            return markers;
        }

        private static bool TryFindPathPointIndex(
            Vector3[] worldPath,
            Vector3 targetPosition,
            int startIndex,
            out int waypointIndex)
        {
            waypointIndex = -1;
            if (worldPath == null || worldPath.Length == 0) return false;

            var from = Mathf.Clamp(startIndex, 0, worldPath.Length - 1);
            var bestSqrDistance = float.MaxValue;
            for (int i = from; i < worldPath.Length; i++)
            {
                var sqrDistance = (worldPath[i] - targetPosition).sqrMagnitude;
                if (sqrDistance >= bestSqrDistance) continue;

                bestSqrDistance = sqrDistance;
                waypointIndex = i;
            }

            return waypointIndex >= 0 &&
                   bestSqrDistance <= SortingMarkerSearchDistance * SortingMarkerSearchDistance;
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
            float bowBonus = destination.HasCombatEntity() ? GetBowStopOffsetBonus() : 0;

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
                if (segLen <= PathPointEpsilon)
                    continue;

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

        private void PushFinalPointAwayFromDestinationCenter(MapNode destination, ref Vector3[] worldPath)
        {
            if (destination == null || worldPath == null || worldPath.Length == 0) return;
            if (nearNodeCenterThreshold <= 0f || nearNodeCenterXOffset <= 0f) return;

            int lastIndex = worldPath.Length - 1;
            var finalPos = worldPath[lastIndex];
            var nodeCenter = destination.transform.position;
            var sqrDistance = new Vector2(finalPos.x - nodeCenter.x, finalPos.y - nodeCenter.y).sqrMagnitude;
            var threshold = nearNodeCenterThreshold * nearNodeCenterThreshold;

            if (sqrDistance > threshold)
                return;

            var side = GetDestinationCenterPushSide(destination, worldPath);
            finalPos.x = nodeCenter.x + side * nearNodeCenterXOffset;
            worldPath[lastIndex] = finalPos;
        }

        private float GetDestinationCenterPushSide(MapNode destination, Vector3[] worldPath)
        {
            int lastIndex = worldPath.Length - 1;
            var nodeCenter = destination.transform.position;
            var approachDelta = Vector3.zero;

            if (lastIndex > 0)
                approachDelta = nodeCenter - worldPath[lastIndex - 1];

            if (Mathf.Abs(approachDelta.x) <= PathPointEpsilon)
                approachDelta = nodeCenter - transform.position;

            if (Mathf.Abs(approachDelta.x) <= PathPointEpsilon)
                return _isFacingRight ? -1f : 1f;

            return approachDelta.x > 0f ? -1f : 1f;
        }

        private static void TrimWorldPath(ref Vector3[] path, int newLastIndex)
        {
            if (newLastIndex >= path.Length - 1) return;
            System.Array.Resize(ref path, newLastIndex + 1);
        }
        
        private float GetMoveSpeedForPath(IReadOnlyList<MapNode> nodePath)
        {
            if (nodePath == null)
                return moveSpeed;

            int stepCount = Mathf.Max(0, nodePath.Count - 1);
            if (stepCount < longPathBoostStartStepCount)
                return moveSpeed;

            int boostRange = Mathf.Max(1, longPathBoostMaxStepCount - longPathBoostStartStepCount);
            float t = Mathf.Clamp01((stepCount - longPathBoostStartStepCount) / (float)boostRange);
            float multiplier = Mathf.Lerp(1f, longPathMaxSpeedMultiplier, t);

            return moveSpeed * multiplier;
        }
        #endregion

        // ─── Private API ──────────────────────────────────────────────────────────
        #region Private API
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
        #endregion

        // ─── Public API ──────────────────────────────────────────────────────────

        public void SetInputEnabled(bool enabled) => _inputEnabled = enabled;

        #region Power
        public void SetPower(int power, bool isVfx = true, bool isSfx = true)
        {
            if (power > 0 && isVfx)
            {
                vfxPowerUp?.SetActive(true);
            }

            if (power > 0 && isSfx)
            {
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
        #endregion

        public void Win()
        {
            ResetInteractionCts();
            SetInputEnabled(false);

            PlayDanceWinLoop();
        }

        public void Revive(int revivePower)
        {
            if (!StateMachine.IsState<PlayerDeadState>()) return;
            ResetInteractionCts();
            ResetHurtReaction();
            _isDying = false;

            SetPower(revivePower, false, false);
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
        
        public void SetGodBlessingSkin(WeaponDataSO weaponDataSo, SkinDataSO skinDataSo)
        {
            SetWeapon(weaponDataSo);
            SetSkin(skinDataSo);
            _isGodBlessing = true;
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

        #region Animation
        public void PlayDanceWinLoop()
        {
            spineAnimator?.PlayDanceWinLoop();
        }

        public async UniTask PlayAttackAsync(
            CancellationToken ct,
            Vector3? arrowTarget = null,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit = null)
        {
            var attackWeapon = CurrentWeapon;
            var hitTasks = new List<UniTask>();

            if (spineAnimator != null)
            {
                bool isA = !_lastAttackWasA;
                bool hasSequenceData = CurrentWeaponData?.GetAttackSequence(isA)?.HasSteps == true;

                void OnStepStarted(WeaponAttackStep step, CancellationToken token)
                {
                    _weaponVFXController.PlayAttackStepVFX(step, hasSequenceData, token);
                    ScheduleAttackStepHits(step, attackWeapon, onHit, hitTasks, token);
                }

                void OnStepEnded(WeaponAttackStep step)
                {
                    _weaponVFXController.DisableStepEndVFX(step);
                }

                void OnMotionStarted(WeaponAttackStep step, CancellationToken token)
                {
                    _weaponVFXController.PlayAttackMotionVFX(step, token);
                }

                _lastAttackWasA = !_lastAttackWasA;

                bool isBowAttack = CurrentWeapon == WeaponType.Bow && arrowTarget.HasValue;
                if (isBowAttack)
                {
                    appearanceController.SetArrowIconTranform(isA ? CurrentWeaponData?.arrowIconInAttackA : CurrentWeaponData?.arrowIconInAttackB);
                }
                
                var trigger = isBowAttack
                    ? spineAnimator.PlayBowAttackAsync(CurrentWeaponData, isA, arrowTarget.Value, ct, OnStepStarted,
                        OnStepEnded, OnMotionStarted)
                    : spineAnimator.PlayAttackAsync(CurrentWeaponData, isA, ct, OnStepStarted, OnStepEnded,
                        OnMotionStarted);

                await trigger;
            }
            else
            {
                _lastAttackWasA = !_lastAttackWasA;
                ScheduleAttackHit(new AttackHitEvent(), attackWeapon, onHit, hitTasks, ct);
                await UniTask.Delay(TimeSpan.FromSeconds(playerAttackDuration), cancellationToken: ct);
            }

            if (hitTasks.Count > 0)
                await UniTask.WhenAll(hitTasks);
        }

        private static void ScheduleAttackStepHits(
            WeaponAttackStep step,
            WeaponType weaponType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            List<UniTask> hitTasks,
            CancellationToken ct)
        {
            if (hitTasks == null)
                return;

            if (step?.hitEvents == null || step.hitEvents.Count == 0)
                return;

            foreach (var hitEvent in step.hitEvents)
                ScheduleAttackHit(hitEvent, weaponType, onHit, hitTasks, ct);
        }

        private static void ScheduleAttackHit(
            AttackHitEvent hitEvent,
            WeaponType weaponType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            List<UniTask> hitTasks,
            CancellationToken ct)
        {
            if (hitTasks == null)
                return;

            hitTasks.Add(PlayAttackHitAsync(hitEvent ?? new AttackHitEvent(), weaponType, onHit, ct));
        }

        private static async UniTask PlayAttackHitAsync(
            AttackHitEvent hitEvent,
            WeaponType weaponType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            CancellationToken ct)
        {
            var delay = Mathf.Max(0f, hitEvent?.delay ?? AttackHitEvent.DefaultDelay);
            if (delay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct);

            ct.ThrowIfCancellationRequested();
            AudioManager.Instance?.PlayPlayerAttack(weaponType);

            if (onHit != null)
                await onHit(hitEvent, ct);
        }

        public async UniTask PlayHurtAsync(CancellationToken ct)
        {
            if (_isDying)
                return;

            EventBus<VibrationRequestedEvent>.Raise(new VibrationRequestedEvent
            {
                Type = VibrationType.Medium
            });
            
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

        public async UniTask PlayHitFeedbackAsync(CancellationToken ct)
        {
            EventBus<VibrationRequestedEvent>.Raise(new VibrationRequestedEvent
            {
                Type = VibrationType.Medium
            });
            
            if (spineAnimator != null)
                await spineAnimator.PlayHitFlashAsync(hitFlashColor, hitFlashDuration, ct);
        }

        public async UniTask PlayDieAsync(CancellationToken ct)
        {
            if (_isDying)
                return;

            _isDying = true;
            CancelHurtReaction();

            AudioManager.Instance.PlayPlayerDie();
            if (spineAnimator != null)
            {
                vfxDeath?.SetActive(true);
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
        #endregion

        #region SetItem: Weapon/Armor
        public float GetBowStopOffsetBonus() =>
            CurrentWeapon == WeaponType.Bow ? bowStopOffsetBonus : 0f;

        public void SetWeapon(WeaponDataSO weaponData)
        {
            if (_isGodBlessing) return;
            
            CurrentWeaponData = weaponData != null ? weaponData : unarmedWeaponData;
            appearanceController?.SetWeapon(CurrentWeaponData);

            // Swap VFX
            _weaponVFXController.SwapCombatVFX(CurrentWeaponData);
        }

        public void SetSkin(SkinDataSO skinData)
        {
            if(_isGodBlessing)  return;
            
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
            var worldPos = _mainCamera.ScreenToWorldPoint(screenPos);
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

        public void PlayCollectVFX(InteractionResultType type, ItemDataSO itemData, bool playSfx = true)
        {
            if (itemData != null)
            {
                if (itemData.IsEquipment)
                {
                    if (playSfx)
                        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCollectItem);

                    vfxWeaponCollected?.SetActive(true);
                    return;
                }
            }

            switch (type)
            {
                case InteractionResultType.KeyCollected:
                    if (playSfx)
                        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCollectKey);

                    vfxKey?.SetActive(true);
                    break;
                case InteractionResultType.DeBuffCollected:
                case InteractionResultType.Empty:
                    break;
                default:
                    if (playSfx)
                        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCollectItem);

                    vfxCollectItem?.SetActive(true);
                    break;
            }
        }
        #endregion
    }
}
