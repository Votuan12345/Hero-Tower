using System.Collections.Generic;
using System.Linq;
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

namespace HeroTower.Player
{
    public class PlayerController : MonoBehaviour
    {
        // ─── Inspector ───────────────────────────────────────────────────────────

        [Header("Movement")] 
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private PathType pathType = PathType.Linear;
        [SerializeField] private float powerDuration = 0.35f;
        
        [Header("References")] 
        [SerializeField] private PathVisualizer pathVisualizer;
        [SerializeField] private TextMeshPro currentPowerTxt;
        [SerializeField] private GameObject godBlessingVFX;
        
        [Header("Input")] 
        [SerializeField] private LayerMask nodeLayerMask = ~0;

        // ─── Dependencies ─────────────────────────────

        public NodeEffectController NodeEffectController { get; private set; }
        public PathVisualizer PathVisualizer => pathVisualizer;

        // ─── State ───────────────────────────────────────────────────────────────

        public PlayerStateMachine StateMachine { get; private set; }
        public MapNode CurrentNode { get; private set; }

        [ShowInInspector] public int CurrentPower { get; private set; }
        
        private Tween _moveTween;
        private Tween _powerTween;
        
        private bool _inputEnabled = true;
        private MapNode _hoveredNode;
        private bool _hoveredPathIsValid;
        private Quaternion _initialRotation;
        private Vector3[] _currentWorldPath; 
        
        // ─── Helper — Divine Sword mode check ────────────────────────────────────

        private bool IsDivineSwordMode =>
            BoosterManager.Instance != null && BoosterManager.Instance.IsDivineSwordActive;
        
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
            _powerTween?.Kill(); 
        }

        private void Update() => StateMachine.OnUpdate();

        // ─── Init ────────────────────────────────────────────────────────────────

        public void Initialize(MapNode startNode, int startPower)
        {
            CurrentNode = startNode;
            SetStartPower(startPower);
            transform.position = startNode.transform.position;
            StateMachine.ChangeState(StateMachine.IdleState, force: true);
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

        private void HandleFingerDown(LeanFinger finger)
        {
            if (!_inputEnabled || finger.IsOverGui) return;
            
            // ── Divine Sword mode ─────────────────────────────────────────────────
            if (IsDivineSwordMode)
            {
                if (!StateMachine.IsState<PlayerIdleState>()) return;
                var node = GetNodeAtScreenPos(finger.ScreenPosition);
                BoosterManager.Instance.OnDivineSwordHover(node);
                
                if(node.HasCombatEntity(node))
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

        // ─── Movement  ───────────────────────────

        public void StartMovement(List<MapNode> nodePath)
        {
            StateMachine.MovingState.Setup(nodePath);
            StateMachine.ChangeState(StateMachine.MovingState);
            foreach (var node in nodePath)
                node.MarkVisited();

            var destination = nodePath[^1];
            var worldPath = MapController.Current.GetFullMovePath(nodePath);
            
            ApplyDestinationStopOffset(destination, worldPath);
            _currentWorldPath = worldPath;
            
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
                .OnUpdate(() =>
                {
                    pathVisualizer?.UpdateDotsByPlayerPosition(transform.position);
                })
                .OnComplete(() => OnMovementComplete(destination));
        }

        private void OnMovementComplete(MapNode destination)
        {
            transform.rotation = _initialRotation;
            CurrentNode = destination;
            ResolveDestinationInteraction();
        }
        
        private static void ApplyDestinationStopOffset(MapNode destination, Vector3[] worldPath)
        {
            if (destination == null || worldPath == null || worldPath.Length < 2) return;

            var offset = destination.GetStopOffset();
            if (offset <= 0f) return;

            float distRemaining = offset;

            for (int i = worldPath.Length - 1; i >= 1; i--)
            {
                Vector3 segEnd   = worldPath[i];
                Vector3 segStart = worldPath[i - 1];
                float   segLen   = Vector3.Distance(segStart, segEnd);

                if (segLen < 0.0001f) continue;

                if (distRemaining <= segLen)
                {
                    worldPath[^1] = segEnd + (segStart - segEnd) / segLen * distRemaining;
                    return;
                }

                distRemaining -= segLen;
            }
            
            worldPath[^1] = worldPath[0];
        }


        // ─── EventBus Handlers ───────────────────────────────────────────────────
        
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
            if (currentPowerTxt == null) return;

            _powerTween?.Kill();

            if (!isAnimated)
            {
                currentPowerTxt.SetText(CurrentPower.ToString());
                return;
            }
            
            var from = oldPower;
            _powerTween = DOTween.To(() => from, x =>
                {
                    from = x;
                    currentPowerTxt.SetText(x.ToString());
                }, CurrentPower, powerDuration)
                .SetEase(Ease.OutCubic);
        }
        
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

            UpdateCurrentPowerTxt(oldPower, true);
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

        public void ShowGodBlessingVFX(bool show)
        {
            if(godBlessingVFX == null) return;
            
            godBlessingVFX.SetActive(show);
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────

        private MapNode GetNodeAtScreenPos(Vector2 screenPos)
        {
            var worldPos = UnityEngine.Camera.main.ScreenToWorldPoint(screenPos);
            var hit = Physics2D.OverlapPoint(worldPos, nodeLayerMask);
            return hit?.GetComponent<MapNode>();
        }

        private void BeginHover(MapNode node)
        {
            ClearHover();

            _hoveredNode = node;
            //_hoveredPathIsValid = MapController.Current.HasValidPath(CurrentNode, node);
            _hoveredPathIsValid = true; // luôn hiện hover
            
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

            // ── Apply power ───────────────────────────────────────────────────────
            // Multiplier: dùng PowerMultiplier
            if (result.PowerMultiplier > 0f)
                SetPower(Mathf.RoundToInt(CurrentPower * result.PowerMultiplier));
            // Buff / DeBuff / Combat: dùng PowerDelta
            else if (result.PowerDelta != 0)
                SetPower(CurrentPower + result.PowerDelta);
            
            if (result.IsLethal)
            {
                EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
                SetPower(0);
                StateMachine.ChangeState(StateMachine.DeadState);
                return; 
            }

            // ── Resolve interaction ───────────────────────────────────────────────
            switch (result.ResultType)
            {
                case InteractionResultType.Empty:
                    StateMachine.ChangeState(StateMachine.IdleState);
                    break;

                case InteractionResultType.CombatWin:
                    if (result.ShouldDefeatNode)
                        DefeatCombatEntities(CurrentNode);

                    // TODO: StateMachine.AttackState → đợi anim callback → IdleState
                    StateMachine.ChangeState(StateMachine.IdleState);
                    break;

                case InteractionResultType.CombatLose:
                    EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
                    SetPower(0);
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