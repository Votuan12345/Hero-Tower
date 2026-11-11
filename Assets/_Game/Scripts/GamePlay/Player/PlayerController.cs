using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Camera;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Gameplay;
using HeroTower.Map;
using HeroTower.Shared;
using Lean.Touch;
using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace HeroTower.Player
{
    [RequireComponent(typeof(PlayerMovementController),
        typeof(PlayerPowerOrbVFXController),
        typeof(PlayerReachableGroundRingController))]
    public class PlayerController : MonoBehaviour
    {
        #region Inspector Field

        [Header("Scene References")]
        [SerializeField] private CombatFeelPresetDatabaseSO playerAttackFeelDatabase;
        [SerializeField] private CombatFeelPresetDatabaseSO enemyAttackFeelDatabase;
        [SerializeField] private NodeEffectController nodeEffectController;
        [SerializeField] private CameraController cameraController;

        [SerializeField] private float powerDuration = 0.35f;

        [Header("References")]
        [SerializeField] private PlayerMovementController movement;
        [SerializeField] private PlayerPowerOrbVFXController powerOrbVFXController;
        [SerializeField] private PowerDisplay powerDisplay;
        [SerializeField] private PlayerReachableGroundRingController reachableGroundRing;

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
        [Tooltip("Khoảng cách tới node quái khi chắc thắng bằng cung. Chỉ áp dụng trên cạnh cuối (không bắn qua 2 node).")]
        [SerializeField] private float bowShootDistance = 4f;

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

        [Header("Damage Popup")]
        [SerializeField] private PlayerDamagePopupController damagePopupController;

        [Header("VFX Die")]
        [SerializeField] private GameObject vfxDeath;

        [Header("Slot VFX")]
        [SerializeField] private Transform vfxSlot;

        [Tooltip("VFX debuff relic đặt sẵn trong vfxSlot (để tắt), chỉnh tay vừa model. Trống = RelicPowerFeedback tự tạo.")]
        [SerializeField] private GameObject relicDebuffVfx;

        [Tooltip("VFX Relic Intro đặt sẵn trong vfxSlot (để tắt). Bật khi ngôi sao tới đầu player.")]
        [SerializeField] private GameObject relicIntroVfx;

        [Tooltip("Điểm trên đầu cho ngôi sao Relic Intro. Trống = vị trí PowerDisplay.")]
        [SerializeField] private Transform headAnchor;

        [Tooltip("Transform co BoneFollower bam bone diem tu luc (tat followBoneRotation neu chi can bam vi tri). " +
                 "Dung cho WeaponAttackVFXEvent.attachToBowAnchor.")]
        [SerializeField] private Transform bowVfxAnchor;

        [Header("Center")]
        [Tooltip("Diem giua than Player (dat duoi root, khong dat duoi visualRoot). Dung cho aim/target cua ranged attack.")]
        [SerializeField] private Transform centerPoint;
        #endregion

        private bool _hasLoggedMissingCenter;

        #region  Dependencies
        public PlayerSpineAnimator SpineAnimator => spineAnimator;

        public Vector3 GetCenterPosition()
        {
            if (centerPoint != null)
                return centerPoint.position;

            if (!_hasLoggedMissingCenter)
            {
                _hasLoggedMissingCenter = true;
                GameLogger.LogWarning("[PlayerController] centerPoint chua gan - dung transform.position.");
            }

            return transform.position;
        }
        public PlayerAppearanceController AppearanceController => appearanceController;
        public NodeEffectController NodeEffectController => nodeEffectController;
        public CombatFeelPresetDatabaseSO PlayerAttackFeelDatabase => playerAttackFeelDatabase;
        public CombatFeelPresetDatabaseSO EnemyAttackFeelDatabase => enemyAttackFeelDatabase;
        public CameraController CameraController => cameraController;
        public PathVisualizer PathVisualizer
        {
            get
            {
                var module = MovementModule;
                return module != null && module.PathVisualizer != null
                    ? module.PathVisualizer
                    : null;
            }
        }
        public WeaponDataSO CurrentWeaponData { get; private set; }
        public SkinDataSO CurrentSkinData { get; private set; }

        public PlayerStateMachine StateMachine { get; private set; }
        public MapNode CurrentNode { get; private set; }

        public event Action MovementStarted;
        public event Action MovementCompleted;
        public event Action IdleStateEntered;

        [ShowInInspector, ReadOnly] public int CurrentPower { get; private set; }
        public bool IsInputEnabled => _inputEnabled;
        public int GodGuidesPower => _hasProjectedPower ? _projectedPower : CurrentPower;

        private Tween _powerTween;
        private int _shownPower;
        private bool _inputEnabled = true;
        private MapNode _hoveredNode;
        private bool _hoveredPathIsValid;
        private int _projectedPower;
        private bool _hasProjectedPower;
        private bool _lockedForTimeUp;
        private List<RangeEnemyEntity> _pendingRangeAttackers;
        private bool _rangeAttackHoldActive;
        private UnityEngine.Camera _mainCamera;

        public WeaponType CurrentWeapon => CurrentWeaponData?.weaponType ?? WeaponType.Unarmed;
        private bool _lastAttackWasA = false;

        private CancellationTokenSource _interactionCts;
        private CancellationTokenSource _hurtReactionCts;
        private int _hurtReactionVersion;
        private bool _isDying;
        public CancellationToken InteractionToken => _interactionCts?.Token ?? CancellationToken.None;
        private PlayerInteractionHandler _interactionHandler;
        private PlayerWeaponVFXController _weaponVFXController;
        private bool _movementInitialized;
        private PlayerMovementController MovementModule
        {
            get
            {
                if (movement == null)
                    movement = GetComponent<PlayerMovementController>();

                if (movement != null && !_movementInitialized)
                {
                    movement.Initialize(this);
                    _movementInitialized = true;
                }

                return movement;
            }
        }

        private bool _isGodBlessing;
        public bool LastAttackWasA => _lastAttackWasA;
        private bool IsDivineSwordMode =>
            BoosterManager.Instance != null && BoosterManager.Instance.IsDivineSwordActive;

        public MapNode PendingMoveDestination => MovementModule?.PendingDestination;
        public Transform PowerDisplayAnchor => powerDisplay != null ? powerDisplay.transform : transform;
        public Transform VfxSlot => vfxSlot != null ? vfxSlot : transform;
        public bool IsPowerAnimating => _powerTween != null && _powerTween.IsActive() && _powerTween.IsPlaying();
        public GameObject RelicDebuffVfx => relicDebuffVfx;
        public GameObject RelicIntroVfx => relicIntroVfx;
        public Transform HeadAnchor => headAnchor != null ? headAnchor : PowerDisplayAnchor;

        // Relic Intro: ẩn Power + vòng Energy dưới chân (che/đè ngôi sao). Bật lại khi intro xong / huỷ / vào level mới.
        public void SetRelicIntroHidden(bool hidden)
        {
            powerDisplay?.SetRenderersVisible(!hidden);
            EventBus<RelicIntroVisibilityChangedEvent>.Raise(new RelicIntroVisibilityChangedEvent { Hidden = hidden });
        }

        #endregion

        #region Lifecycle / Init
        private void Reset()
        {
            movement = GetComponent<PlayerMovementController>();
            powerOrbVFXController = GetComponent<PlayerPowerOrbVFXController>();
            if (damagePopupController == null)
                damagePopupController = GetComponent<PlayerDamagePopupController>();
        }

        private void OnValidate()
        {
            if (movement == null)
                movement = GetComponent<PlayerMovementController>();

            if (powerOrbVFXController == null)
                powerOrbVFXController = GetComponent<PlayerPowerOrbVFXController>();

            if (damagePopupController == null)
                damagePopupController = GetComponent<PlayerDamagePopupController>();
        }

        private void Awake()
        {
            StateMachine = new PlayerStateMachine(this);
            _interactionHandler = new PlayerInteractionHandler(this);
            _weaponVFXController = new PlayerWeaponVFXController(vfxSlot, bowVfxAnchor);
            if (powerOrbVFXController == null)
                powerOrbVFXController = GetComponent<PlayerPowerOrbVFXController>();
            if (damagePopupController == null)
                damagePopupController = GetComponent<PlayerDamagePopupController>();
            _ = MovementModule;
            _mainCamera = UnityEngine.Camera.main;

            if (reachableGroundRing == null)
                reachableGroundRing = GetComponent<PlayerReachableGroundRingController>();

            reachableGroundRing?.Initialize(this);
        }

        private void Start()
        {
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
            MovementModule?.Dispose();
            _powerTween?.Kill();
            _interactionCts?.Cancel();
            _interactionCts?.Dispose();
            _hurtReactionCts?.Cancel();
            _hurtReactionCts?.Dispose();
            _weaponVFXController?.DestroySequenceVFX();
            spineAnimator?.Dispose();
        }

        private void Update() => StateMachine.OnUpdate();

        public void Initialize(MapNode startNode, int startPower, bool isPlayerFaceRight = true) =>
            ResetForNode(startNode, isPlayerFaceRight, resetLoadout: true, startPower);

        // Multi-Phase: vào map phase kế, giữ Power / Weapon / Skin / God Blessing.
        public void ContinueAtNode(MapNode startNode, bool isPlayerFaceRight = true) =>
            ResetForNode(startNode, isPlayerFaceRight, resetLoadout: false, CurrentPower);

        private void ResetForNode(MapNode startNode, bool isPlayerFaceRight, bool resetLoadout, int startPower)
        {
            CurrentNode = startNode;
            ClearProjectedPower();
            if (resetLoadout) SetStartPower(startPower);
            SetTimeScale(1f);

            _lastAttackWasA = false;
            if (resetLoadout)
            {
                CurrentWeaponData = unarmedWeaponData;
                CurrentSkinData = defaultSkinData;
                _isGodBlessing = false;
            }
            SetInputEnabled(true);
            _pendingRangeAttackers = null;
            _rangeAttackHoldActive = false;
            appearanceController?.Initialize(CurrentSkinData, CurrentWeaponData);
            spineAnimator?.SetWeaponArrowVisual(CurrentWeaponData);
            _weaponVFXController.SwapCombatVFX(CurrentWeaponData);
            ResetInteractionCts();
            ResetHurtReaction();
            _isDying = false;
            _lockedForTimeUp = false;

            MovementModule?.ResetForLevelStart(startNode, isPlayerFaceRight);
            spineAnimator?.ResetForReuse();
            spineAnimator?.PlayIdle();
            spineAnimator?.ShowIdleArrow(false);

            vfxDeath?.SetActive(false);

            StateMachine.ChangeState(StateMachine.IdleState, force: true);
            MovementModule?.RefreshSortingForCurrentNode();
            RefreshReachableGroundRings();
        }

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
            MovementModule?.CancelMovementPreview();
        }
        #endregion

        #region Event
        private void HandleFingerDown(LeanFinger finger)
        {
            if (!_inputEnabled || finger.IsOverGui || _lockedForTimeUp) return;

            if (IsDivineSwordMode)
            {
                if (!StateMachine.IsState<PlayerIdleState>()) return;
                var node = GetNodeAtScreenPos(finger.ScreenPosition);
                if (node == null) return;
                if (!node.IsInteractable)
                {
                    node.DisableCollider();
                    return;
                }

                if (BoosterManager.Instance.OnDivineSwordHover(node))
                    BeginHover(node);

                return;
            }

            var normalNode = GetNodeAtScreenPos(finger.ScreenPosition);
            if (normalNode == null) return;
            if (normalNode == CurrentNode && !CanRetapCurrentNode(normalNode)) return;
            if (!normalNode.IsInteractable)
            {
                normalNode.DisableCollider();
                return;
            }
            if (!StateMachine.IsState<PlayerIdleState>()) return;
            BeginHover(normalNode);
        }

        private void HandleFingerTap(LeanFinger finger)
        {
            if (!_inputEnabled || finger.IsOverGui || _lockedForTimeUp) return;

            if (IsDivineSwordMode)
            {
                if (!StateMachine.IsState<PlayerIdleState>()) return;
                var node = GetNodeAtScreenPos(finger.ScreenPosition);
                if (node == null) return;
                BoosterManager.Instance.OnDivineSwordTap(node);
                ClearHover();
                return;
            }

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

            if (hoveredNode == CurrentNode)
            {
                ConfirmTapAndClearHover(hoveredNode);

                if (transform.position != CurrentNode.transform.position)
                    MoveToNodeCenterAsync(CurrentNode, InteractionToken, ResolveTappedCurrentNode).Forget();
                else
                    ResolveTappedCurrentNode();

                return;
            }

            var path = MapController.Current.FindPath(CurrentNode, hoveredNode);
            if (path == null)
            {
                NodeEffectController?.ShowInvalidTapEffect(hoveredNode);
                ClearHover();
                return;
            }

            ConfirmTapAndClearHover(hoveredNode);

            if (_interactionHandler.TryBuildBowTrapApproach(path, out var approachPath, out var trap, out var trapNode))
            {
                if (approachPath.Count > 1)
                {
                    MovementModule?.StartNormalTapMovement(
                        approachPath,
                        resolveOnComplete: false,
                        onArrived: () => _interactionHandler.FireBowAtTrap(trap, trapNode));
                }
                else
                {
                    if (transform.position != CurrentNode.transform.position)
                    {
                        MoveToNodeCenterAsync(CurrentNode, InteractionToken, () => _interactionHandler.FireBowAtTrap(trap, trapNode)).Forget();
                    }
                    else
                    {
                        _interactionHandler.FireBowAtTrap(trap, trapNode);
                    }
                }

                return;
            }

            MovementModule?.StartNormalTapMovement(path);
        }

        private void HandleFingerUp(LeanFinger finger)
        {
            if (!_inputEnabled || _lockedForTimeUp) return;

            if (IsDivineSwordMode)
            {
                BoosterManager.Instance.OnDivineSwordHoverEnd();
                ClearHover();
                return;
            }

            ClearHover();
        }
        #endregion

        #region Movement
        public void FaceTarget(Vector3 targetPosition)
        {
            MovementModule?.FaceTarget(targetPosition);
        }

        public async UniTask MoveToPrincessInteractionPointAsync(PrincessEntity princess, CancellationToken ct)
        {
            if (MovementModule != null)
                await MovementModule.MoveToPrincessInteractionPointAsync(princess, ct);
        }

        public async UniTask MoveToNodeCenterAsync(MapNode node, CancellationToken ct, Action callback = null)
        {
            if (MovementModule != null)
            {
                await MovementModule.MoveToNodeCenterAsync(node, ct);
                callback?.Invoke();
            }
        }

        public void RefreshSortingForCurrentNode()
        {
            MovementModule?.RefreshSortingForCurrentNode();
        }

        public void StartMovement(
            List<MapNode> nodePath,
            bool resolveOnComplete = true,
            Action onComplete = null,
            bool showPath = true,
            bool updateProjectedPower = true,
            bool pathAlreadyVisible = false,
            Vector3[] preparedWorldPath = null)
        {
            MovementModule?.StartMovement(
                nodePath,
                resolveOnComplete,
                onComplete,
                showPath,
                updateProjectedPower,
                pathAlreadyVisible,
                preparedWorldPath);
        }

        public async UniTask MoveToNodeWithoutInteractionAsync(MapNode destination, CancellationToken ct)
        {
            if (MovementModule != null)
                await MovementModule.MoveToNodeWithoutInteractionAsync(destination, ct);
        }

        public void TeleportToNode(MapNode node, bool forceIdle = true, Vector2 offset = default(Vector2))
        {
            MovementModule?.TeleportToNode(node, forceIdle, offset);
        }

        public UniTask TeleportToNodeWithEffectAsync(MapNode node, Vector2 teleportOffset, CancellationToken ct)
        {
            return MovementModule != null
                ? MovementModule.TeleportToNodeWithEffectAsync(node, teleportOffset, ct)
                : UniTask.CompletedTask;
        }
        #endregion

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

            UpdateCurrentPowerTxt(false);
        }

        private void UpdateCurrentPowerTxt(bool isAnimated)
        {
            if (powerDisplay == null) return;

            _powerTween?.Kill();

            if (!isAnimated || _shownPower == CurrentPower)
            {
                _shownPower = CurrentPower;
                powerDisplay.Show(CurrentPower.ToString());
                return;
            }

            _powerTween = DOTween.To(() => _shownPower, x =>
            {
                _shownPower = x;
                powerDisplay.Show(x.ToString());
            }, CurrentPower, powerDuration)
                .SetEase(Ease.OutCubic);
        }

        public void PlayPowerDrain(int fromPower, int toPower, bool isFinal)
        {
            if (powerDisplay == null || fromPower == toPower) return;

            _powerTween?.Kill();
            _shownPower = toPower;
            powerDisplay.PlayDrain(fromPower, toPower, isFinal);
        }
        #endregion

        public void SetInputEnabled(bool enabled) => _inputEnabled = enabled;

        public bool IsMovingAlongPath => MovementModule?.IsMovingAlongPath ?? false;

        public void SetTimeUpLock(bool locked) => _lockedForTimeUp = locked;
        public bool IsTimeUpLocked => _lockedForTimeUp;
        public void SetTimeScale(float timeScale) => spineAnimator?.SetTimeScale(timeScale);
        public void PauseMovementInPlace() => MovementModule?.PauseMovementInPlace();
        public void ResumeMovementInPlace() => MovementModule?.ResumeMovementInPlace();

        public void PlayIdleVisualOnly() => spineAnimator?.PlayIdle();
        public void PlayMoveVisualOnly() => spineAnimator?.PlayMove();
        public void PlayKnockback(Vector3 awayFromWorldPosition) => MovementModule?.PlayKnockback(awayFromWorldPosition);
        public void PlayKnockback(Vector3 awayFromWorldPosition, float distanceOverride, float durationOverride)
            => MovementModule?.PlayKnockback(awayFromWorldPosition, distanceOverride, durationOverride);

        private static bool CanRetapCurrentNode(MapNode node) =>
            node != null && node.HasEntityOfType(EntityType.TeleportGate);

        private void ConfirmTapAndClearHover(MapNode node)
        {
            NodeEffectController?.ShowTapConfirmEffect(node);
            EventBus<PlayerTargetSelectedEvent>.Raise(new PlayerTargetSelectedEvent
            {
                NodeId = node.NodeId,
                HasCombatEntity = node.HasCombatEntity()
            });
            ClearHover();
        }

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

            UpdateCurrentPowerTxt(true);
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

            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfx_playerDance);
        }

        public void Revive(int revivePower)
        {
            if (!StateMachine.IsState<PlayerDeadState>()) return;
            ResetInteractionCts();
            ResetHurtReaction();
            _isDying = false;
            _rangeAttackHoldActive = true;

            SetPower(revivePower, false, false);
            SetTimeScale(1f);

            var hasPendingMovement = MovementModule?.PendingDestination != null;
            StateMachine.DeadState.OnRevived(goIdle: !hasPendingMovement);

            spineAnimator.ResetForReuse();
            spineAnimator.PlayIdle();
        }

        public void ShowRevivePowerVFX()
        {
            if (vfxRevive == null) return;
            vfxRevive.SetActive(true);
        }

        public void ForceStop()
        {
            MovementModule?.ForceStopMovement();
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

        public void ForceNextAttackVariant(bool isA) => _lastAttackWasA = !isA;

        #region Animation
        public void PlayDanceWinLoop()
        {
            spineAnimator?.PlayDanceWinLoop();
        }

        public UniTask PlayAttackAsync(
            CancellationToken ct,
            IReadOnlyList<Vector3> targetPositions,
            Vector3 nodePosition,
            ProjectileTrajectoryType arrowType = ProjectileTrajectoryType.Straight,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit = null,
            AttackVariant? forcedVariant = null)
        {
            return PlayAttackCoreAsync(ct, targetPositions, nodePosition, arrowType, onHit, forcedVariant);
        }

        public async UniTask PlayAttackCoreAsync(
            CancellationToken ct,
            IReadOnlyList<Vector3> targetPositions,
            Vector3 nodePosition,
            ProjectileTrajectoryType arrowType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            AttackVariant? forcedVariant)
        {
            var attackWeapon = CurrentWeapon;
            var hitTasks = new List<UniTask>();

            if (spineAnimator != null)
            {
                var variant = ResolveNextAttackVariant(forcedVariant);

                var sequence = CurrentWeaponData?.GetAttackSequence(variant);
                bool hasSequenceData = sequence?.HasSteps == true;

                void OnStepStarted(WeaponAttackStep step, CancellationToken token)
                {
                    _weaponVFXController.PlayAttackStepVFX(step, hasSequenceData, token);

                    ScheduleAttackStepAudio(step, token);
                    ScheduleWorldTargetVFX(step, nodePosition, token);
                }

                void OnStepEnded(WeaponAttackStep step) => _weaponVFXController.DisableStepEndVFX(step);
                void OnMotionStarted(WeaponAttackStep step, CancellationToken token) => _weaponVFXController.PlayAttackMotionVFX(step, token);

                if (attackWeapon == WeaponType.Bow)
                {
                    await ResolveBowAttackAsync(
                        sequence, variant, targetPositions, nodePosition,
                        arrowType, onHit, hitTasks, ct,
                        OnStepStarted, OnStepEnded, OnMotionStarted);
                }
                else
                {
                    void OnStepStartedMelee(WeaponAttackStep step, CancellationToken token)
                    {
                        OnStepStarted(step, token);
                        ScheduleAttackStepHits(step, attackWeapon, onHit, hitTasks, token);
                    }

                    await spineAnimator.PlayAttackAsync(CurrentWeaponData, variant, ct, OnStepStartedMelee, OnStepEnded, OnMotionStarted);
                }
            }
            else
            {
                ResolveNextAttackVariant(forcedVariant);
                ScheduleAttackHit(new AttackHitEvent(), attackWeapon, onHit, hitTasks, ct);
                await UniTask.Delay(TimeSpan.FromSeconds(playerAttackDuration), cancellationToken: ct);
            }

            if (hitTasks.Count > 0)
                await UniTask.WhenAll(hitTasks);
        }

        private AttackVariant ResolveNextAttackVariant(AttackVariant? forcedVariant)
        {
            var variant = PeekNextAttackVariant(forcedVariant);

            if (!forcedVariant.HasValue)
                _lastAttackWasA = !_lastAttackWasA;

            return variant;
        }

        private AttackVariant PeekNextAttackVariant(AttackVariant? forcedVariant)
        {
            if (forcedVariant.HasValue)
                return forcedVariant.Value;

            return !_lastAttackWasA ? AttackVariant.A : AttackVariant.B;
        }

        private async UniTask ResolveBowAttackAsync(
            WeaponAttackSequence sequence,
            AttackVariant variant,
            IReadOnlyList<Vector3> targetPositions,
            Vector3 nodePosition,
            ProjectileTrajectoryType arrowType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            List<UniTask> hitTasks,
            CancellationToken ct,
            Action<WeaponAttackStep, CancellationToken> onStepStarted,
            Action<WeaponAttackStep> onStepEnded,
            Action<WeaponAttackStep, CancellationToken> onMotionStarted)
        {
            var stepPlans = BowShotPlanner.BuildStepPlans(CurrentWeaponData, sequence, variant, targetPositions, nodePosition,
                CountArrowReleases);

            var durationReferencePosition = targetPositions != null && targetPositions.Count > 1
                ? nodePosition
                : targetPositions != null && targetPositions.Count > 0
                    ? targetPositions[0]
                    : nodePosition;

            void OnStepStartedForBow(WeaponAttackStep step, CancellationToken token)
            {
                onStepStarted(step, token);

                if (!BowShotPlanner.ResolveUsesProjectileFlightTiming(step, sequence))
                    ScheduleAttackStepHits(step, CurrentWeapon, onHit, hitTasks, token);
            }

            void OnArrowReleased(int stepIndex, bool isFinal, float duration, CancellationToken token)
            {
                if (stepIndex < 0 || stepIndex >= stepPlans.Count) return;

                var plan = stepPlans[stepIndex];
                var hitEvent = isFinal ? plan.FinalHitEvent : plan.HitEvent;
                if (!plan.UsesProjectileFlightTiming || hitEvent == null) return;

                hitTasks.Add(PlayBowHitAsync(duration, hitEvent, CurrentWeapon, onHit, token));
            }

            void OnRelease(WeaponAttackStep step, bool isFinal, CancellationToken token) =>
                _weaponVFXController.PlayReleaseVFX(step, isFinal, token);

            await spineAnimator.PlayBowAttackAsync(
                CurrentWeaponData, variant, stepPlans, durationReferencePosition, arrowType, ct,
                OnStepStartedForBow, onStepEnded, onMotionStarted, OnArrowReleased, OnRelease);
        }

        private int CountArrowReleases(string animName) =>
            spineAnimator != null ? spineAnimator.CountAnimationEvents(animName, "arrow_release") : 0;

        public int CountUpcomingAttackHitEvents(AttackVariant? forcedVariant = null)
        {
            if (spineAnimator == null)
                return 1;

            var variant = PeekNextAttackVariant(forcedVariant);
            var sequence = CurrentWeaponData?.GetAttackSequence(variant);

            if (sequence?.steps == null)
                return 0;

            var isBow = CurrentWeapon == WeaponType.Bow;
            var count = 0;
            foreach (var step in sequence.steps)
            {
                if (step == null) continue;

                if (isBow)
                {
                    count += BowShotPlanner.CountStepHitSignals(step, sequence, CountArrowReleases(step.animationName));
                    continue;
                }

                if (step.hitEvents == null) continue;

                foreach (var hitEvent in step.hitEvents)
                {
                    if (hitEvent == null || hitEvent.playTargetHurt)
                        count += BowShotPlanner.CountHitSignals(hitEvent);
                }
            }

            return count;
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

        private static void ScheduleAttackStepAudio(WeaponAttackStep step, CancellationToken ct)
        {
            if (step?.audioEvents == null || step.audioEvents.Count == 0)
                return;

            foreach (var audioEvent in step.audioEvents)
                PlayAttackStepAudioAsync(audioEvent, ct).Forget();
        }

        private static void ScheduleWorldTargetVFX(WeaponAttackStep step, Vector3 anchorWorldPosition, CancellationToken ct)
        {
            if (step?.worldTargetVfxEvents == null || step.worldTargetVfxEvents.Count == 0)
                return;

            foreach (var vfxEvent in step.worldTargetVfxEvents)
                PlayWorldTargetVFXAsync(vfxEvent, anchorWorldPosition, ct).Forget();
        }

        private static async UniTaskVoid PlayWorldTargetVFXAsync(WeaponAttackWorldVFXEvent vfxEvent, Vector3 anchorWorldPosition, CancellationToken ct)
        {
            if (vfxEvent?.vfxPrefab == null)
                return;

            try
            {
                if (vfxEvent.delay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(vfxEvent.delay), cancellationToken: ct);

                ct.ThrowIfCancellationRequested();

                var instance = Instantiate(vfxEvent.vfxPrefab, anchorWorldPosition + vfxEvent.worldOffset, Quaternion.Euler(vfxEvent.localRotation), null);
                instance.transform.localScale = vfxEvent.localScale;

                if (vfxEvent.autoDestroyAfter > 0f)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(vfxEvent.autoDestroyAfter), cancellationToken: CancellationToken.None);
                    if (instance != null)
                        Destroy(instance);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private static async UniTaskVoid PlayAttackStepAudioAsync(WeaponAttackAudioEvent audioEvent, CancellationToken ct)
        {
            if (audioEvent?.clip == null)
                return;

            try
            {
                if (audioEvent.delay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(audioEvent.delay), cancellationToken: ct);

                ct.ThrowIfCancellationRequested();
                AudioManager.Instance?.PlaySFX(audioEvent.clip);
            }
            catch (OperationCanceledException)
            {
            }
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

            if (hitEvent?.hitSfxOverride != null)
                AudioManager.Instance?.PlaySFX(hitEvent.hitSfxOverride);
            else
                AudioManager.Instance?.PlayPlayerAttack(weaponType);

            ct.ThrowIfCancellationRequested();

            if (onHit != null)
                await onHit(hitEvent, ct);
        }

        private static async UniTask PlayBowHitAsync(
            float flightDuration,
            AttackHitEvent hitEvent,
            WeaponType weaponType,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit,
            CancellationToken ct)
        {
            var offset = hitEvent?.delay ?? 0f;

            var wait = Mathf.Max(0f, flightDuration + offset);

            if (wait > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(wait), cancellationToken: ct);

            ct.ThrowIfCancellationRequested();

            if (hitEvent?.hitSfxOverride != null)
                AudioManager.Instance?.PlaySFX(hitEvent.hitSfxOverride);
            else
                AudioManager.Instance?.PlayPlayerAttack(weaponType);

            if (onHit != null)
                await onHit(hitEvent ?? new AttackHitEvent(), ct);
        }

        public async UniTask PlayHurtAsync(CancellationToken ct)
        {
            if (_isDying)
                return;

            EventBus<VibrationRequestedEvent>.Raise(new VibrationRequestedEvent
            {
                Type = VibrationType.Medium
            });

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

        public UniTask PlayPowerOrbCollectAsync(EnemyEntity source, CancellationToken ct)
        {
            if (powerOrbVFXController == null)
                powerOrbVFXController = GetComponent<PlayerPowerOrbVFXController>();

            return powerOrbVFXController != null
                ? powerOrbVFXController.PlayCollectAsync(source, transform, ct)
                : UniTask.CompletedTask;
        }

        public UniTask PlayPowerTransferAsync(Vector3 target, int orbCount, CancellationToken ct)
        {
            if (powerOrbVFXController == null)
                powerOrbVFXController = GetComponent<PlayerPowerOrbVFXController>();

            return powerOrbVFXController != null
                ? powerOrbVFXController.PlayTransferAsync(PowerDisplayAnchor.position, target, orbCount, ct)
                : UniTask.CompletedTask;
        }

        public async UniTask PlayDieAsync(CancellationToken ct)
        {
            if (_isDying)
                return;

            if (ct.IsCancellationRequested) return;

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
        internal bool TryGetBowShootDistance(MapNode destination, out float distance)
        {
            distance = bowShootDistance;
            return CurrentWeapon == WeaponType.Bow && bowShootDistance > 0f &&
                   _interactionHandler.PredictsBowRangedCombat(destination, CurrentPower);
        }

        public void SetWeaponVfxPaused(bool paused) => _weaponVFXController?.SetActiveVfxPaused(paused);

        public void SetWeapon(WeaponDataSO weaponData)
        {
            if (_isGodBlessing) return;

            CurrentWeaponData = weaponData != null ? weaponData : unarmedWeaponData;
            appearanceController?.SetWeapon(CurrentWeaponData);
            spineAnimator?.SetWeaponArrowVisual(CurrentWeaponData);

            _weaponVFXController.SwapCombatVFX(CurrentWeaponData);
        }

        public void SetSkin(SkinDataSO skinData)
        {
            if (_isGodBlessing) return;

            CurrentSkinData = skinData != null ? skinData : defaultSkinData;
            appearanceController?.SetSkin(CurrentSkinData);
        }

        // userInitiated = false: revive / tiếp tục sau revive — không tính là node user bấm (Forbidden Power).
        public void ResolveCurrentNode(bool userInitiated = false)
        {
            _interactionHandler.ResolveDestinationInteraction(userInitiated);
        }

        private void ResolveTappedCurrentNode() => ResolveCurrentNode(true);
        #endregion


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
            _hoveredPathIsValid = node == CurrentNode
                ? CanRetapCurrentNode(node)
                : MapController.Current != null && MapController.Current.HasValidPath(CurrentNode, node);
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

        public void ResumePendingMovement()
        {
            var destination = MovementModule?.PendingDestination;
            if (destination == null) return;

            StateMachine.MovingState.Setup(destination);
            StateMachine.ChangeState(StateMachine.MovingState);
            MovementModule?.RestorePathVisualizerIfPending();
            MovementModule?.ResumeMovementInPlace();
        }

        internal void SetCurrentNodeFromMovement(MapNode node)
        {
            CurrentNode = node;
        }

        internal void NotifyMovementStartedFromMovement()
        {
            MovementStarted?.Invoke();
        }

        internal void NotifyMovementCompletedFromMovement()
        {
            MovementCompleted?.Invoke();
        }

        internal void NotifyIdleStateEnteredFromState()
        {
            IdleStateEntered?.Invoke();
        }

        internal int CalculateProjectedPowerForMovement(MapNode node, int startPower)
        {
            return _interactionHandler.CalculateProjectedPower(node, startPower);
        }

        internal void ResolveDestinationInteractionFromMovement()
        {
            _interactionHandler.ResolveDestinationInteraction(true);
        }

        internal void ClearHoverFromMovement()
        {
            ClearHover();
        }

        #region Range Attack Pending
        public bool HasPendingRangeAttackers => _pendingRangeAttackers != null && _pendingRangeAttackers.Count > 0;
        public bool IsRangeAttackHeld => _rangeAttackHoldActive;
        public void ReleaseRangeAttackHold() => _rangeAttackHoldActive = false;
        public void SetPendingRangeAttackers(List<RangeEnemyEntity> attackers)
        {
            if (attackers == null || attackers.Count == 0) return;
            _pendingRangeAttackers = attackers;
        }

        public bool TryConsumePendingRangeAttackers(out List<RangeEnemyEntity> attackers)
        {
            attackers = _pendingRangeAttackers;
            _pendingRangeAttackers = null;
            return attackers != null && attackers.Count > 0;
        }
        #endregion

        #region Interaction API
        public void SetProjectedPower(int power)
        {
            _projectedPower = Mathf.Max(0, power);
            _hasProjectedPower = true;
        }

        public void ShowDamagePopup(int amount) => damagePopupController?.ShowDamage(amount);
        public void SkipLeverCameraFocus() => _interactionHandler.SkipLeverCameraFocus();

        // ─── Multi-Phase ─────────────────────────────────────────────────────────
        public UniTask RevealPhaseExitAsync(DoorEntity door, CancellationToken ct) =>
            _interactionHandler.RevealPhaseExitAsync(door, ct);

        // Sau goal phase 1/2: SaveTheGirl / EndRoom không tự về Idle → đưa về Idle + bật input để đi tới cửa.
        public void ResumeAfterPhaseGoal()
        {
            ResetInteractionCts();
            if (StateMachine.IsState<PlayerDeadState>()) return;

            spineAnimator?.PlayIdle();
            StateMachine.ChangeState(StateMachine.IdleState, force: true);
            SetInputEnabled(true);
            RefreshReachableGroundRings();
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

        public void RefreshReachableGroundRings()
        {
            reachableGroundRing?.RefreshReachableRings();
        }

        public void HideGroundRingsOnNodeAnimated(MapNode node)
        {
            reachableGroundRing?.HideNodeAnimated(node);
        }
        #endregion
    }
}
