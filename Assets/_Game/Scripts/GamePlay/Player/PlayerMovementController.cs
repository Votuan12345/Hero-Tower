using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Shared;
using Unity.Jobs;
using UnityEngine;

namespace HeroTower.Player
{
    public class PlayerMovementController : MonoBehaviour
    {
        [Header("Movement")]
        [Tooltip("Tốc độ chạy cơ bản, đơn vị/giây (đường dài được tăng tốc thêm theo longPath*).")]
        [SerializeField, Min(0.01f)] private float moveSpeed = 7.75f;
        [Tooltip("Tốc độ mà anim chạy ở 1× khớp bước chân. 0 = không đồng bộ tốc độ anim.")]
        [SerializeField, Min(0f)] private float moveAnimSpeed = 7.75f;
        [SerializeField] private float backtrackTrimTolerance = 0.15f;
        [SerializeField] private float minTrimmedMoveDuration = 0.2f;
        [Tooltip("Tốc độ đi từ điểm đứng bắn cung về node (bấm lại node hiện tại, cứu công chúa…), đơn vị/giây.")]
        [SerializeField] private float standPointReturnSpeed = 6f;
        [Tooltip("Trừ vào giới hạn góc ngắm của SpineAimController khi chọn chỗ đứng bắn (góc đo từ chân, tay cầm cung cao hơn).")]
        [SerializeField, Range(0f, 30f)] private float bowAimAngleMargin = 5f;
        [Tooltip("Quãng đường tối thiểu tới quái khi đứng bắn cung (nếu đường cho phép) để không đứng dính vào quái.")]
        [SerializeField, Min(0f)] private float bowMinShootDistance = 1.5f;
        [SerializeField, Min(1)] private int longPathBoostStartStepCount = 2;
        [SerializeField, Min(1)] private int longPathBoostMaxStepCount = 6;
        [SerializeField, Min(1f)] private float longPathMaxSpeedMultiplier = 2f;
        [SerializeField] private PathType pathType = PathType.Linear;
        [SerializeField, Min(0f)] private float nearNodeCenterThreshold = 1.5f;
        [SerializeField, Min(0f)] private float normalMovePreviewDelay = 0.25f;
        [SerializeField, Min(0f)] private float minMovePathLength = 0.05f;
        [Tooltip("Node đi ngang qua: tâm lệch ≤ ngưỡng so với đoạn nối 2 bên thì đi thẳng (không vòng qua tâm). 0 = tắt.")]
        [SerializeField, Min(0f)] private float passThroughSmoothThreshold = 0.3f;
        [Tooltip("Node đi ngang qua: waypoint vào và ra cách nhau ≤ khoảng này (cùng 1 cổng) thì không đi vào tâm rồi quay ra. 0 = tắt.")]
        [SerializeField, Min(0f)] private float samePortMergeDistance = 1f;

        [Header("References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private PathVisualizer pathVisualizer;
        [SerializeField] private Transform visualRoot;

        [Header("Landing Squash")]
        [SerializeField] private float squashScaleY = 0.85f;
        [SerializeField] private float squashDuration = 0.12f;
        [SerializeField] private Ease squashEase = Ease.OutBack;

        [Header("Knockback")]
        [SerializeField] private float knockbackDistance = 0.12f;
        [SerializeField] private float knockbackDuration = 0.15f;

        private const float PathPointEpsilon = 0.001f;
        private const float StandPointTolerance = 0.05f;
        private const float FaceTargetDeadZone = 0.05f;
        private const float SortingMarkerSearchDistance = 0.15f;

        private Tween _moveTween;
        private bool _isFacingRight;
        private Quaternion _initialRotation;
        private Vector3[] _currentWorldPath;
        private Vector3 _lastPosition;
        private Vector3 _currentMoveAnchorWorld;

        // Player đứng bắn cung giữa đường: node logic là Ahead, còn người đứng lệch → lượt đi sau
        // chọn đi tiếp qua Ahead hoặc quay về Behind (node vừa đi qua), lấy đường ngắn hơn.
        private sealed class BowStandContext
        {
            public Vector3 Position;
            public MapNode Ahead;
            public MapNode Behind;
            public Vector3[] ToAhead;
            public Vector3[] ToBehind;
        }

        private struct PreparedMove
        {
            public List<MapNode> NodePath;
            public Vector3[] WorldPath;
            public BowStandContext StandContext;
        }

        private BowStandContext _standContext;
        private BowStandContext _movingStandContext;
        private CancellationTokenSource _movementPreviewCts;
        private bool _hasInitialRotation;
        private Tween _squashTween;
        private Tween _knockbackTween;
        private bool _isRunningSfxPlaying;

        public PathVisualizer PathVisualizer => pathVisualizer;
        public MapNode PendingDestination { get; private set; }
        public MapNode CurrentNode { get; private set; }

        public event Action Started;
        public event Action Completed;
        public event Action<MapNode> InteractionMoveStarted;
        public event Action<MapNode> InteractionArrived;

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

        private void Reset()
        {
            player = GetComponent<PlayerController>();
        }

        private void OnValidate()
        {
            if (player == null)
                player = GetComponent<PlayerController>();
        }

        private void Awake()
        {
            CacheInitialRotation();
            ResolvePlayer();
        }

        private void OnDisable()
        {
            CancelMovementPreview();
            _squashTween?.Kill();
            _knockbackTween?.Kill();
            StopRunningSfx();
        }

        private void OnDestroy()
        {
            Dispose();
        }

        public void Initialize(
            PlayerController owner)
        {
            if (owner != null)
                player = owner;

            ResolvePlayer();
            CacheInitialRotation();
            StopRunningSfx();
        }

        public void Dispose()
        {
            CancelMovementPreview();
            _moveTween?.Kill();
            StopRunningSfx();
            _squashTween?.Kill();
            _knockbackTween?.Kill();
            _movementPreviewCts?.Dispose();
            _movementPreviewCts = null;
        }

        public void ResetForLevelStart(MapNode startNode, bool isPlayerFaceRight)
        {
            if (!ResolvePlayer() || startNode == null)
                return;

            CancelMovementPreview();
            _moveTween?.Kill();
            StopRunningSfx();
            _knockbackTween?.Kill();
            _squashTween?.Kill();

            CurrentNode = startNode;
            transform.position = startNode.transform.position;
            transform.rotation = _initialRotation;
            _lastPosition = transform.position;
            _currentMoveAnchorWorld = transform.position;
            _currentWorldPath = Array.Empty<Vector3>();
            _standContext = null;
            _movingStandContext = null;
            PendingDestination = null;

            SetFacing(isPlayerFaceRight);
            RefreshSortingForNode(startNode);
        }

        public void FaceTarget(Vector3 targetPosition)
        {
            // Đứng ngay tâm target (node trap / cửa / teleport có stop offset 0) → giữ hướng đang đi,
            // tránh mặc định quay phải.
            var deltaX = targetPosition.x - transform.position.x;
            if (Mathf.Abs(deltaX) <= FaceTargetDeadZone) return;

            SetFacing(deltaX > 0f);
        }

        public async UniTask MoveToPrincessInteractionPointAsync(PrincessEntity princess, CancellationToken ct)
        {
            if (!ResolvePlayer() || princess == null)
                return;

            var targetPosition = GetPrincessInteractionPosition(princess);
            var stand = GetValidStandContext();
            if (stand != null)
            {
                var path = (Vector3[])stand.ToAhead.Clone();
                path[^1] = targetPosition;
                await MoveAlongWorldPathAsync(path, ct);
                return;
            }

            await MoveToWorldPositionAsync(targetPosition, ct);
        }

        public void StartNormalTapMovement(
            List<MapNode> nodePath,
            bool resolveOnComplete = true,
            Action onArrived = null)
        {
            StartNormalTapMovementAsync(nodePath, resolveOnComplete, onArrived).Forget();
        }

        public void StartMovement(
            List<MapNode> nodePath,
            bool resolveOnComplete = true,
            Action onComplete = null,
            bool showPath = true,
            bool pathAlreadyVisible = false,
            Vector3[] preparedWorldPath = null)
        {
            PreparedMove? prepared = preparedWorldPath == null
                ? null
                : new PreparedMove { NodePath = nodePath, WorldPath = preparedWorldPath };
            StartMovement(nodePath, resolveOnComplete, onComplete, showPath, pathAlreadyVisible, prepared);
        }

        private void StartMovement(
            List<MapNode> nodePath,
            bool resolveOnComplete,
            Action onComplete,
            bool showPath,
            bool pathAlreadyVisible,
            PreparedMove? prepared)
        {
            if (!ResolvePlayer() || nodePath == null || nodePath.Count == 0)
                return;

            var destination = nodePath[^1];
            player.StateMachine.MovingState.Setup(nodePath);
            player.StateMachine.ChangeState(player.StateMachine.MovingState);
            Started?.Invoke();
            RefreshSortingForNode(CurrentNode);

            PendingDestination = destination;

            foreach (var node in nodePath)
                node?.MarkVisited();

            if (resolveOnComplete)
                InteractionMoveStarted?.Invoke(destination);
            else
                player.ClearProjectedPower();

            _currentMoveAnchorWorld = transform.position;
            var move = prepared ?? BuildMove(nodePath, destination);
            nodePath = move.NodePath;
            var worldPath = move.WorldPath;
            _movingStandContext = move.StandContext;
            _standContext = null;

            _currentWorldPath = worldPath;
            var sortingMarkers = BuildPathSortingMarkers(nodePath, worldPath, SortingMarkerMaxDistance);
            var nextSortingMarkerIndex = 0;
            var doorNodesInPath = nodePath.Where(n => n != null && n.HasEntityOfType(EntityType.Door)).ToList();
            var alwaysBelowPlayerNodesInPath = nodePath.Where(n => n != null && n.HasAlwaysBelowPlayerEntity()).ToList();

            void ApplySortingMarkersUpTo(int waypointIndex)
            {
                while (nextSortingMarkerIndex < sortingMarkers.Count &&
                       sortingMarkers[nextSortingMarkerIndex].WaypointIndex <= waypointIndex)
                {
                    RefreshSortingForNode(sortingMarkers[nextSortingMarkerIndex].Node);
                    nextSortingMarkerIndex++;
                }
            }

            if (showPath)
            {
                if (!pathAlreadyVisible)
                    pathVisualizer?.ShowPath(BuildVisualPath(transform.position, worldPath));
            }
            else
            {
                pathVisualizer?.HidePath();
            }

            if (worldPath.Length <= 1)
            {
                FaceTarget(destination.transform.position);
                OnMovementComplete(destination, resolveOnComplete, onComplete);
                return;
            }
            float pathSpeed = GetMoveSpeedForPath(nodePath);
            float effectiveMovementDuration = Mathf.Max(minTrimmedMoveDuration,
                WorldPathUtility.Length(worldPath) / pathSpeed);
            GameLogger.Log("Current Move Duration: " + effectiveMovementDuration);

            StartRunningSfx();

            _moveTween?.Kill();
            _lastPosition = transform.position;
            _moveTween = transform
                .DOPath(worldPath, effectiveMovementDuration, pathType)
                .SetEase(Ease.Linear)
                .OnWaypointChange(ApplySortingMarkersUpTo)
                .OnUpdate(() =>
                {
                    SyncMoveAnim(pathSpeed);
                    if (showPath)
                        pathVisualizer?.UpdateDotsByPlayerPosition(transform.position);

                    Vector3 delta = transform.position - _lastPosition;
                    if (Mathf.Abs(delta.x) > 0.001f)
                        SetFacing(delta.x > 0);

                    _lastPosition = transform.position;

                    if (doorNodesInPath.Count > 0)
                        TryApplyDoorCrossoverSorting(doorNodesInPath);

                    if (alwaysBelowPlayerNodesInPath.Count > 0)
                        TryApplyAlwaysBelowPlayerSorting(alwaysBelowPlayerNodesInPath);
                })
                .OnComplete(() => OnMovementComplete(destination, resolveOnComplete, onComplete));
        }

        public async UniTask MoveToNodeWithoutInteractionAsync(MapNode destination, CancellationToken ct)
        {
            if (!ResolvePlayer())
                return;

            CancelMovementPreview();

            if (destination == null)
                return;

            ct.ThrowIfCancellationRequested();

            if (MapController.Current == null || CurrentNode == null)
            {
                GameLogger.LogWarning("[PlayerMovementController] Missing map/current node. Fallback teleport for booster movement.");
                TeleportToNode(destination, forceIdle: false);
                return;
            }

            var path = MapController.Current.FindPath(CurrentNode, destination);
            if (path == null || path.Count == 0)
            {
                GameLogger.LogWarning($"[PlayerMovementController] Could not find path to {destination.NodeId}. Fallback teleport for booster movement.");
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
                    showPath: true);

                await completion.Task.AttachExternalCancellation(ct);
            }
            catch (OperationCanceledException)
            {
                _moveTween?.Kill();
                StopRunningSfx();
                throw;
            }
        }

        public void TeleportToNode(MapNode node, bool forceIdle = true, Vector2 offset = default)
        {
            if (!ResolvePlayer() || node == null)
                return;

            CancelMovementPreview();
            _moveTween?.Kill();
            StopRunningSfx();
            pathVisualizer?.HidePath();
            player.ClearHover();
            player.ClearProjectedPower();

            CurrentNode = node;
            node.MarkVisited();

            transform.position = node.transform.position + (Vector3)offset;
            transform.rotation = _initialRotation;
            _lastPosition = transform.position;
            _currentMoveAnchorWorld = transform.position;
            _currentWorldPath = Array.Empty<Vector3>();
            _standContext = null;
            _movingStandContext = null;
            RefreshSortingForNode(CurrentNode);
            player?.CameraController?.InvalidateVirtualCamera();

            player.SpineAnimator?.PlayIdle();

            if (forceIdle && !player.StateMachine.IsState<PlayerDeadState>())
                player.StateMachine.ChangeState(player.StateMachine.IdleState, force: true);
        }

        public async UniTask TeleportToNodeWithEffectAsync(MapNode node, Vector2 teleportOffset, CancellationToken ct)
        {
            if (!ResolvePlayer() || node == null)
                return;

            CancelMovementPreview();
            _moveTween?.Kill();
            StopRunningSfx();
            pathVisualizer?.HidePath();
            player.ClearHover();
            player.ClearProjectedPower();
            player.SpineAnimator?.PlayIdle();

            if (player.SpineAnimator != null)
                await player.SpineAnimator.PlayTeleportOutAsync(ct);

            var cameraController = player?.CameraController;
            var cameraWorldPositionBeforeTeleport = cameraController != null
                ? cameraController.AnchorWorldPosition
                : (Vector3?)null;

            CurrentNode = node;
            node.MarkVisited();

            transform.position = node.transform.position + (Vector3)teleportOffset;
            transform.rotation = _initialRotation;
            _lastPosition = transform.position;
            _currentMoveAnchorWorld = transform.position;
            _currentWorldPath = Array.Empty<Vector3>();
            _standContext = null;
            _movingStandContext = null;
            RefreshSortingForNode(CurrentNode);

            if (cameraController != null && cameraWorldPositionBeforeTeleport.HasValue)
                cameraController.HandleTeleportCameraTransition(cameraWorldPositionBeforeTeleport.Value, ct);

            if (player.SpineAnimator != null)
                await player.SpineAnimator.PlayTeleportInAsync(ct);
        }

        private void TryApplyDoorCrossoverSorting(List<MapNode> doorNodesInPath)
        {
            foreach (var doorNode in doorNodesInPath)
            {
                var door = doorNode.BaseEntities.OfType<DoorEntity>().FirstOrDefault();
                if (door == null) continue;

                var deltaPos = transform.position - doorNode.transform.position;
                var radius = door.GateSortingCrossoverRadius;

                if (deltaPos.sqrMagnitude > radius * radius)
                    continue;

                player.AppearanceController?.SetLayerSorting(
                    GameConst.EntitySortingLayer,
                    MapNode.GetWorldSortingOrder(transform.position));
                return;
            }
        }

        private void TryApplyAlwaysBelowPlayerSorting(List<MapNode> nodesInPath)
        {
            foreach (var node in nodesInPath)
            {
                var radius = node.GetAlwaysBelowPlayerCrossoverRadius();
                if (radius <= 0f) continue;

                var deltaPos = transform.position - node.transform.position;
                if (deltaPos.sqrMagnitude > radius * radius)
                    continue;

                RefreshSortingForNode(node);
                return;
            }
        }

        public void RefreshSortingForCurrentNode()
        {
            if (!ResolvePlayer())
                return;

            RefreshSortingForNode(CurrentNode);
        }

        public bool IsMovingAlongPath => _moveTween != null && _moveTween.IsActive() && _moveTween.IsPlaying();

        public void PauseMovementInPlace()
        {
            _moveTween?.Pause();
            StopRunningSfx();
        }

        public void ResumeMovementInPlace()
        {
            if (_moveTween == null || !_moveTween.IsActive())
                return;

            StartRunningSfx();
            _moveTween.Play();
        }

        public void ForceStopMovement()
        {
            CancelMovementPreview();
            _moveTween?.Kill();
            pathVisualizer?.HidePath();

            PendingDestination = null;

            StopRunningSfx();
        }

        public void CancelMovementPreview()
        {
            // Đang hạ cánh dở: chạm đất ngay để lượt tới node vẫn chạy như trước khi có hạ cánh.
            player?.SpineAnimator?.FinishLandingNow();

            if (_movementPreviewCts != null)
            {
                _movementPreviewCts.Cancel();
                _movementPreviewCts.Dispose();
                _movementPreviewCts = null;
            }

            pathVisualizer?.HidePath();
        }

        public async UniTask MoveToNodeCenterAsync(MapNode node, CancellationToken ct)
        {
            if (!ResolvePlayer() || node == null)
                return;

            var stand = GetValidStandContext();
            if (stand != null && stand.Ahead == node)
                await MoveAlongWorldPathAsync(stand.ToAhead, ct);
            else
                await MoveToWorldPositionAsync(node.transform.position, ct);
            CurrentNode = node;
            RefreshSortingForNode(node);
        }

        private bool ResolvePlayer()
        {
            if (player == null)
                player = GetComponent<PlayerController>();

            return player != null;
        }

        private void CacheInitialRotation()
        {
            if (_hasInitialRotation)
                return;

            _initialRotation = transform.rotation;
            _hasInitialRotation = true;
        }

        public bool IsFacingRight => _isFacingRight;

        private void SetFacing(bool faceRight)
        {
            if (visualRoot == null || _isFacingRight == faceRight)
                return;

            _isFacingRight = faceRight;

            Vector3 scale = visualRoot.localScale;
            scale.x = Mathf.Abs(scale.x) * (_isFacingRight ? -1 : 1);
            visualRoot.localScale = scale;
        }

        private void StartRunningSfx()
        {
            if (_isRunningSfxPlaying)
                return;

            AudioManager.Instance.PlayMovementLoop(
                player != null ? player.ResolveMoveLoopSfx(AudioManager.Instance.sfxRunning) : AudioManager.Instance.sfxRunning);
            _isRunningSfxPlaying = true;
        }

        private void StopRunningSfx()
        {
            if (!_isRunningSfxPlaying)
                return;

            _isRunningSfxPlaying = false;
            AudioManager.Instance.StopMovementLoop();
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

        private async UniTask MoveAlongWorldPathAsync(Vector3[] path, CancellationToken ct)
        {
            CancelMovementPreview();
            _moveTween?.Kill();
            pathVisualizer?.HidePath();
            player.ClearHover();
            player.StateMachine.ChangeState(player.StateMachine.MovingState);
            _standContext = null;

            var worldPath = (Vector3[])path.Clone();
            worldPath[0] = transform.position;
            CompactConsecutivePathPoints(ref worldPath);
            if (worldPath.Length <= 1)
                return;

            player.SpineAnimator?.PlayMove();
            _lastPosition = transform.position;
            StartRunningSfx();

            float duration = WorldPathUtility.Length(worldPath) / Mathf.Max(0.01f, standPointReturnSpeed);
            var tween = transform
                .DOPath(worldPath, duration, pathType)
                .SetEase(Ease.Linear)
                .OnUpdate(() =>
                {
                    SyncMoveAnim(standPointReturnSpeed);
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
            finally
            {
                StopRunningSfx();
            }

            transform.rotation = _initialRotation;
            _currentMoveAnchorWorld = transform.position;
        }

        private async UniTask MoveToWorldPositionAsync(Vector3 targetPosition, CancellationToken ct)
        {
            _standContext = null;
            CancelMovementPreview();
            _moveTween?.Kill();
            pathVisualizer?.HidePath();
            player.ClearHover();
            player.StateMachine.ChangeState(player.StateMachine.MovingState);

            // Đứng sát/trùng đích (vd. bấm lại cổng teleport đang đứng) → snap luôn, không chạy tween
            var snapDistance = Mathf.Max(PathPointEpsilon, minMovePathLength);
            var sqrDistance = (transform.position - targetPosition).sqrMagnitude;
            if (sqrDistance <= snapDistance * snapDistance)
            {
                transform.position = targetPosition;
                _lastPosition = targetPosition;
                _currentMoveAnchorWorld = targetPosition;
                return;
            }

            player.SpineAnimator?.PlayMove();
            _lastPosition = transform.position;

            StartRunningSfx();

            var tween = transform
                .DOMove(targetPosition, Vector3.Distance(transform.position, targetPosition) / moveSpeed)
                .SetEase(Ease.Linear)
                .OnUpdate(() =>
                {
                    SyncMoveAnim(moveSpeed);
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
            finally
            {
                StopRunningSfx();
            }

            transform.rotation = _initialRotation;
            _currentMoveAnchorWorld = transform.position;
        }

        private void RefreshSortingForNode(MapNode node)
        {
            if (node == null) return;
            player.AppearanceController?.SetLayerSorting(
                GameConst.EntitySortingLayer,
                node.GetPlayerSortingOrder(transform.position));
        }

        private void OnMovementComplete(MapNode destination, bool resolveInteraction = true, Action onComplete = null)
        {
            StopRunningSfx();
            transform.rotation = _initialRotation;
            CurrentNode = destination;
            _currentMoveAnchorWorld = transform.position;
            _standContext = _movingStandContext;
            _movingStandContext = null;
            PendingDestination = null;
            Completed?.Invoke();
            RefreshSortingForNode(CurrentNode);

            var animator = player.SpineAnimator;
            if (animator != null && animator.IsAirborne)
            {
                LandThenArriveAsync(animator, destination, resolveInteraction, onComplete).Forget();
                return;
            }

            Arrive(destination, resolveInteraction, onComplete);
        }

        private async UniTaskVoid LandThenArriveAsync(
            PlayerSpineAnimator animator, MapNode destination, bool resolveInteraction, Action onComplete)
        {
            await animator.LandAsync();
            if (this == null || !isActiveAndEnabled) return;
            Arrive(destination, resolveInteraction, onComplete);
        }

        private void Arrive(MapNode destination, bool resolveInteraction, Action onComplete)
        {
            if (resolveInteraction)
            {
                InteractionArrived?.Invoke(destination);
                onComplete?.Invoke();
                return;
            }

            player.SpineAnimator?.PlayIdle();
            pathVisualizer?.HidePath();
            onComplete?.Invoke();
        }

        private async UniTaskVoid StartNormalTapMovementAsync(List<MapNode> nodePath, bool resolveOnComplete = true, Action onArrived = null)
        {
            if (!ResolvePlayer() || nodePath == null || nodePath.Count == 0)
                return;

            var previewCts = RestartMovementPreviewCts();
            var token = previewCts.Token;
            var destination = nodePath[^1];

            player.SetInputEnabled(false);
            _currentMoveAnchorWorld = transform.position;

            var move = BuildMove(nodePath, destination);
            pathVisualizer?.ShowPath(BuildVisualPath(transform.position, move.WorldPath));

            try
            {
                if (normalMovePreviewDelay > 0f)
                {
                    await UniTask.Delay(
                        TimeSpan.FromSeconds(normalMovePreviewDelay),
                        cancellationToken: token);
                }

                token.ThrowIfCancellationRequested();
                CompleteMovementPreview(previewCts);
                StartMovement(nodePath, resolveOnComplete, onArrived, showPath: true,
                    pathAlreadyVisible: true, prepared: move);
            }
            catch (OperationCanceledException) { }
        }

        private Vector3[] GetNodeWorldPath(List<MapNode> nodePath) =>
            MapController.Current.GetFullMovePath(nodePath, passThroughSmoothThreshold, samePortMergeDistance);

        // Đường từ chỗ đứng bắn tới node mục tiêu; null nếu không đứng ở điểm bắn.
        public Vector3[] GetApproachPathFromStand()
        {
            var stand = GetValidStandContext();
            return stand?.ToAhead != null && stand.ToAhead.Length >= 2 ? (Vector3[])stand.ToAhead.Clone() : null;
        }

        private BowStandContext GetValidStandContext()
        {
            var stand = _standContext;
            if (stand == null || player == null || CurrentNode != stand.Ahead)
                return null;

            return ((Vector2)(transform.position - stand.Position)).sqrMagnitude <= StandPointTolerance * StandPointTolerance
                ? stand
                : null;
        }

        // head kết thúc tại tâm node mà tail bắt đầu → node đó là node đi ngang, làm mượt như GetFullMovePath.
        private Vector3[] ConcatThroughNode(Vector3[] head, Vector3[] tail)
        {
            var result = new Vector3[head.Length + tail.Length];
            head.CopyTo(result, 0);
            tail.CopyTo(result, head.Length);

            int junction = head.Length - 1;
            int next = head.Length;
            if (tail.Length > 0 && Vector3.Distance(tail[0], head[^1]) <= PathPointEpsilon)
                next++;

            if (junction > 0 && next < result.Length)
                result[junction] = MapController.SmoothPassThroughPoint(result[junction - 1], result[junction],
                    result[next], passThroughSmoothThreshold, samePortMergeDistance);

            CompactConsecutivePathPoints(ref result);
            return result;
        }

        private PreparedMove BuildMove(List<MapNode> nodePath, MapNode destination)
        {
            var effectiveNodePath = nodePath;
            var stand = GetValidStandContext();
            bool fromStandPoint = stand != null && nodePath[0] == stand.Ahead;
            Vector3[] worldPath;

            if (fromStandPoint)
            {
                worldPath = ConcatThroughNode(stand.ToAhead, GetNodeWorldPath(nodePath));

                var behindPath = stand.Behind != null && stand.Behind != stand.Ahead
                    ? MapController.Current.FindPath(stand.Behind, destination)
                    : null;
                if (behindPath != null && behindPath.Count > 0)
                {
                    var viaBehind = ConcatThroughNode(stand.ToBehind, GetNodeWorldPath(behindPath));
                    if (WorldPathUtility.Length(viaBehind) < WorldPathUtility.Length(worldPath))
                    {
                        worldPath = viaBehind;
                        effectiveNodePath = behindPath;
                    }
                }
            }
            else
            {
                worldPath = GetNodeWorldPath(nodePath);
                AlignPathStartToCurrentAnchor(ref worldPath);
            }

            var trimmed = WorldPathUtility.TrimBacktrack(worldPath, backtrackTrimTolerance);
            worldPath = trimmed;

            BowStandContext newStand = null;
            if (worldPath.Length >= 2 && player.TryGetBowShootDistance(destination, out var bowDistance))
            {
                var beforePlan = worldPath;
                float maxUp = 89f, maxDown = 89f;
                if (player.SpineAnimator != null && player.SpineAnimator.TryGetAimAngleLimits(out maxUp, out maxDown))
                {
                    maxUp -= bowAimAngleMargin;
                    maxDown -= bowAimAngleMargin;
                }

                worldPath = BowStandPointPlanner.Plan(beforePlan, bowDistance, GetDestinationStopOffset(destination),
                    maxUp, maxDown, bowMinShootDistance, bowAimAngleMargin);
                newStand = BuildStandContext(beforePlan, worldPath, effectiveNodePath, destination,
                    fromStandPoint && effectiveNodePath == nodePath ? stand : null);
            }
            else
            {
                ApplyDestinationStopOffset(destination, ref worldPath);
                AlignFinalPointYToDestination(destination, ref worldPath);
                PushFinalPointAwayFromDestinationCenter(destination, ref worldPath);
            }

            return new PreparedMove
            {
                NodePath = effectiveNodePath,
                WorldPath = worldPath,
                StandContext = newStand
            };
        }

        private static BowStandContext BuildStandContext(Vector3[] beforePlan, Vector3[] planned,
            List<MapNode> nodePath, MapNode destination, BowStandContext previous)
        {
            var nodePositions = nodePath.Select(n => n.transform.position).ToList();
            var indices = BowStandPointPlanner.MapNodePointIndices(beforePlan, nodePositions);
            var split = BowStandPointPlanner.Split(beforePlan, planned, indices, previous?.ToBehind);

            return new BowStandContext
            {
                Position = planned[^1],
                Ahead = destination,
                Behind = split.BehindNodeIndex >= 0 ? nodePath[split.BehindNodeIndex] : previous?.Behind,
                ToAhead = split.ToAhead,
                ToBehind = split.ToBehind
            };
        }

        private CancellationTokenSource RestartMovementPreviewCts()
        {
            CancelMovementPreview();
            _movementPreviewCts = new CancellationTokenSource();
            return _movementPreviewCts;
        }

        private void CompleteMovementPreview(CancellationTokenSource previewCts)
        {
            if (_movementPreviewCts != previewCts)
                return;

            _movementPreviewCts.Dispose();
            _movementPreviewCts = null;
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

        // Đã làm mượt node đi ngang qua → điểm của node có thể cách xa tâm (cổng) → tìm điểm gần nhất không giới hạn.
        private float SortingMarkerMaxDistance =>
            passThroughSmoothThreshold > 0f || samePortMergeDistance > 0f ? float.MaxValue : SortingMarkerSearchDistance;

        private static List<PathSortingMarker> BuildPathSortingMarkers(List<MapNode> nodePath, Vector3[] worldPath, float maxDistance)
        {
            var markers = new List<PathSortingMarker>();
            if (nodePath == null || nodePath.Count <= 2) return markers;
            if (worldPath == null || worldPath.Length == 0) return markers;

            var searchStartIndex = 0;
            for (int i = 1; i < nodePath.Count - 1; i++)
            {
                var node = nodePath[i];
                if (node == null) continue;

                if (!TryFindPathPointIndex(worldPath, node.transform.position, searchStartIndex, maxDistance, out var waypointIndex))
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
            float maxDistance,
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
                   bestSqrDistance <= maxDistance * maxDistance;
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

            float offset = GetDestinationStopOffset(destination);
            if (offset <= 0f) return;

            int lastIndex = worldPath.Length - 1;
            float lastSegLen = Vector3.Distance(worldPath[lastIndex - 1], worldPath[lastIndex]);
            if (lastSegLen <= PathPointEpsilon) return;

            // offset > đoạn cuối → dừng tại waypoint trước đó, không lan ngược vào các đoạn trước
            if (offset >= lastSegLen)
            {
                TrimWorldPath(ref worldPath, lastIndex - 1);
                return;
            }

            float t = 1f - (offset / lastSegLen);
            worldPath[lastIndex] = Vector3.Lerp(worldPath[lastIndex - 1], worldPath[lastIndex], t);
        }

        private static float GetDestinationStopOffset(MapNode destination) => destination.GetStopOffset();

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
            if (nearNodeCenterThreshold <= 0f) return;

            int lastIndex = worldPath.Length - 1;
            var finalPos = worldPath[lastIndex];
            var nodeCenter = destination.transform.position;
            var sqrDistance = new Vector2(finalPos.x - nodeCenter.x, finalPos.y - nodeCenter.y).sqrMagnitude;
            var threshold = nearNodeCenterThreshold * nearNodeCenterThreshold;

            if (sqrDistance > threshold)
                return;

            var side = GetDestinationCenterPushSide(destination, worldPath);

            finalPos.x = nodeCenter.x + side * GetDestinationStopOffset(destination);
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
            Array.Resize(ref path, newLastIndex + 1);
        }

        private float GetMoveSpeedForPath(IReadOnlyList<MapNode> nodePath)
        {
            if (nodePath == null)
                return moveSpeed;

            int stepCount = Mathf.Max(0, nodePath.Count - 1);
            if (stepCount < longPathBoostStartStepCount)
                return moveSpeed;

            int boostRange = Mathf.Max(1, longPathBoostMaxStepCount - longPathBoostStartStepCount + 1);
            float t = Mathf.Clamp01((stepCount - longPathBoostStartStepCount + 1) / (float)boostRange);
            float multiplier = Mathf.Lerp(1f, longPathMaxSpeedMultiplier, t);

            return moveSpeed * multiplier;
        }

        private void SyncMoveAnim(float speed)
        {
            if (moveAnimSpeed > 0f)
                player.SpineAnimator?.SyncMoveTimeScale(speed / moveAnimSpeed);
        }

        private void PlayLandingSquash()
        {
            if (visualRoot == null) return;

            _squashTween?.Kill(true);
            var baseScale = visualRoot.localScale;
            var squashed = new Vector3(baseScale.x, baseScale.y * squashScaleY, baseScale.z);

            visualRoot.localScale = squashed;
            _squashTween = visualRoot
                .DOScale(baseScale, squashDuration)
                .SetEase(squashEase);
        }

        public void PlayKnockback(Vector3 awayFromWorldPosition)
            => PlayKnockback(awayFromWorldPosition, knockbackDistance, knockbackDuration);

        public void PlayKnockback(Vector3 awayFromWorldPosition, float distanceOverride, float durationOverride)
        {
            var distance = distanceOverride > 0f ? distanceOverride : knockbackDistance;
            var duration = durationOverride > 0f ? durationOverride : knockbackDuration;

            if (visualRoot == null || distance <= 0f) return;

            var direction = transform.position - awayFromWorldPosition;
            direction.z = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.right;
            direction.Normalize();

            var punch = direction * distance;

            _knockbackTween?.Kill();
            _knockbackTween = visualRoot.DOPunchPosition(punch, duration, vibrato: 1, elasticity: 0.3f);
        }

        public void RestorePathVisualizerIfPending()
        {
            if (PendingDestination == null || _currentWorldPath == null || _currentWorldPath.Length == 0)
                return;

            pathVisualizer?.ShowPath(BuildVisualPath(transform.position, _currentWorldPath));
        }
    }
}
