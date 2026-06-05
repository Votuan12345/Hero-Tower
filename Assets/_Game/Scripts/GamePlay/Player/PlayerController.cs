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
        [SerializeField] private PowerDisplay powerDisplay;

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

        [Header("Default Weapon")]
        [SerializeField] private WeaponDataSO unarmedWeaponData;
        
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
        public PlayerSpineAnimator SpineAnimator => spineAnimator;
        public NodeEffectController NodeEffectController { get; private set; }
        public PathVisualizer PathVisualizer => pathVisualizer;
        public WeaponDataSO CurrentWeaponData { get; private set; }
        // ─── State ───────────────────────────────────────────────────────────────

        public PlayerStateMachine StateMachine { get; private set; }
        public MapNode CurrentNode { get; private set; }

        [ShowInInspector, ReadOnly] public int CurrentPower { get; private set; }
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
        private int _projectedPower;
        private bool _hasProjectedPower;
        
        private GameObject _vfxInstanceA;
        private GameObject _vfxInstanceB;
        
        // Weapon
        public WeaponType CurrentWeapon => CurrentWeaponData?.weaponType ?? WeaponType.Unarmed;
        private bool _lastAttackWasA = false;

        // CancellationToken cho combat sequence
        private CancellationTokenSource _interactionCts;
        public CancellationToken InteractionToken => _interactionCts?.Token ?? CancellationToken.None;
        // ─── Helper — Divine Sword mode check ────────────────────────────────────
        public bool LastAttackWasA => _lastAttackWasA;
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
        }

        private void Update() => StateMachine.OnUpdate();

        // ─── Init ────────────────────────────────────────────────────────────────

        public void Initialize(MapNode startNode, int startPower, bool isPlayerFaceRight = true)
        {
            CurrentNode = startNode;
            ClearProjectedPower();
            SetStartPower(startPower);
            transform.position = startNode.transform.position;
            _lastPosition = transform.position;
            _currentMoveAnchorWorld = transform.position;
            
            _lastAttackWasA = false;
            CurrentWeaponData = unarmedWeaponData;
            appearanceController?.Initialize();
            SwapCombatVFX(CurrentWeaponData);
            ResetInteractionCts();
            
            SetFacing(isPlayerFaceRight);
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
        
        public void StartMovement(List<MapNode> nodePath, bool resolveOnComplete = true, Action onComplete = null)
        {
            StateMachine.MovingState.Setup(nodePath);
            StateMachine.ChangeState(StateMachine.MovingState);
            foreach (var node in nodePath)
                node.MarkVisited();

            var destination = nodePath[^1];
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

        private void OnMovementComplete(MapNode destination, bool resolveInteraction = true, Action onComplete = null)
        {
            transform.rotation = _initialRotation;
            CurrentNode = destination;
            _currentMoveAnchorWorld = transform.position;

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
            // Destroy cũ
            DestroyVFX(ref _vfxInstanceA);
            DestroyVFX(ref _vfxInstanceB);

            if (weaponData == null) return;
            
            _vfxInstanceA = SpawnVFX(weaponData.vfxAttackA);
            _vfxInstanceB = SpawnVFX(weaponData.vfxAttackB);
        }
        
        private GameObject SpawnVFX(WeaponVFXConfig config)
        {
            if (config?.vfxPrefab == null) return null;
            var go = Instantiate(config.vfxPrefab, vfxSlot);
            go.transform.localPosition = config.offset;
            go.SetActive(false);
            return go;
        }

        private static void DestroyVFX(ref GameObject go)
        {
            if (go == null) return;
            Destroy(go);
            go = null;
        }

        public async UniTaskVoid PlayCombatVFXAsync(bool isAttackA, CancellationToken ct)
        {
            var config   = isAttackA ? CurrentWeaponData?.vfxAttackA : CurrentWeaponData?.vfxAttackB;
            var instance = isAttackA ? _vfxInstanceA : _vfxInstanceB;
            if (config == null || instance == null) return;

            try
            {
                if (config.delay > 0f)
                    await UniTask.Delay(
                        TimeSpan.FromSeconds(config.delay),
                        cancellationToken: ct);
                
                instance.SetActive(true);
                // ParticleSystem Stop Action = Disable → tự tắt
            }
            catch (OperationCanceledException) { }
        }

        // ─── Public API ──────────────────────────────────────────────────────────

        public void SetInputEnabled(bool enabled) => _inputEnabled = enabled;

        public void SetPower(int power, bool isVFX = true)
        {
            if (power > 0 && vfxPowerUp != null && isVFX)
            {
                vfxPowerUp.SetActive(true);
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
        
        public UniTask PlayAttackAsync(CancellationToken ct, Vector3? arrowTarget = null)
        {
            UniTask trigger;

            if (spineAnimator != null)
            {
                bool isA = !_lastAttackWasA;
                trigger = (CurrentWeapon == WeaponType.Bow && arrowTarget.HasValue)
                    ? spineAnimator.PlayBowAttackAsync(isA, arrowTarget.Value, ct)
                    : spineAnimator.PlayAttackAsync(CurrentWeapon, isA, ct);
            }
            else
            {
                trigger = UniTask.Delay(TimeSpan.FromSeconds(playerAttackDuration), cancellationToken: ct);
            }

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
        
        public void SetWeapon(WeaponDataSO weaponData)
        {
            CurrentWeaponData = weaponData != null ? weaponData : unarmedWeaponData;
            appearanceController?.SetWeapon(weaponData);
            
            // Swap VFX
            SwapCombatVFX(weaponData);
        }

        public void SetArmor()
        {
            appearanceController?.SetClothes(ClothesType.Armor);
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
            
            FaceTarget(CurrentNode.transform.position);
            
            // ── Auto collect coins ────────────────────────────────────────────────────
            if (result.CoinDelta > 0)
            {
                CollectAllCoins(CurrentNode);
            }

            // IsLethal check (DeBuff Dead)
            if (result.IsLethal)
            {
                StateMachine.DeadState.SetDeathContext(result.RevivePower, CurrentNode);
                SetPower(0);
                EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
                StateMachine.ChangeState(StateMachine.DeadState);
                return;
            }

            // ── Resolve interaction ───────────────────────────────────────────────────
            if (IsItemResult(result.ResultType) && TryGetRewardedAdItem(CurrentNode, out var rewardedAdItem))
            {
                ResetInteractionCts();
                CollectRewardedAdItemAsync(rewardedAdItem, InteractionToken).Forget();
                return;
            }

            switch (result.ResultType)
            {
                case InteractionResultType.Empty:
                    spineAnimator?.PlayIdle();
                    StateMachine.ChangeState(StateMachine.IdleState);
                    break;

                // Combat: delegate toàn bộ sang AttackState
                case InteractionResultType.CombatWin:
                    SetProjectedPower(CurrentPower + result.PowerDelta);
                    ResetInteractionCts();
                    StateMachine.AttackState.Setup(result, CurrentNode);
                    StateMachine.ChangeState(StateMachine.AttackState);
                    break;

                case InteractionResultType.CombatLose:
                    SetProjectedPower(0);
                    ResetInteractionCts();
                    StateMachine.AttackState.Setup(result, CurrentNode);
                    StateMachine.ChangeState(StateMachine.AttackState);
                    break;

                // Item: apply power ngay (không có anim), check weapon/armor
                case InteractionResultType.BuffCollected:
                case InteractionResultType.DeBuffCollected:
                case InteractionResultType.MultiplierCollected:
                    CollectItems(CurrentNode);
                    break;

                case InteractionResultType.KeyCollected:
                    CollectItems(CurrentNode);
                    break;

                case InteractionResultType.PrincessRescued:
                    ResetInteractionCts();
                    StateMachine.SaveTheGirlState.Setup(CurrentNode);
                    StateMachine.ChangeState(StateMachine.SaveTheGirlState);
                    break;
                case InteractionResultType.EndRoomReached:
                    ResetInteractionCts();
                    StateMachine.EndRoomState.Setup(CurrentNode);
                    StateMachine.ChangeState(StateMachine.EndRoomState);
                    break;
            }
        }
       
        
        #region Collected

        private static void CollectAllCoins(MapNode node)
        {
            var coins = node.Entities.OfType<CoinEntity>().ToList();
            foreach (var coin in coins)
                coin.Collect();
        }

        private void CollectItems(MapNode node)
        {
            var items = node.Entities.OfType<ItemEntity>().ToList();
            if (items.Count == 0)
            {
                StateMachine.ChangeState(StateMachine.IdleState);
                return;
            }

            CollectItemsAsync(items, InteractionToken).Forget();
        }

        private void SetProjectedPower(int power)
        {
            _projectedPower = Mathf.Max(0, power);
            _hasProjectedPower = true;
        }

        private int CalculateProjectedPower(MapNode node, int startPower)
        {
            if (node == null || !node.IsInteractable)
                return startPower;

            var result = InteractionResolver.Resolve(node, startPower);
            if (result.IsLethal || result.ResultType == InteractionResultType.CombatLose)
                return 0;

            if (result.ResultType == InteractionResultType.CombatWin)
                return startPower + result.PowerDelta;

            var power = startPower;
            foreach (var item in node.Entities.OfType<ItemEntity>().ToList())
            {
                if (item == null || !item.IsActive) continue;
                if (item.RequireRewardedAd) continue;

                var itemResult = InteractionResolver.ResolveItem(item, power);
                if (itemResult.IsLethal)
                    return 0;

                if (itemResult.PowerMultiplier > 0f)
                    power = Mathf.RoundToInt(power * itemResult.PowerMultiplier);
                else if (itemResult.PowerDelta != 0)
                    power += itemResult.PowerDelta;
            }

            return power;
        }
        
        private async UniTask CollectItemsAsync(List<ItemEntity> items,
            CancellationToken ct)
        {
            bool weaponEquipped = false;
            int virtualPower = CurrentPower;
            int finalPower = CurrentPower;
            bool hasLethal = false;
            int lethalRevivePower = 0;
            bool hasSpecialEffect = false;
            InteractionResultType vfxType = InteractionResultType.BuffCollected;
            ItemDataSO vfxItemData = null;

            try
            {
                foreach (var item in items)
                {
                    if (item == null || !item.IsActive) continue;

                    var itemData = item.GetData<ItemDataSO>();
                    var result = InteractionResolver.ResolveItem(item, virtualPower);

                    item.Collect();

                    if (result.IsLethal)
                    {
                        hasLethal = true;
                        lethalRevivePower = result.RevivePower;
                        break;
                    }

                    if (result.PowerMultiplier > 0f)
                    {
                        virtualPower = Mathf.RoundToInt(virtualPower * result.PowerMultiplier);
                    }
                    else if (result.PowerDelta != 0)
                    {
                        virtualPower += result.PowerDelta;
                    }

                    finalPower = virtualPower;

                    if (vfxItemData == null)
                    {
                        vfxType = result.ResultType;
                        vfxItemData = itemData;
                    }

                    hasSpecialEffect |= (itemData != null && (itemData.IsWeapon || itemData.isArmor))
                                        || result.ResultType == InteractionResultType.KeyCollected;

                    if (itemData == null) continue;

                    if (itemData.IsWeapon)
                    {
                        if (weaponEquipped) continue;
                        weaponEquipped = true;
                        SetWeapon(itemData.weaponData);
                    }
                    else if (itemData.isArmor)
                    {
                        SetArmor();
                    }
                }

                if (hasLethal)
                {
                    SetProjectedPower(0);
                    StateMachine.DeadState.SetDeathContext(lethalRevivePower, CurrentNode);
                    SetPower(0);
                    EventBus<LevelFailedEvent>.Raise(new LevelFailedEvent());
                    StateMachine.ChangeState(StateMachine.DeadState);
                    return;
                }

                SetProjectedPower(finalPower);

                if (vfxItemData != null)
                    PlayCollectVFX(vfxType, vfxItemData);

                if (hasSpecialEffect) await spineAnimator.PlayDanceRewardAsync(ct);
                else await UniTask.Delay(TimeSpan.FromSeconds(0.2f), cancellationToken: ct);

                if (finalPower != CurrentPower)
                    SetPower(finalPower);
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (!StateMachine.IsState<PlayerDeadState>())
                    StateMachine.ChangeState(StateMachine.IdleState);
            }
        }

        private static bool IsItemResult(InteractionResultType resultType)
        {
            return resultType is InteractionResultType.BuffCollected
                or InteractionResultType.DeBuffCollected
                or InteractionResultType.MultiplierCollected
                or InteractionResultType.KeyCollected;
        }

        private static bool TryGetRewardedAdItem(MapNode node, out ItemEntity rewardedAdItem)
        {
            rewardedAdItem = node?.Entities
                .OfType<ItemEntity>()
                .FirstOrDefault(item => item != null && item.IsActive && item.RequireRewardedAd);

            return rewardedAdItem != null;
        }

        private async UniTaskVoid CollectRewardedAdItemAsync(ItemEntity item, CancellationToken ct)
        {
            SetInputEnabled(false);

            try
            {
                var success = await ShowRewardedItemAdAsync(item, ct);
                if (!success)
                {
                    SetProjectedPower(CurrentPower);
                    RemoveSkippedRewardedAdItem(item);
                    GameLogger.Log("[RewardedAd] Item reward skipped. Reward was not granted.");
                    return;
                }

                if (item == null || !item.IsActive)
                {
                    SetProjectedPower(CurrentPower);
                    return;
                }

                await CollectItemsAsync(new List<ItemEntity> { item }, ct);
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (!StateMachine.IsState<PlayerDeadState>())
                {
                    SetInputEnabled(true);
                    StateMachine.ChangeState(StateMachine.IdleState);
                }
            }
        }

        private async UniTask<bool> ShowRewardedItemAdAsync(ItemEntity item, CancellationToken ct)
        {
            GameLogger.Log($"[RewardedAd] Show item reward ad placeholder. Item={item?.EntityId}");

            if (mockRewardedAdDelay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(mockRewardedAdDelay), cancellationToken: ct);

            GameLogger.Log($"[RewardedAd] Placeholder result: {(mockRewardedAdSuccess ? "success" : "failed")}");
            return mockRewardedAdSuccess;
        }

        private static void RemoveSkippedRewardedAdItem(ItemEntity item)
        {
            if (item == null || !item.IsActive) return;

            item.OnRemoved();
            item.RequestDespawn();
        }

        private void PlayCollectVFX(InteractionResultType type, ItemDataSO itemData)
        {
            if (itemData != null)
            {
                if (itemData.IsWeapon || itemData.isArmor)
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
                default:
                    AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxCollectItem);
                    vfxCoin?.SetActive(true);
                    break;
            }
        }
        #endregion
    }
}
