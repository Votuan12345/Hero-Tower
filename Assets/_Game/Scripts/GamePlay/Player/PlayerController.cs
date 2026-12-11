using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Camera;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Gameplay;
using HeroTower.Map;
using HeroTower.Shared;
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
        [SerializeField] private HeroTower.Pet.PetController pet;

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

        [Header("Hero Model")]
        [Tooltip("Object Model: khung chứa model hero (motion root, flip, SlotVFX).")]
        [SerializeField] private Transform modelFrame;
        private Vector3 _visualLiftBase;
        private bool _visualLifted;
        [Tooltip("Model hero mặc định. Trống = dùng spineAnimator / appearanceController / bowVfxAnchor gán trực tiếp ở trên.")]
        [SerializeField] private HeroTower.Hero.HeroModelView defaultHeroModel;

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
        public bool IsFacingRight => MovementModule != null && MovementModule.IsFacingRight;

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
        public HeroTower.Pet.PetController Pet => pet;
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
        public HeroTower.Hero.HeroLoadout Loadout { get; private set; } = HeroTower.Hero.HeroLoadout.Identity;
        public HeroTower.Hero.HeroDataSO CurrentHero { get; private set; }
        private HeroTower.Hero.HeroLocomotionTable _locomotionTable;
        public SkinDataSO CurrentSkinData { get; private set; }

        public PlayerStateMachine StateMachine { get; private set; }
        public MapNode CurrentNode => movement != null ? movement.CurrentNode : null;

        public event Action MovementStarted
        {
            add { if (MovementModule != null) MovementModule.Started += value; }
            remove { if (movement != null) movement.Started -= value; }
        }

        public event Action MovementCompleted
        {
            add { if (MovementModule != null) MovementModule.Completed += value; }
            remove { if (movement != null) movement.Completed -= value; }
        }

        public event Action IdleStateEntered;

        [ShowInInspector, ReadOnly] public int CurrentPower { get; private set; }
        public bool IsInputOpen => _inputGate.IsOpen;
        internal IPlayerTapOverride TapOverride { get; private set; }
        public int GodGuidesPower => _hasProjectedPower ? _projectedPower : CurrentPower;

        private Tween _powerTween;
        private bool _relicIntroHidden;
        private bool _petRevivePowerHidden;
        private int _shownPower;
        private readonly PlayerInputGate _inputGate = new PlayerInputGate();
        private int _projectedPower;
        private bool _hasProjectedPower;
        private List<RangeEnemyEntity> _pendingRangeAttackers;
        private bool _rangeAttackHoldActive;
        private PlayerTapInput _tapInput;

        public WeaponType CurrentWeapon => CurrentWeaponData?.weaponType ?? WeaponType.Unarmed;

        private CancellationTokenSource _interactionCts;
        private CancellationTokenSource _hurtReactionCts;
        private int _hurtReactionVersion;
        private bool _isDying;
        public CancellationToken InteractionToken => _interactionCts?.Token ?? CancellationToken.None;
        private PlayerInteractionHandler _interactionHandler;
        private PlayerWeaponVFXController _weaponVFXController;
        private PlayerAttackPipeline _attackPipeline;
        private PlayerCloneAttackController _cloneAttackController;
        private GameObject _mountInstance;
        private GameObject _mountSource;
        private Transform _baseVfxSlot;
        private Transform _baseHeadAnchor;
        private Transform _baseCenterPoint;
        private readonly List<string> _pendingEquipAnimations = new();
        private readonly Game.Core.AddressableHandleCache _heroModelCache = new();
        private HeroTower.Hero.HeroModelView _spawnedHeroModel;
        private HeroTower.Hero.HeroModelView _boundHeroModel;
        private readonly HashSet<string> _failedHeroIds = new();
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
                    movement.InteractionMoveStarted += HandleInteractionMoveStarted;
                    movement.InteractionArrived += HandleInteractionArrived;
                    _movementInitialized = true;
                }

                return movement;
            }
        }

        private bool _isGodBlessing;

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
            _relicIntroHidden = hidden;
            RefreshPowerDisplayVisibility();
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
            _baseVfxSlot = vfxSlot;
            _baseHeadAnchor = headAnchor;
            _baseCenterPoint = centerPoint;
            BindHeroModel(defaultHeroModel);
            if (powerOrbVFXController == null)
                powerOrbVFXController = GetComponent<PlayerPowerOrbVFXController>();
            if (damagePopupController == null)
                damagePopupController = GetComponent<PlayerDamagePopupController>();
            _ = MovementModule;
            _tapInput = new PlayerTapInput(this, UnityEngine.Camera.main, nodeLayerMask, nodeEffectController);

            if (reachableGroundRing == null)
                reachableGroundRing = GetComponent<PlayerReachableGroundRingController>();

            reachableGroundRing?.Initialize(this);
        }

        private void BindHeroModel(HeroTower.Hero.HeroModelView view)
        {
            _boundHeroModel = view;
            if (view != null)
            {
                spineAnimator = view.SpineAnimator;
                appearanceController = view.Appearance;
                bowVfxAnchor = view.BowVfxAnchor;
                vfxSlot = view.VfxSlotOverride != null ? view.VfxSlotOverride : _baseVfxSlot;
                headAnchor = view.HeadAnchorOverride != null ? view.HeadAnchorOverride : _baseHeadAnchor;
                centerPoint = view.CenterOverride != null ? view.CenterOverride : _baseCenterPoint;
            }

            _weaponVFXController?.DestroySequenceVFX();
            _weaponVFXController = new PlayerWeaponVFXController(vfxSlot, bowVfxAnchor);
            _cloneAttackController?.Dispose();
            _cloneAttackController = new PlayerCloneAttackController(spineAnimator, appearanceController, vfxSlot);
            _attackPipeline = new PlayerAttackPipeline(spineAnimator, _weaponVFXController, playerAttackDuration, _cloneAttackController);

            if (spineAnimator != null && modelFrame != null)
                spineAnimator.BindMotionRoot(modelFrame);
            BindPowerDisplayLift(spineAnimator);

            DestroyMount();
            RefreshMount();
        }

        // Gọi lúc load level, trước khi spawn map và Initialize. Hero mới không load được → dùng hero mặc định.
        public async UniTask ApplyHeroAsync(
            HeroTower.Hero.HeroDataSO hero,
            HeroTower.Hero.HeroDataSO defaultHero,
            CancellationToken ct)
        {
            if (hero == null) hero = defaultHero;
            if (hero == null || hero == CurrentHero) return;

            HeroTower.Hero.HeroModelView view = defaultHeroModel;
            string loadedKey = null;

            if (hero != defaultHero)
            {
                view = await SpawnHeroModelAsync(hero, ct);
                if (view != null)
                {
                    loadedKey = hero.modelPrefab.RuntimeKey.ToString();
                }
                else
                {
                    hero = defaultHero;
                    view = defaultHeroModel;
                    if (hero == CurrentHero) return;
                }
            }

            if (view != _boundHeroModel)
            {
                spineAnimator?.Dispose();
                if (_spawnedHeroModel != null && _spawnedHeroModel != view)
                    Destroy(_spawnedHeroModel.gameObject);
                if (defaultHeroModel != null)
                    defaultHeroModel.gameObject.SetActive(view == defaultHeroModel);

                _spawnedHeroModel = view != defaultHeroModel ? view : null;
                BindHeroModel(view);
            }

            _heroModelCache.ReleaseAllExcept(loadedKey);
            Loadout = HeroTower.Hero.HeroLoadout.From(hero, logMissing: hero != defaultHero);
            _locomotionTable = new HeroTower.Hero.HeroLocomotionTable(hero.locomotion);
            spineAnimator?.SetLocomotion(_locomotionTable);
            CurrentHero = hero;
        }

        // Trả null khi không dựng được (log 1 lần mỗi hero, các lần sau dùng thẳng hero mặc định).
        // Load theo token huỷ của Player chứ không theo flow: Restart huỷ flow cũ không được giải phóng handle mà flow mới đang dùng chung.
        private async UniTask<HeroTower.Hero.HeroModelView> SpawnHeroModelAsync(HeroTower.Hero.HeroDataSO hero, CancellationToken ct)
        {
            if (_failedHeroIds.Contains(hero.heroId)) return null;

            if (defaultHeroModel == null)
                return FailHeroModel(hero, "Player chưa gán defaultHeroModel");
            if (hero.modelPrefab == null || !hero.modelPrefab.RuntimeKeyIsValid())
                return FailHeroModel(hero, "modelPrefab trống");

            var prefab = await _heroModelCache.LoadAsync(hero.modelPrefab, destroyCancellationToken, "PlayerController");
            ct.ThrowIfCancellationRequested();
            if (prefab == null)
                return FailHeroModel(hero, "load Addressables lỗi");

            var instance = Instantiate(prefab, modelFrame != null ? modelFrame : transform, false);
            var view = instance.GetComponent<HeroTower.Hero.HeroModelView>();
            if (view != null) return view;

            Destroy(instance);
            return FailHeroModel(hero, "prefab thiếu HeroModelView");
        }

        private HeroTower.Hero.HeroModelView FailHeroModel(HeroTower.Hero.HeroDataSO hero, string reason)
        {
            _failedHeroIds.Add(hero.heroId);
            GameLogger.LogWarning($"[PlayerController] Không dựng được model hero '{hero.heroId}' ({reason}) → dùng hero mặc định.");
            return null;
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
            StateMachine?.AttackState.DisposeGroundHitVfxPool();
            _interactionHandler?.DisposeVfx();
            if (movement != null)
            {
                movement.InteractionMoveStarted -= HandleInteractionMoveStarted;
                movement.InteractionArrived -= HandleInteractionArrived;
            }
            MovementModule?.Dispose();
            _powerTween?.Kill();
            _interactionCts?.Cancel();
            _interactionCts?.Dispose();
            _hurtReactionCts?.Cancel();
            _hurtReactionCts?.Dispose();
            _weaponVFXController?.DestroySequenceVFX();
            _cloneAttackController?.Dispose();
            if (_liftSource != null) _liftSource.VisualLiftChanged -= ApplyPowerDisplayLift;
            spineAnimator?.Dispose();
            _heroModelCache.ReleaseAll();
        }

        private void Update() => StateMachine.OnUpdate();

        private float _powerDisplayBaseLocalY = float.NaN;
        private PlayerSpineAnimator _liftSource;

        private void BindPowerDisplayLift(PlayerSpineAnimator source)
        {
            if (_liftSource != null) _liftSource.VisualLiftChanged -= ApplyPowerDisplayLift;
            _liftSource = source;
            if (_liftSource != null) _liftSource.VisualLiftChanged += ApplyPowerDisplayLift;
            ApplyPowerDisplayLift(_liftSource != null ? _liftSource.VisualLift : 0f);
        }

        // Hero bay: đẩy PowerDisplay lên theo độ nâng thân (cất / hạ cánh mượt), hết bay về 0.
        private void ApplyPowerDisplayLift(float lift)
        {
            if (powerDisplay == null) return;

            var target = powerDisplay.transform;
            if (float.IsNaN(_powerDisplayBaseLocalY))
                _powerDisplayBaseLocalY = target.localPosition.y;

            var parentScale = target.parent != null ? Mathf.Abs(target.parent.lossyScale.y) : 1f;
            var position = target.localPosition;
            position.y = _powerDisplayBaseLocalY + (parentScale > 1e-4f ? lift / parentScale : lift);
            target.localPosition = position;
        }

        public void Initialize(MapNode startNode, int startPower, bool isPlayerFaceRight = true) =>
            ResetForNode(startNode, isPlayerFaceRight, resetLoadout: true, startPower);

        // Multi-Phase: vào map phase kế, giữ Power / Weapon / Skin / God Blessing.
        public void ContinueAtNode(MapNode startNode, bool isPlayerFaceRight = true) =>
            ResetForNode(startNode, isPlayerFaceRight, resetLoadout: false, CurrentPower);

        private void ResetForNode(MapNode startNode, bool isPlayerFaceRight, bool resetLoadout, int startPower)
        {
            ClearProjectedPower();
            if (resetLoadout) SetStartPower(startPower);
            SetTimeScale(1f);

            _attackPipeline.ResetVariant();
            _pendingEquipAnimations.Clear();
            if (resetLoadout)
            {
                CurrentWeaponData = ResolveWeapon(null);
                CurrentSkinData = ResolveSkin(null);
                _isGodBlessing = false;
            }
            SetInputEnabled(true);
            _pendingRangeAttackers = null;
            _rangeAttackHoldActive = false;
            appearanceController?.Initialize(CurrentSkinData, CurrentWeaponData);
            spineAnimator?.SetWeaponArrowVisual(CurrentWeaponData);
            _weaponVFXController.SwapCombatVFX(CurrentWeaponData);
            RefreshMount();
            ResetInteractionCts();
            ResetHurtReaction();
            _isDying = false;
            SetTimeUpLock(false);

            MovementModule?.ResetForLevelStart(startNode, isPlayerFaceRight);
            spineAnimator?.ResetForReuse();
            RefreshLocomotion();
            spineAnimator?.PlayIdle();
            spineAnimator?.ShowIdleArrow(false);

            vfxDeath?.SetActive(false);

            StateMachine.ChangeState(StateMachine.IdleState, force: true);
            MovementModule?.RefreshSortingForCurrentNode();
            RefreshReachableGroundRings();
        }

        private void OnEnable() => _tapInput.Enable();

        private void OnDisable()
        {
            _tapInput.Disable();
            MovementModule?.CancelMovementPreview();
        }
        #endregion

        #region Tap
        internal void HandleNodeTapped(MapNode hoveredNode)
        {
            if (hoveredNode == CurrentNode)
            {
                _tapInput.ConfirmTap(hoveredNode);

                if (transform.position != CurrentNode.transform.position)
                    MoveToNodeCenterAsync(CurrentNode, InteractionToken, ResolveTappedCurrentNode).Forget();
                else
                    ResolveTappedCurrentNode();

                return;
            }

            var path = MapController.Current.FindPath(CurrentNode, hoveredNode);
            if (path == null)
            {
                _tapInput.ShowInvalidTap(hoveredNode);
                return;
            }

            _tapInput.ConfirmTap(hoveredNode);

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

        public async UniTask MoveToNodeWithoutInteractionAsync(MapNode destination, CancellationToken ct)
        {
            if (MovementModule != null)
                await MovementModule.MoveToNodeWithoutInteractionAsync(destination, ct);
        }

        public void TeleportToNode(MapNode node, bool forceIdle = true, Vector2 offset = default(Vector2))
        {
            MovementModule?.TeleportToNode(node, forceIdle, offset);
        }

        public async UniTask TeleportToNodeWithEffectAsync(MapNode node, Vector2 teleportOffset, CancellationToken ct)
        {
            if (MovementModule == null || node == null)
                return;

            await MovementModule.TeleportToNodeWithEffectAsync(node, teleportOffset, ct);

            if (!StateMachine.IsState<PlayerDeadState>())
            {
                SetPendingRangeAttackersOnArrival(node);
                StateMachine.ChangeState(StateMachine.IdleState, force: true);
            }
        }

        private void HandleInteractionMoveStarted(MapNode destination)
        {
            SetProjectedPower(_interactionHandler.CalculateProjectedPower(destination, CurrentPower));
        }

        private void HandleInteractionArrived(MapNode destination)
        {
            HideGroundRingsOnNodeAnimated(destination);
            SetPendingRangeAttackersOnArrival(destination);
            ResolveCurrentNode(true);
        }

        internal void SetPendingRangeAttackersOnArrival(MapNode node)
        {
            var rangeAttackers = RangeEnemyEntity.ResolveAttackersOnArrival(node);
            if (rangeAttackers != null && rangeAttackers.Count > 0)
                SetPendingRangeAttackers(rangeAttackers);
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
            if (powerDisplay == null || _petRevivePowerHidden) return;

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

        public void SetInputEnabled(bool enabled) => _inputGate.Set(PlayerInputLock.Busy, !enabled);
        public void LockInput(PlayerInputLock reason) => _inputGate.Lock(reason);
        public void UnlockInput(PlayerInputLock reason) => _inputGate.Unlock(reason);
        public bool IsInputLocked(PlayerInputLock reason) => _inputGate.IsLocked(reason);

        public bool IsMovingAlongPath => MovementModule?.IsMovingAlongPath ?? false;

        public void SetTimeUpLock(bool locked) => _inputGate.Set(PlayerInputLock.TimeUp, locked);
        public bool IsTimeUpLocked => _inputGate.IsLocked(PlayerInputLock.TimeUp);
        public void SetTimeScale(float timeScale) => spineAnimator?.SetTimeScale(timeScale);
        public void PauseMovementInPlace() => MovementModule?.PauseMovementInPlace();
        public void ResumeMovementInPlace() => MovementModule?.ResumeMovementInPlace();

        public void PlayIdleVisualOnly() => spineAnimator?.PlayIdle();
        public void PlayMoveVisualOnly() => spineAnimator?.PlayMove();
        public void PlayKnockback(Vector3 awayFromWorldPosition) => MovementModule?.PlayKnockback(awayFromWorldPosition);
        public void PlayKnockback(Vector3 awayFromWorldPosition, float distanceOverride, float durationOverride)
            => MovementModule?.PlayKnockback(awayFromWorldPosition, distanceOverride, durationOverride);

        #region Power
        internal void SetPetRevivePowerHidden(bool hidden, bool animateOnReveal = false)
        {
            if (_petRevivePowerHidden == hidden) return;

            if (hidden)
                UpdateCurrentPowerTxt(false);

            _petRevivePowerHidden = hidden;
            if (!hidden)
                UpdateCurrentPowerTxt(animateOnReveal);

            RefreshPowerDisplayVisibility();
        }

        private void RefreshPowerDisplayVisibility() =>
            powerDisplay?.SetRenderersVisible(!_relicIntroHidden && !_petRevivePowerHidden);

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
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxPlayerYeah);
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

        // Chỉ dịch hình (modelFrame), không đổi vị trí logic / node. 0 = trả về chỗ cũ.
        public void SetVisualLift(float height)
        {
            if (modelFrame == null) return;

            if (!_visualLifted)
            {
                if (Mathf.Approximately(height, 0f)) return;
                _visualLiftBase = modelFrame.localPosition;
                _visualLifted = true;
            }

            modelFrame.localPosition = _visualLiftBase + Vector3.up * height;
            if (Mathf.Approximately(height, 0f))
                _visualLifted = false;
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
            _tapInput.ClearHover();
            StateMachine.ChangeState(StateMachine.IdleState, force: true);
        }

        public void SetGodBlessingSkin(WeaponDataSO weaponDataSo, SkinDataSO skinDataSo)
        {
            if (_isGodBlessing) return;

            // Chưa áp hero nào → dùng đồ God của booster như cũ; có hero → đồ God của hero, thiếu thì giữ đồ đang cầm.
            bool noHero = Loadout == HeroTower.Hero.HeroLoadout.Identity;
            var godWeapon = noHero ? weaponDataSo : Loadout.GodWeaponOr(CurrentWeaponData);
            var godSkin = noHero ? skinDataSo : Loadout.GodSkinOr(CurrentSkinData);
            ApplyWeapon(godWeapon != null ? godWeapon : CurrentWeaponData);
            ApplySkin(godSkin != null ? godSkin : CurrentSkinData);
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

        public UniTask PlayAttackAsync(
            CancellationToken ct,
            IReadOnlyList<Vector3> targetPositions,
            Vector3 nodePosition,
            ProjectileTrajectoryType arrowType = ProjectileTrajectoryType.Straight,
            Func<AttackHitEvent, CancellationToken, UniTask> onHit = null,
            AttackVariant? forcedVariant = null) =>
            _attackPipeline.PlayAsync(CurrentWeaponData, ct, targetPositions, nodePosition, arrowType, onHit, forcedVariant,
                BuildAttackApproach());

        private AttackApproach BuildAttackApproach()
        {
            if (MovementModule == null) return default;
            var node = MovementModule.CurrentNode;
            return new AttackApproach(MovementModule.GetApproachPathFromStand(), node != null ? node.GetStopOffset() : 0f);
        }

        public int CountUpcomingAttackHitEvents(AttackVariant? forcedVariant = null) =>
            _attackPipeline.CountUpcomingHitEvents(CurrentWeaponData, forcedVariant);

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
            // Boss: đứng sát đối diện như cầm kiếm để boss gầm vào player.
            return CurrentWeapon == WeaponType.Bow && bowShootDistance > 0f &&
                   destination != null && !destination.HasEntityOfType(EntityType.Boss) &&
                   _interactionHandler.PredictsBowRangedCombat(destination, CurrentPower);
        }

        public void SetWeaponVfxPaused(bool paused) => _weaponVFXController?.SetActiveVfxPaused(paused);

        public void SetWeapon(WeaponDataSO weaponData)
        {
            if (_isGodBlessing) return;
            var resolved = ResolveWeapon(weaponData);
            if (resolved != CurrentWeaponData) QueueEquipAnimation(resolved?.equipAnimation);
            ApplyWeapon(resolved);
        }

        public void SetSkin(SkinDataSO skinData)
        {
            if (_isGodBlessing) return;
            var resolved = ResolveSkin(skinData);
            if (resolved != CurrentSkinData) QueueEquipAnimation(resolved?.equipAnimation);
            ApplySkin(resolved);
        }

        // Anim mặc đồ chờ chạy: luồng nhận đồ (nhặt item, rương) gọi trước điệu nhảy nhận thưởng.
        public async UniTask PlayPendingEquipAnimationsAsync(CancellationToken ct)
        {
            while (_pendingEquipAnimations.Count > 0)
            {
                var animationName = _pendingEquipAnimations[0];
                _pendingEquipAnimations.RemoveAt(0);
                if (spineAnimator != null)
                    await spineAnimator.PlayEquipAnimationAsync(animationName, ct);
            }
        }

        private void QueueEquipAnimation(string animationName)
        {
            if (!string.IsNullOrEmpty(animationName))
                _pendingEquipAnimations.Add(animationName);
        }

        private WeaponDataSO ResolveWeapon(WeaponDataSO weaponData) =>
            Loadout.ResolveWeapon(weaponData != null ? weaponData : unarmedWeaponData);

        private SkinDataSO ResolveSkin(SkinDataSO skinData) =>
            Loadout.ResolveSkin(skinData != null ? skinData : defaultSkinData);

        private void ApplyWeapon(WeaponDataSO weaponData)
        {
            CurrentWeaponData = weaponData;
            appearanceController?.SetWeapon(CurrentWeaponData);
            spineAnimator?.SetWeaponArrowVisual(CurrentWeaponData);
            RefreshLocomotion();

            _weaponVFXController.SwapCombatVFX(CurrentWeaponData);
            RefreshMount();
        }

        private void RefreshMount()
        {
            var prefab = CurrentWeaponData != null ? CurrentWeaponData.mountPrefab : null;
            var parent = spineAnimator != null && spineAnimator.SkeletonAnimation != null
                ? spineAnimator.SkeletonAnimation.transform
                : null;
            if (prefab == _mountSource && _mountInstance != null && _mountInstance.transform.parent == parent) return;

            DestroyMount();
            if (prefab == null || parent == null) return;

            _mountInstance = Instantiate(prefab, parent, false);
            _mountSource = prefab;
            if (_mountInstance.TryGetComponent<HeroTower.Hero.WeaponMountView>(out var view))
                view.Bind(spineAnimator);
            else
                GameLogger.LogWarning($"[PlayerController] mountPrefab '{prefab.name}' thiếu WeaponMountView.");
        }

        private void DestroyMount()
        {
            if (_mountInstance != null) Destroy(_mountInstance);
            _mountInstance = null;
            _mountSource = null;
        }

        private ClothesType CurrentClothes => CurrentSkinData != null ? CurrentSkinData.clothesType : ClothesType.Original;

        private void RefreshLocomotion() => spineAnimator?.RefreshLocomotion(CurrentClothes, CurrentWeapon);

        public AudioClip ResolveMoveLoopSfx(AudioClip fallback) =>
            _locomotionTable != null ? _locomotionTable.ResolveMoveLoopSfx(CurrentClothes, CurrentWeapon, fallback) : fallback;

        private void ApplySkin(SkinDataSO skinData)
        {
            CurrentSkinData = skinData;
            appearanceController?.SetSkin(CurrentSkinData);
            RefreshLocomotion();
        }

        // userInitiated = false: revive / tiếp tục sau revive — không tính là node user bấm (Forbidden Power).
        public void ResolveCurrentNode(bool userInitiated = false)
        {
            _interactionHandler.ResolveDestinationInteraction(userInitiated);
        }

        private void ResolveTappedCurrentNode() => ResolveCurrentNode(true);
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

        public void SetTapOverride(IPlayerTapOverride tapOverride) => TapOverride = tapOverride;

        public void ClearTapOverride(IPlayerTapOverride tapOverride)
        {
            if (TapOverride == tapOverride)
                TapOverride = null;
        }

        internal void NotifyIdleStateEntered()
        {
            IdleStateEntered?.Invoke();
        }

        internal void ClearHover() => _tapInput.ClearHover();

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
        public void ShowGainPopup(int amount) => damagePopupController?.ShowGain(amount);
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
