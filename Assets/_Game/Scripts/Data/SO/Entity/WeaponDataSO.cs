using System.Collections.Generic;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;
using HeroTower.Player;
using UnityEngine.Serialization;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "Weapon_", menuName = "HeroTower/Weapon/Weapon Data")]
    public class WeaponDataSO : ScriptableObject
    {
        [Header("Identity")]
        public WeaponType weaponType;
        public WeaponTier tier;

        [Header("Skin")]
        [Tooltip("Tên skin trong Spine, ví dụ: weapon/bow_1, weapon/sword_2")]
        public string skinName;

        [Header("Hero")]
        [Tooltip("Hình item trên map khi hero dùng vũ khí này. Trống = giữ hình của prefab item.")]
        public Sprite mapSprite;
        [Tooltip("Prefab item trên map khi hero dùng vũ khí này. Trống = prefab item gốc. Phải có ItemEntity.")]
        public GameObject mapItemPrefab;
        [Tooltip("Anim chạy 1 lần khi nhặt. Trống = không chạy.")]
        public string equipAnimation;
        [Tooltip("Vật cưỡi gắn dưới chân hero khi cầm vũ khí này (vd. mây). Trống = không có. Cần WeaponMountView.")]
        public GameObject mountPrefab;

        [Header("Attack Sequence")]
        public WeaponAttackSequence attackA = new();
        public WeaponAttackSequence attackB = new();
        
        [Header("Attack Sequence — Boss")]
        public WeaponAttackSequence attackC = new();

        [Header("Attack Sequence — Chest (quái rương)")]
        public WeaponAttackSequence attackChest = new();

        [Header("Attack Sequence — Trap (bắn bẫy, trống = B)")]
        public WeaponAttackSequence attackTrap = new();

        [Header("Arrow Prefabs")]
        [HideIf(nameof(IsHideArrowFields))]
        public GameObject idleArrowPrefab;
        [HideIf(nameof(IsHideArrowFields))]
        public ArrowProjectile flyArrowPrefab;
        [HideIf(nameof(IsHideArrowFields))]
        [FormerlySerializedAs("arrowTransform")]
        [Tooltip("Áp dụng cho Idle Arrow (mũi tên đứng yên trên cung trước khi bắn).")]
        public ArrowIconTranform idleArrowTransform;
        [HideIf(nameof(IsHideArrowFields))]
        [Tooltip("Áp dụng cho Fly Arrow (mũi tên đang bay)")]
        public ArrowIconTranform flyArrowTransform;

        [Header("Release (một hero có cả súng lẫn cung)")]
        [HideIf(nameof(IsHideArrowFields))]
        [Tooltip("Event Spine thả đạn của vũ khí này. Trống = event mặc định của hero (PlayerSpineAnimator.releaseEventName).")]
        public string releaseEventOverride;
        [HideIf(nameof(IsHideArrowFields))]
        public BowLaunchOrigin launchOrigin;

        private bool IsShowMultiShot => weaponType == WeaponType.Bow;

        // Ô trống lùi dần: Chest → C → A, Trap → B → A.
        public WeaponAttackSequence GetAttackSequence(AttackVariant variant) => variant switch
        {
            AttackVariant.Trap => FilledOr(attackTrap, AttackVariant.B),
            AttackVariant.B => FilledOr(attackB, AttackVariant.A),
            AttackVariant.C => FilledOr(attackC, AttackVariant.A),
            AttackVariant.Chest => FilledOr(attackChest, AttackVariant.C),
            _ => attackA
        };

        private WeaponAttackSequence FilledOr(WeaponAttackSequence sequence, AttackVariant fallback) =>
            sequence != null && sequence.HasSteps ? sequence : GetAttackSequence(fallback);

        public ArrowProjectile GetFlyArrowPrefab(AttackVariant variant)
        {
            var sequence = GetAttackSequence(variant);
            return sequence?.flyArrowPrefabOverride != null ? sequence.flyArrowPrefabOverride : flyArrowPrefab;
        }
        
        private bool IsHideArrowFields => weaponType != WeaponType.Bow;

#if UNITY_EDITOR
        private static string _attackSequenceClipboardJson;

        [Button("Copy Attack A"), BoxGroup("Clipboard")]
        private void CopyAttackA() => CopyAttackSequence(attackA);

        [Button("Paste To Attack A"), BoxGroup("Clipboard")]
        private void PasteToAttackA() => PasteAttackSequence(ref attackA, "Paste Attack A");

        [Button("Copy Attack B"), BoxGroup("Clipboard")]
        private void CopyAttackB() => CopyAttackSequence(attackB);

        [Button("Paste To Attack B"), BoxGroup("Clipboard")]
        private void PasteToAttackB() => PasteAttackSequence(ref attackB, "Paste Attack C");

        [Button("Copy Attack C"), BoxGroup("Clipboard")]
        private void CopyAttackC() => CopyAttackSequence(attackC);

        [Button("Paste To Attack C"), BoxGroup("Clipboard")]
        private void PasteToAttackC() => PasteAttackSequence(ref attackC, "Paste Attack C");

        [Button("Copy Attack Chest"), BoxGroup("Clipboard")]
        private void CopyAttackChest() => CopyAttackSequence(attackChest);

        [Button("Paste To Attack Chest"), BoxGroup("Clipboard")]
        private void PasteToAttackChest() => PasteAttackSequence(ref attackChest, "Paste Attack Chest");

        [Button("Copy Attack Trap"), BoxGroup("Clipboard")]
        private void CopyAttackTrap() => CopyAttackSequence(attackTrap);

        [Button("Paste To Attack Trap"), BoxGroup("Clipboard")]
        private void PasteToAttackTrap() => PasteAttackSequence(ref attackTrap, "Paste Attack Trap");

        private static void CopyAttackSequence(WeaponAttackSequence sequence)
        {
            _attackSequenceClipboardJson = EditorJsonUtility.ToJson(sequence ?? new WeaponAttackSequence());
        }

        private void PasteAttackSequence(ref WeaponAttackSequence target, string undoName)
        {
            if (string.IsNullOrEmpty(_attackSequenceClipboardJson))
            {
                Debug.LogWarning("[WeaponDataSO] No copied attack sequence to paste.");
                return;
            }

            Undo.RecordObject(this, undoName);
            var pasted = new WeaponAttackSequence();
            EditorJsonUtility.FromJsonOverwrite(_attackSequenceClipboardJson, pasted);
            target = pasted;
            EditorUtility.SetDirty(this);
        }

        [Button]
        private void SetFeelType(CombatFeelSequenceType value)
        {
            SetFeelTypeByAttack(attackA, value);
            SetFeelTypeByAttack(attackB, value);
            SetFeelTypeByAttack(attackC, value);
            SetFeelTypeByAttack(attackChest, value);
            SetFeelTypeByAttack(attackTrap, value);

            UnityEditor.EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }

        private void SetFeelTypeByAttack(WeaponAttackSequence attackSequence, CombatFeelSequenceType value)
        {
            foreach (var step in attackSequence.steps)
            {
                if (step == null) continue;
                foreach (var hitEvent in step.hitEvents)
                {
                    hitEvent.feelType = value;
                }
            }

            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

        public string GetSkinNameOrDefault()
        {
            return string.IsNullOrWhiteSpace(skinName)
                ? GetDefaultSkinName(weaponType)
                : skinName;
        }

        public static string GetDefaultSkinName(WeaponType weaponsType)
        {
            return weaponsType switch
            {
                WeaponType.Bow => "weapon/bow_1",
                WeaponType.Sword => "weapon/sword_1",
                WeaponType.Sword_God => "weapon/sword_god",
                _ => "weapon/unarmed"
            };
        }
    }

    [System.Serializable]
    public class WeaponAttackSequence
    {
        [ListDrawerSettings(ListElementLabelName = nameof(WeaponAttackStep.animationName))]
        public List<WeaponAttackStep> steps = new();

        [Tooltip("Để trống = dùng flyArrowPrefab mặc định của WeaponDataSO. Set riêng nếu đòn này cần hình dáng mũi tên khác.")]
        public ArrowProjectile flyArrowPrefabOverride;

        [Header("Hero — Idle sau đòn")]
        [Tooltip("Có giá trị: sau đòn này idle dùng anim này tới lần di chuyển kế tiếp (vd. đứng không có mây).")]
        public string idleAfterAttack;
        [Tooltip("Anim chạy 1 lần khi bắt đầu di chuyển lại sau idleAfterAttack (vd. nhảy lên mây). Trống = vào thẳng anim move.")]
        public string moveResumeAnimation;

        public bool HasSteps => steps != null && steps.Count > 0;
    }

    [System.Serializable]
    public class WeaponAttackStep
    {
        [Tooltip("Tên animation Spine sẽ chạy ở step này.")]
        public string animationName;

        [Tooltip("Cac moc goi hurt/feedback cho target, tinh tu luc animation step bat dau.")]
        public List<AttackHitEvent> hitEvents = new();

        [Tooltip("Các VFX bật theo delay tính từ lúc animation step bắt đầu.")]
        public List<WeaponAttackVFXEvent> vfxEvents = new();
        
        [Tooltip("VFX spawn tại 1 vị trí world cố định (node/target hiện tại), không phụ thuộc offset theo player như vfxEvents thường.")]
        public List<WeaponAttackWorldVFXEvent> worldTargetVfxEvents = new();
        
        [Tooltip("Các âm thanh phát theo delay tính từ lúc animation step bắt đầu.")]
        public List<WeaponAttackAudioEvent> audioEvents = new();
        
        [Tooltip("Optional: di chuyển model local trong step này. Dùng cho attack đặc biệt, root Player không di chuyển.")]
        public WeaponAttackMotion motion = new();

        [Tooltip("Optional: sinh phân thân đánh cùng khi step bắt đầu. Hit của phân thân được cộng vào số nhát của đòn.")]
        public CloneAttackConfigSO cloneAttack;

        [Tooltip("Dismount = xuống vật cưỡi (mountPrefab) sau mountDelay; lên lại ở lần di chuyển kế tiếp.")]
        public WeaponStepMount mount = WeaponStepMount.Keep;
        [ShowIf(nameof(IsDismount)), Min(0f)] public float mountDelay;

        private bool IsDismount => mount == WeaponStepMount.Dismount;

        [Header("Bow — Cách ra đòn")]
        [Tooltip("Arrow = cung thường: bắn ở event Spine arrow_release, hit lúc tên tới.\n" +
                 "CastProjectile = bắn sau releaseDelay (anim không cần event), hit lúc đạn tới.\n" +
                 "WorldTarget = không bắn đạn: hit theo hitEvents.delay, hình ảnh do worldTargetVfxEvents.")]
        public BowStepDelivery delivery = BowStepDelivery.Arrow;

        [ShowIf(nameof(delivery), BowStepDelivery.CastProjectile), Min(0f)]
        [Tooltip("Giây tính từ lúc anim step bắt đầu. Đạn bay từ arrowLaunchPoint của hero.")]
        public float releaseDelay = 0.4f;

        [Header("Bow — Step Override")]
        [Tooltip("Tắt IK aim cho step này (VD: mưa tên). Tắt = mũi tên bay theo góc thả như cũ, không bay thẳng tới target.")]
        public bool disableAim;

        [ShowIf(nameof(disableAim))]
        [FormerlySerializedAs("fixedMaxUpAim")]
        [Tooltip("Vẫn bật IK nhưng ngắm cố định theo fixedAimAngle, không theo target. " +
                 "Mũi tên vẫn bay theo góc thả như disableAim. Dùng cho mưa tên.")]
        public bool fixedAim;

        [ShowIf(nameof(ShowFixedAimAngle))]
        [Range(-89f, 89f)]
        [Tooltip("Góc hướng mũi tên so với phương ngang (độ). Dương = ngẩng lên. Xem gizmo góc trên SpineAimController.")]
        public float fixedAimAngle = 55f;

        private bool ShowFixedAimAngle => disableAim && fixedAim;

        [Tooltip("Để trống = dùng flyArrowPrefab của sequence/weapon.")]
        public ArrowProjectile flyArrowPrefabOverride;
        

        [LabelText("Override Arrow Transform")]
        public bool overrideArrowTransform;

        [ShowIf(nameof(overrideArrowTransform))]
        public ArrowIconTranform idleArrowTransformOverride;
        [ShowIf(nameof(overrideArrowTransform))]
        public ArrowIconTranform flyArrowTransformOverride;

        [Header("Bow — Final Shot")]
        [Tooltip("arrow_release cuối của anim bắn mũi riêng (finalShotHit). Hit = mỗi mũi trúng, đếm theo số arrow_release trong anim.")]
        public bool hasFinalShot;

        [ShowIf(nameof(hasFinalShot))]
        public AttackHitEvent finalShotHit = new();

        [ShowIf(nameof(hasFinalShot))]
        [Tooltip("Để trống = dùng mũi tên của step.")]
        public ArrowProjectile finalShotArrowPrefab;

        [Tooltip("Bật mỗi lần arrow_release (trừ mũi cuối nếu có Final Shot). delay tính từ lúc thả.")]
        public List<WeaponAttackVFXEvent> releaseVfxEvents = new();

        [ShowIf(nameof(hasFinalShot))]
        public List<WeaponAttackVFXEvent> finalReleaseVfxEvents = new();

        public bool HasFinalShot => hasFinalShot && finalShotHit != null && finalShotHit.playTargetHurt;

        public float fallbackDuration = 0.4f;
    }

    [System.Serializable]
    public class WeaponAttackMotion
    {
        public bool enabled;

        [HideIf(nameof(Hide))]
        public WeaponAttackMotionMode mode = WeaponAttackMotionMode.Tween;

        [HideIf(nameof(Hide))]
        [Tooltip("Delay tính từ lúc animation step bắt đầu.")]
        public float delay;

        [HideIf(nameof(HideLocalPosFields))]
        [Tooltip("Đích localPosition của model, tính từ vị trí model lúc bắt đầu attack.")]
        public Vector3 localPosition;

        [HideIf(nameof(HideTweenFields))]
        public float duration = 0.1f;

        [HideIf(nameof(HideTweenFields))]
        public Ease ease = Ease.OutQuad;

        [HideIf(nameof(HideCloserBy))]
        [Tooltip("ToTarget: dừng ở chỗ đứng cận chiến (stopOffset của node) rồi áp sát thêm đoạn này (world unit). Thời gian lao = duration, cố định.")]
        [Min(0f)] public float closerBy;

        [HideIf(nameof(HideTweenFields))]
        [Tooltip("Độ cao vòng cung (world unit). 0 = đi thẳng.")]
        [Min(0f)] public float arcHeight;

        [HideIf(nameof(HideTeleportFields))]
        [Tooltip("Thời gian ẩn model trước khi set thẳng tới localPosition.")]
        public float hiddenDuration = 0.1f;

        [HideIf(nameof(HideTeleportFields))]
        [Tooltip("Mờ dần (alpha) thay vì tắt renderer. Đòn kết thúc khi model còn ẩn → model hiện dần lại ở vị trí gốc sau khi về idle.")]
        public bool fade;

        [HideIf(nameof(HideFadeFields))]
        [Min(0f)] public float fadeDuration = 0.12f;

        [HideIf(nameof(HideStopFields))]
        [Tooltip("Thời gian dừng anim")]
        public float stopDuration = 0.1f;
        
        [HideIf(nameof(Hide))]
        [Tooltip("Bật nếu motion phải chạy xong trước khi animationName của step này bắt đầu.")]
        public bool waitBeforeAnimation;

        [HideIf(nameof(Hide))]
        [Tooltip("Bật nếu step phải chờ tween xong rồi mới chuyển step tiếp theo.")]
        public bool waitForComplete;

        [HideIf(nameof(Hide))]
        [Tooltip("VFX chay theo timeline cua motion/teleport, khong doi animation step bat dau.")]
        public List<WeaponAttackVFXEvent> vfxEvents = new();

        private bool Hide => !enabled;
        private bool HideTweenFields => Hide || mode is not (WeaponAttackMotionMode.Tween
            or WeaponAttackMotionMode.ToTarget or WeaponAttackMotionMode.ReturnToOrigin);
        private bool HideCloserBy => Hide || mode != WeaponAttackMotionMode.ToTarget;
        private bool HideTeleportFields => Hide || mode != WeaponAttackMotionMode.Teleport;
        private bool HideFadeFields => HideTeleportFields || !fade;
        private bool HideStopFields => Hide || mode != WeaponAttackMotionMode.Stop;
        private bool HideLocalPosFields => Hide || mode is WeaponAttackMotionMode.Stop
            or WeaponAttackMotionMode.ToTarget or WeaponAttackMotionMode.ReturnToOrigin;
    }

    public enum AttackVariant
    {
        A,
        B,
        C,
        Chest,
        Trap
    }
    
    public enum BowLaunchOrigin
    {
        HeroDefault,
        LaunchPoint,
        NockedArrow
    }

    public enum BowStepDelivery
    {
        Arrow,
        CastProjectile,
        WorldTarget
    }

    public enum BowShotMode
    {
        Single,
        GroupPerEnemy,
        ConvergingVolley
    }
    
    public enum WeaponAttackMotionMode
    {
        Tween,
        Teleport,
        Stop,
        ToTarget,
        ReturnToOrigin
    }

    public enum WeaponStepMount
    {
        Keep,
        Dismount
    }

    [System.Serializable]
    public class AttackHitEvent
    {
        public const float DefaultDelay = 0.4f;

        public AttackHitEvent Copy() => (AttackHitEvent)MemberwiseClone();
        
        [Tooltip("Delay tinh tu luc animation/step bat dau.")]
        public float delay = DefaultDelay;

        [Tooltip("Bat neu hit nay lam target chay hurt reaction.")]
        public bool playTargetHurt = true;

        [Header("Feel")]
        [Tooltip("Combo = tự động lấy preset theo thứ tự hit (Hit1/Hit2/Hit3.../Finisher). Type khác = lấy preset riêng theo type, không phụ thuộc thứ tự.")]
        public CombatFeelSequenceType feelType = CombatFeelSequenceType.Combo;

        [Tooltip("Chỉ có tác dụng ở hit gây damage CUỐI của đòn player (killing hit). Bỏ trống = dùng finisherPreset.deathLaunch. Không dùng cho EnemyDataSO.")]
        public bool overrideDeathLaunch;

        [ShowIf(nameof(overrideDeathLaunch))]
        public DeathLaunchSettings deathLaunch = new();

        [Header("Bow — Shot Mode")]
        public BowShotMode shotMode = BowShotMode.Single;

        [ShowIf(nameof(IsConvergingVolley))]
        [Min(1)]
        [Tooltip("Số mũi tên bắn cùng lúc vào 1 điểm hội tụ.")]
        public int multiShotCount = 3;

        [ShowIf(nameof(IsConvergingVolley))]
        [Range(0f, 0.9f)]
        [Tooltip("Độ lệch tốc độ giữa các mũi tên trong loạt hội tụ. 0 = mọi mũi cùng tốc độ. Mũi CUỐI luôn bay đúng tốc độ gốc (chậm nhất, tới sau cùng, tất định).")]
        public float multiShotDurationSpread = 0.3f;

        [ShowIf(nameof(IsMultiShot))]
        [Min(0f)]
        [Tooltip("Khoảng lệch ngang (world units) giữa các mũi tên trong 1 loạt, tính vuông góc với hướng bắn ban đầu. Dùng để tránh mũi tên chồng khít lên nhau khi bay thẳng cùng 1 hướng (ignoreTargetHeightOnStraightFlight).")]
        public float multiShotLateralSpacing = 0.35f;

        [Tooltip("Override hit sfx, nếu null dùng mặc định")]
        public AudioClip hitSfxOverride;

        [Tooltip("Hit Vfx")]
        public GameObject hitVfxPrefab;

        [Tooltip("VFX mặt đất: spawn ở chân quái, ngoài world (không bám quái), sau groundHitVfxDelay. Cỡ theo scaleHitVfxByTargetHeight như hitVfxPrefab.")]
        [FormerlySerializedAs("killHitVfxPrefab")]
        public GameObject groundHitVfxPrefab;

        [ShowIf(nameof(HasGroundHitVfx))]
        [Tooltip("Bật = chỉ khi hit này là hit kết liễu (hit gây damage cuối của đòn). Tắt = mọi lần trúng.")]
        public bool groundHitVfxKillOnly = true;

        [ShowIf(nameof(HasGroundHitVfx))]
        [Min(0f)]
        [FormerlySerializedAs("killHitVfxDelay")]
        public float groundHitVfxDelay = 0.12f;

        [ShowIf(nameof(HasGroundHitVfx))]
        [Min(0.1f)]
        [Tooltip("Trả VFX mặt đất về pool sau ngần này giây.")]
        [FormerlySerializedAs("killHitVfxLifetime")]
        public float groundHitVfxLifetime = 1.5f;

        private bool HasGroundHitVfx => groundHitVfxPrefab != null;

        public bool ShouldPlayGroundHitVfx(bool isDamagingHit, bool isKillingHit) =>
            groundHitVfxPrefab != null && isDamagingHit && (isKillingHit || !groundHitVfxKillOnly);

        [Tooltip("Hit VFX to/nhỏ theo chiều cao hiển thị của quái (GetDisplayHeight / hitVfxReferenceHeight, kẹp trong hitVfxScaleRange). Tắt = như cũ.")]
        public bool scaleHitVfxByTargetHeight;

        [ShowIf(nameof(scaleHitVfxByTargetHeight))]
        [Min(0.1f)]
        public float hitVfxReferenceHeight = 6f;

        [ShowIf(nameof(scaleHitVfxByTargetHeight))]
        public Vector2 hitVfxScaleRange = new(0.8f, 2.5f);

        /// <summary>0 = giữ scale prefab (không scale theo quái).</summary>
        public float GetHitVfxWorldScale(float targetDisplayHeight)
        {
            if (!scaleHitVfxByTargetHeight) return 0f;
            return Mathf.Clamp(targetDisplayHeight / Mathf.Max(0.1f, hitVfxReferenceHeight), hitVfxScaleRange.x, hitVfxScaleRange.y);
        }

        public static DeathLaunchSettings ResolveDeathLaunch(AttackHitEvent hitEvent, CombatFeelPreset preset)
        {
            if (hitEvent != null && hitEvent.overrideDeathLaunch)
                return hitEvent.deathLaunch;

            return preset?.deathLaunch;
        }

        private bool IsConvergingVolley => shotMode == BowShotMode.ConvergingVolley;
        private bool IsMultiShot => shotMode == BowShotMode.GroupPerEnemy || shotMode == BowShotMode.ConvergingVolley;
    }

    [System.Serializable]
    public class WeaponAttackVFXEvent
    {
        public GameObject vfxPrefab;
        public Vector3 offset;
        public float delay;
        public Vector3 localRotation;
        public Vector3 localScale = Vector3.one;

        [Tooltip("Gắn VFX vào bowVfxAnchor (BoneFollower bám bone Spine) thay vì vfxSlot — VFX bám theo tay/cung khi IK aim. " +
                 "offset tính theo anchor. Anchor chưa gán = dùng vfxSlot.")]
        public bool attachToBowAnchor;

        [Tooltip("Tắt VFX khi animation step hiện tại kết thúc. Hữu ích cho Trail/Beam/Loop VFX.")]
        public bool disableOnStepEnd;

        [Tooltip("0 = không tự tắt. > 0 thì VFX tự tắt sau số giây này, tính từ lúc được bật.")]
        public float autoDisableAfter;

        [Tooltip("Dùng thời gian tự tắt làm lifetime của particle flipbook trên prefab gốc.")]
        public bool fitParticleLifetimeToEvent;

        public void PrepareParticlePlayback(GameObject instance)
        {
            if (!fitParticleLifetimeToEvent || autoDisableAfter <= 0f ||
                !instance.TryGetComponent<ParticleSystem>(out var particles))
                return;

            var main = particles.main;
            main.startLifetime = autoDisableAfter;
        }
    }
    
    [System.Serializable]
    public class WeaponAttackWorldVFXEvent
    {
        public GameObject vfxPrefab;

        [Min(0f)]
        [Tooltip("Delay tính từ lúc animation step bắt đầu.")]
        public float delay;

        [Tooltip("Cộng thêm vào vị trí world anchor (node/target), dùng để chỉnh cao/thấp nếu cần.")]
        public Vector3 worldOffset;
        public Vector3 localRotation;
        public Vector3 localScale = Vector3.one;

        [Tooltip("0 = không tự huỷ — VFX tự lo vòng đời của chính nó (Stop Action trên Particle System, v.v.).")]
        public float autoDestroyAfter;

        [Tooltip("Spawn tại chân hero rồi bay tới anchor trong travelDuration. Hit delay phải chỉnh tay = delay + travelDuration.")]
        public bool travelFromCaster;

        [ShowIf(nameof(travelFromCaster)), Min(0.01f)]
        public float travelDuration = 0.4f;

        [ShowIf(nameof(travelFromCaster)), Tooltip("Bay ra từ BowVfxAnchor của hero (bone follower, vd. cuốn sách) thay vì chân hero + worldOffset.")]
        public bool travelFromBowAnchor;

        [ShowIf(nameof(travelFromCaster)), Tooltip("Xoay VFX cho trục +X hướng theo đường bay.")]
        public bool alignToTravel;
    }
    
    [System.Serializable]
    public class WeaponAttackAudioEvent
    {
        public AudioClip clip;

        [Min(0f)]
        [Tooltip("Delay tính từ lúc animation step bắt đầu.")]
        public float delay;
    }

    [System.Serializable]
    public class ArrowIconTranform
    {
        public Vector3 localPosition;
        public Vector3 localRotation;
        public Vector3 localScale = Vector3.one;
    }
}
