using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Gameplay;
using HeroTower.Map;
using Lean.Touch;
using UnityEngine;

namespace HeroTower.Player
{
    public class PlayerController : MonoBehaviour
    {
        // ─── Inspector ───────────────────────────────────────────────────────────

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private PathType pathType = PathType.Linear;

        [Header("References")]
        [SerializeField] private PathVisualizer pathVisualizer;

        [Header("Input")]
        [SerializeField] private LayerMask nodeLayerMask = ~0;

        // ─── Dependencies ─────────────────────────────

        public NodeEffectController NodeEffectController { get; private set; }
        public PathVisualizer        PathVisualizer       => pathVisualizer;

        // ─── State ───────────────────────────────────────────────────────────────

        public PlayerStateMachine StateMachine { get; private set; }
        public MapNode            CurrentNode  { get; private set; }
        public int                CurrentPower { get; private set; }
        
        private bool  _inputEnabled = true;
        private Tween _moveTween;
        private MapNode _hoveredNode;
        private bool _hoveredPathIsValid;
        private Quaternion _initialRotation;
        
        // ─── Lifecycle ───────────────────────────────────────────────────────────

        private void Awake()
        {
            _initialRotation = transform.rotation;
            StateMachine = new PlayerStateMachine(this);
        }

        private void Start()
        {
            NodeEffectController = GameManager.Instance.NodeEffectController;
        }

        private void OnDestroy()
        {
            _moveTween?.Kill();
        }

        private void Update()      => StateMachine.OnUpdate();
        private void FixedUpdate() => StateMachine.OnFixedUpdate();

        // ─── Init ────────────────────────────────────────────────────────────────
        public void Initialize(MapNode startNode)
        {
            Initialize(startNode, CurrentPower);
        }

        public void Initialize(MapNode startNode, int startPower)
        {
            CurrentNode            = startNode;
            SetPower(startPower);
            transform.position     = startNode.transform.position;
            StateMachine.ChangeState(StateMachine.IdleState, force: true);
        }

        // ─── LeanTouch ───────────────────────────────────────────────────────────

        private void OnEnable()
        {
            LeanTouch.OnFingerDown += HandleFingerDown;
            LeanTouch.OnFingerTap  += HandleFingerTap;
            LeanTouch.OnFingerUp   += HandleFingerUp;
        }

        private void OnDisable()
        {
            LeanTouch.OnFingerDown -= HandleFingerDown;
            LeanTouch.OnFingerTap  -= HandleFingerTap;
            LeanTouch.OnFingerUp   -= HandleFingerUp;
        }

        private void HandleFingerDown(LeanFinger finger)
        {
            if (!_inputEnabled || finger.IsOverGui) return;
            
            var node = GetNodeAtScreenPos(finger.ScreenPosition);

            if (node == null || node == CurrentNode) return;
            
            if (!StateMachine.IsState<PlayerIdleState>()) return;
            BeginHover(node);
        }

        private void HandleFingerTap(LeanFinger finger)
        {
            if (!_inputEnabled || finger.IsOverGui) return;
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
            ClearHover();
        }

        // ─── Movement  ───────────────────────────

        public void StartMovement(List<MapNode> nodePath)
        {
            StateMachine.MovingState.Setup(nodePath);
            StateMachine.ChangeState(StateMachine.MovingState);

            var destination = nodePath[^1];
            var worldPath   = MapController.Current.GetFullMovePath(nodePath);

            pathVisualizer?.ShowPath(worldPath);

            if (worldPath.Length <= 1)
            {
                OnMovementComplete(destination);
                return;
            }

            _moveTween?.Kill();
            _moveTween = transform
                .DOPath(worldPath, moveSpeed, pathType)
                .SetSpeedBased()
                .SetEase(Ease.Linear)
                .OnComplete(() => OnMovementComplete(destination));
        }

        private void OnMovementComplete(MapNode destination)
        {
            transform.rotation = _initialRotation;
            CurrentNode = destination;
            ResolveDestinationInteraction();
        }


        // ─── EventBus Handlers ───────────────────────────────────────────────────

        // ─── Public API ──────────────────────────────────────────────────────────

        public void SetInputEnabled(bool enabled) => _inputEnabled = enabled;

        public void SetPower(int power)
        {
            var oldPower = CurrentPower;
            CurrentPower = Mathf.Max(0, power);

            if (oldPower == CurrentPower) return;

            EventBus<PlayerPowerChangedEvent>.Raise(new PlayerPowerChangedEvent
            {
                OldPower = oldPower,
                NewPower = CurrentPower
            });
        }

        public void Revive(float revivePower)
        {
            if (!StateMachine.IsState<PlayerDeadState>()) return;
            SetPower(Mathf.RoundToInt(revivePower));
            StateMachine.DeadState.OnRevived();
        }

        public void ForceStop()
        {
            _moveTween?.Kill();
            ClearHover();
            StateMachine.ChangeState(StateMachine.IdleState, force: true);
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────

        private MapNode GetNodeAtScreenPos(Vector2 screenPos)
        {
            var worldPos = UnityEngine.Camera.main.ScreenToWorldPoint(screenPos);
            var hit      = Physics2D.OverlapPoint(worldPos, nodeLayerMask);
            return hit?.GetComponent<MapNode>();
        }

        private void BeginHover(MapNode node)
        {
            ClearHover();
            
            _hoveredNode = node;
            _hoveredPathIsValid = MapController.Current.HasValidPath(CurrentNode, node);
            NodeEffectController?.ShowHoverEffect(node, _hoveredPathIsValid);
        }

        private void ClearHover()
        {
            if (_hoveredNode != null)
                NodeEffectController?.HideHoverEffect(_hoveredNode);

            _hoveredNode = null;
            _hoveredPathIsValid = false;
        }

        private void ResolveDestinationInteraction()
        {
            var result = InteractionResolver.Resolve(CurrentNode, CurrentPower);
            if (result.PowerDelta != 0)
                SetPower(CurrentPower + result.PowerDelta);

            switch (result.ResultType)
            {
                case InteractionResultType.Empty:
                    StateMachine.ChangeState(StateMachine.IdleState);
                    break;

                case InteractionResultType.CombatWin:
                    StateMachine.ChangeState(StateMachine.AttackState);

                    if (result.ShouldDefeatNode)
                        DefeatCombatEntities(CurrentNode);

                    StateMachine.ChangeState(StateMachine.IdleState);
                    break;

                case InteractionResultType.CombatLose:
                    EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
                    StateMachine.ChangeState(StateMachine.DeadState);
                    break;

                case InteractionResultType.BuffCollected:
                case InteractionResultType.DeBuffCollected:
                case InteractionResultType.MultiplierCollected:
                case InteractionResultType.KeyCollected:
                    CollectItem(CurrentNode);
                    StateMachine.ChangeState(StateMachine.IdleState);
                    break;

                case InteractionResultType.PrincessRescued:
                    RescuePrincess(CurrentNode);
                    StateMachine.ChangeState(StateMachine.IdleState);
                    break;
            }
        }

        private static void DefeatCombatEntities(MapNode node)
        {
            var targets = node.Entities
                .OfType<EnemyEntity>()
                .ToList();

            foreach (var enemy in targets)
                enemy.OnDefeated();
        }

        private static void CollectItem(MapNode node)
        {
            var item = node.Entities
                .OfType<ItemEntity>()
                .FirstOrDefault();

            item?.Collect();
        }

        private static void RescuePrincess(MapNode node)
        {
            var princess = node.Entities
                .OfType<PrincessEntity>()
                .FirstOrDefault();

            princess?.Rescue();
        }
    }
}
