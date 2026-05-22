using System;
using System.Collections.Generic;
using System.Linq;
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
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private PathType pathType = PathType.Linear;
        [SerializeField] private float powerDuration = 0.35f;
        
        [Header("References")] 
        [SerializeField] private PathVisualizer pathVisualizer;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private TextMeshPro currentPowerTxt;

        [Header("Input")] 
        [SerializeField] private LayerMask nodeLayerMask = ~0;

        [Header("Attack Anim (Phase 1 stub)")]
        [SerializeField] private float playerAttackDuration = 0.5f;
        [SerializeField] private float playerHurtDuration   = 0.3f;
        [SerializeField] private float playerDieDuration    = 0.8f;
        
        [Header("Spine")]
        [SerializeField] private PlayerSpineAnimator spineAnimator;
        [SerializeField] private PlayerAppearanceController appearanceController;

        [Header("Bow")]
        [SerializeField] private float bowStopOffsetBonus = 1.2f;
        
        [Header("VFX")]
        [SerializeField] private GameObject godBlessingVFX;
        [SerializeField] private ParticleSystem vfxWeapon;
        [SerializeField] private ParticleSystem vfxArmor;
        [SerializeField] private ParticleSystem vfxKey;
        [SerializeField] private ParticleSystem vfxCoin;
        #endregion
        
        // ─── Dependencies ─────────────────────────────
        public PlayerSpineAnimator SpineAnimator => spineAnimator;
        public NodeEffectController NodeEffectController { get; private set; }
        public PathVisualizer PathVisualizer => pathVisualizer;

        // ─── State ───────────────────────────────────────────────────────────────

        public PlayerStateMachine StateMachine { get; private set; }
        public MapNode CurrentNode { get; private set; }

        [ShowInInspector] public int CurrentPower { get; private set; }

        private Tween _moveTween;
        private Tween _powerTween;
        private bool _isFacingRight;
        private bool _inputEnabled = true;
        private MapNode _hoveredNode;
        private bool _hoveredPathIsValid;
        private Quaternion _initialRotation;
        private Vector3[] _currentWorldPath;
        private Vector3 _lastPosition;
        
        // Weapon
        public WeaponType CurrentWeapon { get; private set; } = WeaponType.Unarmed;
        private bool _lastAttackWasA = false;

        // CancellationToken cho combat sequence
        private CancellationTokenSource _interactionCts;
        public CancellationToken InteractionToken => _interactionCts?.Token ?? CancellationToken.None;
        
        // ─── Helper — Divine Sword mode check ────────────────────────────────────

        private bool IsDivineSwordMode =>
            BoosterManager.Instance != null && BoosterManager.Instance.IsDivineSwordActive;
        
        #region Lifecycle / Init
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
            _interactionCts?.Cancel();
            _interactionCts?.Dispose();
        }

        private void Update() => StateMachine.OnUpdate();

        // ─── Init ────────────────────────────────────────────────────────────────

        public void Initialize(MapNode startNode, int startPower)
        {
            CurrentNode = startNode;
            SetStartPower(startPower);
            transform.position = startNode.transform.position;
            _lastPosition = transform.position;
            
            // reset mỗi level
            _lastAttackWasA = false;
            CurrentWeapon   = WeaponType.Unarmed;
            appearanceController?.Initialize();
            ResetInteractionCts();
            
            SetFacing(true);
            spineAnimator?.PlayIdle();
            spineAnimator?.ShowIdleArrow(false); 
            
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
                BoosterManager.Instance.OnDivineSwordHover(node);

                if (node.HasCombatEntity())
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
        
        public void StartMovement(List<MapNode> nodePath)
        {
            StateMachine.MovingState.Setup(nodePath);
            StateMachine.ChangeState(StateMachine.MovingState);
            foreach (var node in nodePath)
                node.MarkVisited();

            var destination = nodePath[^1];
            var worldPath = MapController.Current.GetFullMovePath(nodePath);

            ApplyDestinationStopOffset(destination, ref worldPath);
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
                    
                    Vector3 delta = transform.position - _lastPosition;

                    if (Mathf.Abs(delta.x) > 0.001f)
                    {
                        SetFacing(delta.x > 0);
                    }

                    _lastPosition = transform.position;
                })
                .OnComplete(() => OnMovementComplete(destination));
        }

        private void OnMovementComplete(MapNode destination)
        {
            transform.rotation = _initialRotation;
            CurrentNode = destination;
            ResolveDestinationInteraction();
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
            ResetInteractionCts();
            ClearHover();
            StateMachine.ChangeState(StateMachine.IdleState, force: true);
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
        
        public UniTask PlayAttackAsync(CancellationToken ct)
        {
            var trigger = spineAnimator != null
                ? spineAnimator.PlayAttackAsync(CurrentWeapon, _lastAttackWasA, ct)
                : UniTask.Delay(TimeSpan.FromSeconds(playerAttackDuration), cancellationToken: ct);
            _lastAttackWasA = !_lastAttackWasA;
            return trigger;
        }

        public UniTask PlayHurtAsync(CancellationToken ct) =>
            spineAnimator != null
                ? spineAnimator.PlayHurtAsync(ct)
                : UniTask.Delay(TimeSpan.FromSeconds(playerHurtDuration), cancellationToken: ct);

        public UniTask PlayDieAsync(CancellationToken ct) =>
            spineAnimator != null
                ? spineAnimator.PlayDieAsync(ct)
                : UniTask.Delay(TimeSpan.FromSeconds(playerDieDuration), cancellationToken: ct);
        
        #region SetItem: Weapon/Armor
        public float GetBowStopOffsetBonus() =>
            CurrentWeapon == WeaponType.Bow ? bowStopOffsetBonus : 0f;
        
        public void SetWeapon(WeaponType weaponType)
        {
            CurrentWeapon = weaponType;
            appearanceController?.SetWeapon(weaponType);
            GameLogger.Log($"[Player] SetWeapon: {weaponType}");
        }

        public void SetArmor(ItemDataSO armorData)
        {
            appearanceController?.SetClothes(ClothesType.Armor);
            GameLogger.Log("[Player] SetArmor");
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
        #endregion

        private void ResolveDestinationInteraction()
        {
            var result = InteractionResolver.Resolve(CurrentNode, CurrentPower);

            // ── Auto collect coins ────────────────────────────────────────────────────
            if (result.CoinDelta > 0)
            {
                CollectAllCoins(CurrentNode);
            }

            // IsLethal check (DeBuff Dead)
            if (result.IsLethal)
            {
                SetPower(0);
                EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
                StateMachine.ChangeState(StateMachine.DeadState);
                return;
            }

            // ── Resolve interaction ───────────────────────────────────────────────────
            switch (result.ResultType)
            {
                case InteractionResultType.Empty:
                    spineAnimator?.PlayIdle();
                    StateMachine.ChangeState(StateMachine.IdleState);
                    break;

                // Combat: delegate toàn bộ sang AttackState
                case InteractionResultType.CombatWin:
                case InteractionResultType.CombatLose:
                    ResetInteractionCts();
                    StateMachine.AttackState.Setup(result, CurrentNode);
                    StateMachine.ChangeState(StateMachine.AttackState);
                    break;

                // Item: apply power ngay (không có anim), check weapon/armor
                case InteractionResultType.BuffCollected:
                case InteractionResultType.DeBuffCollected:
                case InteractionResultType.MultiplierCollected:
                    CollectItem(CurrentNode, result);
                    break;

                case InteractionResultType.KeyCollected:
                    CollectItem(CurrentNode, result);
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
        
        #region Collected

        private static void CollectAllCoins(MapNode node)
        {
            var coins = node.Entities.OfType<CoinEntity>().ToList();
            foreach (var coin in coins)
                coin.Collect();
        }

        private void CollectItem(MapNode node, InteractionResult result)
        {
            var item = node.Entities.OfType<ItemEntity>().FirstOrDefault();
            if (item == null) return;
            
            var itemData = item.GetData<ItemDataSO>();
            item.Collect();
            CollectItemAsync(itemData, result, InteractionToken).Forget();
        }
        
        private async UniTaskVoid CollectItemAsync(ItemDataSO itemData, InteractionResult result,
            CancellationToken ct)
        {
            try
            {
                bool isSpecial = itemData != null && (itemData.isWeapon || itemData.isArmor)
                                 || result.ResultType == InteractionResultType.KeyCollected;

                // VFX
                PlayCollectVFX(result.ResultType, itemData);
                
                if (isSpecial)
                {
                    await spineAnimator.PlayDanceRewardAsync(ct);
                }
                else
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(0.2f), cancellationToken: ct);
                }

                // Apply power sau anim
                if (result.PowerMultiplier > 0f)
                    SetPower(Mathf.RoundToInt(CurrentPower * result.PowerMultiplier));
                else if (result.PowerDelta != 0)
                    SetPower(CurrentPower + result.PowerDelta);
                
                // Appearance
                if (itemData != null)
                {
                    if (itemData.isWeapon) SetWeapon(itemData.weaponType);
                    else if (itemData.isArmor) SetArmor(itemData);
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                StateMachine.ChangeState(StateMachine.IdleState);
            }
        }

        private void PlayCollectVFX(InteractionResultType type, ItemDataSO itemData)
        {
            if (itemData != null)
            {
                if (itemData.isWeapon || itemData.isArmor)
                {
                    var vfx = itemData.isArmor ? vfxArmor : vfxWeapon;
                    vfx?.Play();
                    return;
                }
            }

            switch (type)
            {
                case InteractionResultType.KeyCollected:
                    vfxKey?.Play();
                    break;
                default:
                    vfxCoin?.Play();
                    break;
            }
        }
        #endregion

        private static void RescuePrincess(MapNode node)
        {
            var princess = node.Entities
                .OfType<PrincessEntity>()
                .FirstOrDefault();

            princess?.Rescue();
        }
    }
}