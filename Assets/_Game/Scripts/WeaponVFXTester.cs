using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Player;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
using UnityEngine;
using Event = Spine.Event;

public class WeaponVFXTester : MonoBehaviour
{
    [Header("References")] [SerializeField]
    private SkeletonAnimation skeletonAnimation;

    [SerializeField] private PlayerAppearanceController appearanceController;
    [SerializeField] private Transform vfxSlot;

    [Header("Attack Motion Preview")] [SerializeField]
    private Transform modelMotionRoot;

    [SerializeField] private bool previewStepMotion = true;

    [Header("Weapon Data")] [SerializeField]
    private WeaponDataSO weaponData;

    [Header("Skin Preview")] [SerializeField]
    private bool useSkinNameOverride;

    [SerializeField] private WeaponTier previewWeaponTier = WeaponTier.Tier1;
    [SerializeField] private string skinNameOverride = "weapon/sword_1";

    [Header("Sequence Source")] [SerializeField]
    private AttackSequenceSource sequenceSource = AttackSequenceSource.WeaponData;

    [SerializeField, ShowIf(nameof(IsManualSource))]
    private WeaponAttackSequence manualAttackA = new();

    [SerializeField, ShowIf(nameof(IsManualSource))]
    private WeaponAttackSequence manualAttackB = new();

    [SerializeField] private GameObject arrowIdle;
    [SerializeField] private ArrowProjectile arrowFly;

    [Header("Hit Reaction Preview")] [SerializeField]
    private bool previewHitReaction = true;

    [SerializeField] private SkeletonAnimation targetSkeletonAnimation;
    [SerializeField] private string targetIdleAnim = "idle";
    [SerializeField] private string targetHurtAnim = "hurt";
    [SerializeField] private Color hitFlashColor = new(1f, 0.15f, 0.1f, 1f);
    [SerializeField, Min(0f)] private float hitFlashDuration = 0.1f;

    private const string AnimIdle = "idle";
    private const string AnimHurt = "hurt";
    private const string AnimDie = "die";
    private readonly Dictionary<WeaponAttackVFXEvent, GameObject> _vfxInstances = new();
    private readonly HashSet<WeaponAttackVFXEvent> _endedStepVfxEvents = new();
    private Coroutine _playRoutine;
    private Tween _activeMotionTween;
    private Vector3 _defaultMotionLocalPosition;
    private bool _hasDefaultMotionLocalPosition;
    private Transform _cachedDefaultMotionRoot;
    private Renderer[] _hiddenMotionRenderers;
    private bool[] _hiddenMotionRendererStates;
    private TrackEntry _pausedMotionTrack;
    private float _pausedMotionTrackTimeScale = 1f;
    private int _targetReactionVersion;
    private int _targetFlashVersion;
    private bool _hasTargetFlashRestoreColor;
    private Color _targetFlashRestoreColor;

    private bool IsManualSource => sequenceSource == AttackSequenceSource.Manual;
    private Transform VfxParent => vfxSlot != null ? vfxSlot : transform;

    private void Awake()
    {
        CacheDefaultMotionLocalPosition();
    }

    [Button("Apply Weapon Skin"), GUIColor(0.4f, 0.6f, 1f)]
    private void ApplyWeaponSkin()
    {
        if (appearanceController == null)
        {
            Debug.LogWarning("[WeaponVFXTester] appearanceController is null.");
            return;
        }

        var previewData = GetPreviewWeaponData();
        if (previewData == null)
        {
            Debug.LogWarning("[WeaponVFXTester] No weaponData or skin override. Skin will not be changed.");
            return;
        }

        appearanceController.SetWeapon(previewData);
        Debug.Log($"[WeaponVFXTester] Applied weapon skin: {previewData.skinName}, type: {previewData.weaponType}");
    }

    [Button("Play Attack A"), GUIColor(0.4f, 0.8f, 0.4f)]
    private void PlayAttackA()
    {
        PlayAttack(isAttackA: true);
    }

    [Button("Play Attack B"), GUIColor(0.4f, 0.8f, 0.4f)]
    private void PlayAttackB()
    {
        PlayAttack(isAttackA: false);
    }

    [Button("Stop / Reset Idle"), GUIColor(1f, 0.6f, 0.3f)]
    private void StopAndResetIdle()
    {
        StopCurrentRoutine();
        HideAllVFX();
        ResetAttackMotion(GetDefaultMotionLocalPosition());
        ResetTargetReaction();

        if (skeletonAnimation != null)
            skeletonAnimation.AnimationState.SetAnimation(0, AnimIdle, loop: true);
    }

    [Button("Play Hurt")]
    private void SetHurtAnim()
    {
        StopCurrentRoutine();
        HideAllVFX();
        ResetAttackMotion(GetDefaultMotionLocalPosition());
        ResetTargetReaction();
        
        if (skeletonAnimation != null)
            skeletonAnimation.AnimationState.SetAnimation(0, AnimHurt, loop: false);
    }
    
    [Button("Play Die")]
    private void SetDieAnim()
    {
        StopCurrentRoutine();
        HideAllVFX();
        ResetAttackMotion(GetDefaultMotionLocalPosition());
        ResetTargetReaction();
        
        if (skeletonAnimation != null)
            skeletonAnimation.AnimationState.SetAnimation(0, AnimDie, loop: false);
    }

    [Button("Hide All VFX")]
    private void HideAllVFX()
    {
        foreach (var pair in _vfxInstances)
        {
            if (pair.Value != null)
                DisableVFXInstance(pair.Value);
        }
    }

    [Button("Log Attack Sequence")]
    private void LogAttackSequence()
    {
        LogSequence("Attack A", GetSteps(isAttackA: true));
        LogSequence("Attack B", GetSteps(isAttackA: false));
    }

    private void PlayAttack(bool isAttackA)
    {
        if (skeletonAnimation == null)
        {
            Debug.LogWarning("[WeaponVFXTester] skeletonAnimation is null.");
            return;
        }

        StopCurrentRoutine();
        DestroySpawnedVFX();
        ApplyWeaponSkin();

        var steps = GetSteps(isAttackA);
        SpawnSequenceVFX(steps);

        _playRoutine = StartCoroutine(PlayAttackRoutine(isAttackA, steps));
    }

    private IEnumerator PlayAttackRoutine(bool isAttackA, List<WeaponAttackStep> steps)
    {
        Debug.Log(
            $"[WeaponVFXTester] Play {(isAttackA ? "Attack A" : "Attack B")} from {sequenceSource} - {steps.Count} step(s).");
        var originLocalPosition = GetCurrentMotionLocalPosition();

        for (int stepIndex = 0; stepIndex < steps.Count; stepIndex++)
        {
            var step = steps[stepIndex];
            if (step == null) continue;

            var hasMotion = previewStepMotion && step.motion != null && step.motion.enabled;
            var waitBeforeAnimation = hasMotion && step.motion.waitBeforeAnimation;
            Coroutine motionRoutine = null;

            if (waitBeforeAnimation)
            {
                TriggerMotionVFX(step);
                PauseCurrentAnimationForMotion();
                yield return PlayStepMotion(step, originLocalPosition);
                RestorePausedMotionAnimation();
            }
            else if (hasMotion)
            {
                TriggerMotionVFX(step);
                motionRoutine = StartCoroutine(PlayStepMotion(step, originLocalPosition));
            }

            TriggerStepVFX(step);
            TriggerStepHitEvents(step);
            yield return PlayAnimationStep(step);
            DisableStepEndVFX(step);

            if (!waitBeforeAnimation && hasMotion && step.motion.waitForComplete && motionRoutine != null)
                yield return motionRoutine;
        }

        skeletonAnimation.AnimationState.AddAnimation(0, AnimIdle, loop: true, delay: 0f);
        ResetAttackMotion(originLocalPosition);
        _playRoutine = null;
    }

    private IEnumerator PlayStepMotion(WeaponAttackStep step, Vector3 originLocalPosition)
    {
        var motion = step.motion;
        if (motion == null || !motion.enabled) yield break;

        var motionRoot = GetModelMotionRoot();
        if (motionRoot == null) yield break;

        if (motion.delay > 0f)
            yield return new WaitForSeconds(motion.delay);

        _activeMotionTween?.Kill();
        var targetPosition = originLocalPosition + motion.localPosition;

        if (motion.mode == WeaponAttackMotionMode.Teleport)
        {
            yield return PlayTeleportMotion(motionRoot, targetPosition, motion.hiddenDuration);
            yield break;
        }

        if (motion.duration <= 0f)
        {
            motionRoot.localPosition = targetPosition;
            yield break;
        }

        _activeMotionTween = motionRoot
            .DOLocalMove(targetPosition, motion.duration)
            .SetEase(motion.ease);

        yield return _activeMotionTween.WaitForCompletion();
    }

    private IEnumerator PlayTeleportMotion(Transform motionRoot, Vector3 targetPosition, float hiddenDuration)
    {
        if (motionRoot == null)
            yield break;

        HideMotionRenderers(motionRoot);

        if (hiddenDuration > 0f)
            yield return new WaitForSeconds(hiddenDuration);

        motionRoot.localPosition = targetPosition;
        RestoreMotionRenderers();
    }

    private IEnumerator PlayAnimationStep(WeaponAttackStep step)
    {
        var animName = step.animationName;
        var fallbackDuration = Mathf.Max(0f, step.fallbackDuration);

        ShowIdleArrow(true);
        ShowFlyArrow(false);

        if (string.IsNullOrWhiteSpace(animName))
        {
            Debug.LogWarning("[WeaponVFXTester] Empty animationName. Waiting fallback duration.");
            yield return new WaitForSeconds(fallbackDuration);
            yield break;
        }

        var anim = skeletonAnimation.Skeleton?.Data?.FindAnimation(animName);
        if (anim == null)
        {
            Debug.LogWarning($"[WeaponVFXTester] Animation not found: {animName}. Waiting fallback duration.");
            yield return new WaitForSeconds(fallbackDuration);
            yield break;
        }

        void OnSpineEvent(TrackEntry trackEntry, Spine.Event e)
        {
            if (e.Data.Name != "arrow_release") return;
            ShowIdleArrow(false);

            if (arrowFly == null || arrowIdle == null) return;

            arrowFly.transform.position = arrowIdle.transform.position;
            arrowFly.transform.rotation = arrowIdle.transform.rotation;
            arrowFly.FlyToAsync(transform.position + new Vector3(-4.5f, 3f, 0f), this.GetCancellationTokenOnDestroy())
                .Forget();
        }

        bool completed = false;
        TrackEntry trackEntry = skeletonAnimation.AnimationState.SetAnimation(0, animName, loop: false);
        trackEntry.Event += OnSpineEvent;
        trackEntry.Complete += _ => completed = true;
        trackEntry.Interrupt += _ => completed = true;

        Debug.Log($"[WeaponVFXTester] Step anim: {animName}");

        while (!completed)
            yield return null;
    }

    private void ShowIdleArrow(bool show)
    {
        if (arrowIdle != null)
        {
            arrowIdle.SetActive(show);
        }
    }

    private void ShowFlyArrow(bool show)
    {
        if (arrowFly != null)
        {
            arrowFly.gameObject.SetActive(show);
        }
    }

    private void SpawnSequenceVFX(List<WeaponAttackStep> steps)
    {
        if (steps == null) return;

        foreach (var step in steps)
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
            if (evt?.vfxPrefab == null || _vfxInstances.ContainsKey(evt)) continue;

            var go = Instantiate(evt.vfxPrefab, VfxParent);
            go.transform.localPosition = evt.offset;
            go.transform.localRotation = Quaternion.Euler(evt.localRotation);
            go.transform.localScale = evt.localScale;
            go.SetActive(false);
            _vfxInstances.Add(evt, go);
        }
    }

    private void TriggerStepVFX(WeaponAttackStep step)
    {
        TriggerVFXEvents(step?.vfxEvents);
    }

    private void TriggerMotionVFX(WeaponAttackStep step)
    {
        TriggerVFXEvents(step?.motion?.vfxEvents);
    }

    private void TriggerVFXEvents(IReadOnlyList<WeaponAttackVFXEvent> events)
    {
        if (events == null) return;

        foreach (var evt in events)
        {
            if (evt != null)
                _endedStepVfxEvents.Remove(evt);

            StartCoroutine(PlayVFXEvent(evt));
        }
    }

    private IEnumerator PlayVFXEvent(WeaponAttackVFXEvent evt)
    {
        if (evt == null || !_vfxInstances.TryGetValue(evt, out var instance) || instance == null)
            yield break;

        DisableVFXInstance(instance);
        instance.transform.localPosition = evt.offset;
        instance.transform.localRotation = Quaternion.Euler(evt.localRotation);
        instance.transform.localScale = evt.localScale;

        if (evt.delay > 0f)
            yield return new WaitForSeconds(evt.delay);

        if (evt.disableOnStepEnd && _endedStepVfxEvents.Contains(evt))
            yield break;

        instance.SetActive(true);

        if (evt.autoDisableAfter > 0f)
        {
            yield return new WaitForSeconds(evt.autoDisableAfter);
            DisableVFXInstance(instance);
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

        if (_vfxInstances.TryGetValue(evt, out var instance) && instance != null)
            DisableVFXInstance(instance);
    }

    private void TriggerStepHitEvents(WeaponAttackStep step)
    {
        if (!previewHitReaction)
            return;

        if (step?.hitEvents != null && step.hitEvents.Count > 0)
        {
            foreach (var hitEvent in step.hitEvents)
                StartCoroutine(PlayHitEvent(hitEvent));

            return;
        }
    }

    private IEnumerator PlayHitEvent(AttackHitEvent hitEvent)
    {
        hitEvent ??= new AttackHitEvent();

        var delay = Mathf.Max(0f, hitEvent.delay);
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        Debug.Log(
            $"[WeaponVFXTester] Hit event: delay={delay:F2}, hurt={hitEvent.playTargetHurt}, shake={hitEvent.shakeCamera}, force={hitEvent.shakeForce:F2}");

        if (hitEvent.shakeCamera)
            GameManager.Instance?.PlayShake(hitEvent.shakeForce);

        if (hitEvent.playTargetHurt)
            PlayTargetReaction();
    }

    private void PlayTargetReaction()
    {
        if (targetSkeletonAnimation == null)
        {
            Debug.Log("[WeaponVFXTester] Hit reached, but targetSkeletonAnimation is null.");
            return;
        }

        var version = ++_targetReactionVersion;
        StartCoroutine(PlayTargetFlash(version));
        StartCoroutine(PlayTargetHurt(version));
    }

    private IEnumerator PlayTargetHurt(int version)
    {
        if (targetSkeletonAnimation?.AnimationState == null)
            yield break;

        if (string.IsNullOrWhiteSpace(targetHurtAnim) ||
            targetSkeletonAnimation.Skeleton?.Data?.FindAnimation(targetHurtAnim) == null)
        {
            Debug.LogWarning($"[WeaponVFXTester] Target hurt animation not found: {targetHurtAnim}");
            yield break;
        }

        var completed = false;
        var trackEntry = targetSkeletonAnimation.AnimationState.SetAnimation(0, targetHurtAnim, loop: false);
        trackEntry.Complete += _ => completed = true;
        trackEntry.Interrupt += _ => completed = true;

        while (!completed)
            yield return null;

        if (version == _targetReactionVersion)
            PlayTargetIdle();
    }

    private IEnumerator PlayTargetFlash(int version)
    {
        var skeleton = targetSkeletonAnimation?.Skeleton;
        if (skeleton == null)
            yield break;

        var flashVersion = ++_targetFlashVersion;
        if (!_hasTargetFlashRestoreColor)
        {
            _targetFlashRestoreColor = GetSkeletonColor(skeleton);
            _hasTargetFlashRestoreColor = true;
        }

        SetSkeletonColor(skeleton, hitFlashColor);

        if (hitFlashDuration > 0f)
            yield return new WaitForSeconds(hitFlashDuration);

        if (version == _targetReactionVersion &&
            flashVersion == _targetFlashVersion &&
            targetSkeletonAnimation?.Skeleton != null)
        {
            SetSkeletonColor(targetSkeletonAnimation.Skeleton, _targetFlashRestoreColor);
            _hasTargetFlashRestoreColor = false;
        }
    }

    private void PlayTargetIdle()
    {
        if (targetSkeletonAnimation == null || string.IsNullOrWhiteSpace(targetIdleAnim))
            return;

        targetSkeletonAnimation.AnimationState.SetAnimation(0, targetIdleAnim, loop: true);
    }

    private void ResetTargetReaction()
    {
        _targetReactionVersion++;
        _targetFlashVersion++;

        if (_hasTargetFlashRestoreColor && targetSkeletonAnimation?.Skeleton != null)
            SetSkeletonColor(targetSkeletonAnimation.Skeleton, _targetFlashRestoreColor);

        _hasTargetFlashRestoreColor = false;
    }

    private static Color GetSkeletonColor(Skeleton skeleton)
        => new(skeleton.R, skeleton.G, skeleton.B, skeleton.A);

    private static void SetSkeletonColor(Skeleton skeleton, Color color)
    {
        skeleton.R = color.r;
        skeleton.G = color.g;
        skeleton.B = color.b;
        skeleton.A = color.a;
    }

    private static void DisableVFXInstance(GameObject instance)
    {
        if (instance == null) return;

        var trails = instance.GetComponentsInChildren<TrailRenderer>(true);
        foreach (var trail in trails)
            trail.Clear();

        instance.SetActive(false);
    }

    private List<WeaponAttackStep> GetSteps(bool isAttackA)
    {
        var sequence = GetSequence(isAttackA);
        if (sequence != null && sequence.HasSteps)
            return sequence.steps;

        return null;
    }

    private WeaponAttackSequence GetSequence(bool isAttackA)
    {
        if (sequenceSource == AttackSequenceSource.Manual)
            return isAttackA ? manualAttackA : manualAttackB;

        return weaponData?.GetAttackSequence(isAttackA);
    }

    private WeaponDataSO GetPreviewWeaponData()
    {
        if (!useSkinNameOverride && weaponData != null && !string.IsNullOrWhiteSpace(weaponData.skinName))
            return weaponData;

        var skinName = GetEffectiveSkinName();
        if (string.IsNullOrWhiteSpace(skinName))
            return weaponData;

        var tempData = ScriptableObject.CreateInstance<WeaponDataSO>();
        tempData.weaponType = GetEffectiveWeaponType();
        tempData.tier = previewWeaponTier;
        tempData.skinName = skinName;
        return tempData;
    }

    private string GetEffectiveSkinName()
    {
        if (!useSkinNameOverride && weaponData != null && !string.IsNullOrWhiteSpace(weaponData.skinName))
            return weaponData.skinName;

        return skinNameOverride;
    }

    private WeaponType GetEffectiveWeaponType()
    {
        var skinName = GetEffectiveSkinName();
        var inferredType = InferWeaponTypeFromSkinName(skinName);
        if (inferredType != WeaponType.Unarmed)
            return inferredType;

        return weaponData != null ? weaponData.weaponType : WeaponType.Unarmed;
    }

    private static WeaponType InferWeaponTypeFromSkinName(string skinName)
    {
        if (string.IsNullOrWhiteSpace(skinName))
            return WeaponType.Unarmed;

        var normalized = skinName.ToLowerInvariant();
        if (normalized.Contains("sword"))
            return WeaponType.Sword;

        if (normalized.Contains("bow"))
            return WeaponType.Bow;

        return WeaponType.Unarmed;
    }

    private static void LogSequence(string label, IReadOnlyList<WeaponAttackStep> steps)
    {
        if (steps == null)
        {
            Debug.Log($"[WeaponVFXTester] {label}: no steps.");
            return;
        }

        Debug.Log($"[WeaponVFXTester] {label}: {steps.Count} step(s).");
        for (int i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            var vfxCount = step?.vfxEvents?.Count ?? 0;
            var motionVfxCount = step?.motion?.vfxEvents?.Count ?? 0;
            var hitCount = step?.hitEvents?.Count ?? 0;
            var motion = step?.motion;
            var motionText = motion != null && motion.enabled
                ? $", motion={motion.localPosition}, mode={motion.mode}, delay={motion.delay:F2}, duration={motion.duration:F2}, hidden={motion.hiddenDuration:F2}, waitBeforeAnim={motion.waitBeforeAnimation}, wait={motion.waitForComplete}"
                : string.Empty;
            var vfxRuleCount = CountVFXDisableRules(step);
            var vfxRuleText = vfxRuleCount > 0 ? $", vfxDisableRules={vfxRuleCount}" : string.Empty;
            Debug.Log(
                $"[WeaponVFXTester]   Step {i}: anim={step?.animationName}, hit={hitCount}, vfx={vfxCount}, motionVfx={motionVfxCount}{motionText}{vfxRuleText}");
        }
    }

    private static int CountVFXDisableRules(WeaponAttackStep step)
    {
        var count = 0;
        count += CountVFXDisableRules(step?.vfxEvents);
        count += CountVFXDisableRules(step?.motion?.vfxEvents);

        return count;
    }

    private static int CountVFXDisableRules(IReadOnlyList<WeaponAttackVFXEvent> events)
    {
        if (events == null) return 0;

        var count = 0;
        foreach (var evt in events)
        {
            if (evt != null && (evt.disableOnStepEnd || evt.autoDisableAfter > 0f))
                count++;
        }

        return count;
    }

    private void StopCurrentRoutine()
    {
        if (_playRoutine != null)
        {
            StopCoroutine(_playRoutine);
            _playRoutine = null;
        }

        StopAllCoroutines();
        HideAllVFX();
        ResetAttackMotion(GetDefaultMotionLocalPosition());
        ResetTargetReaction();
    }

    private Transform GetModelMotionRoot()
    {
        if (modelMotionRoot != null) return modelMotionRoot;
        return skeletonAnimation != null ? skeletonAnimation.transform : null;
    }

    private void CacheDefaultMotionLocalPosition()
    {
        var motionRoot = GetModelMotionRoot();
        if (motionRoot == null) return;

        if (_hasDefaultMotionLocalPosition && _cachedDefaultMotionRoot == motionRoot)
            return;

        _defaultMotionLocalPosition = motionRoot.localPosition;
        _cachedDefaultMotionRoot = motionRoot;
        _hasDefaultMotionLocalPosition = true;
    }

    private Vector3 GetCurrentMotionLocalPosition()
    {
        CacheDefaultMotionLocalPosition();

        var motionRoot = GetModelMotionRoot();
        return motionRoot != null ? motionRoot.localPosition : Vector3.zero;
    }

    private Vector3 GetDefaultMotionLocalPosition()
    {
        CacheDefaultMotionLocalPosition();
        return _hasDefaultMotionLocalPosition ? _defaultMotionLocalPosition : Vector3.zero;
    }

    private void ResetAttackMotion(Vector3 localPosition)
    {
        _activeMotionTween?.Kill();
        _activeMotionTween = null;
        RestorePausedMotionAnimation();
        RestoreMotionRenderers();

        var motionRoot = GetModelMotionRoot();
        if (motionRoot != null)
            motionRoot.localPosition = localPosition;
    }

    private void PauseCurrentAnimationForMotion()
    {
        RestorePausedMotionAnimation();

        var animationState = skeletonAnimation != null ? skeletonAnimation.AnimationState : null;
        var currentTrack = animationState?.GetCurrent(0);
        if (currentTrack == null)
            return;

        _pausedMotionTrack = currentTrack;
        _pausedMotionTrackTimeScale = currentTrack.TimeScale;
        currentTrack.TimeScale = 0f;
    }

    private void RestorePausedMotionAnimation()
    {
        if (_pausedMotionTrack != null)
            _pausedMotionTrack.TimeScale = _pausedMotionTrackTimeScale;

        _pausedMotionTrack = null;
        _pausedMotionTrackTimeScale = 1f;
    }

    private void HideMotionRenderers(Transform motionRoot)
    {
        RestoreMotionRenderers();

        if (motionRoot == null)
            return;

        _hiddenMotionRenderers = new Renderer[1];
        _hiddenMotionRenderers[0] = motionRoot.GetComponent<Renderer>();
        _hiddenMotionRendererStates = new bool[_hiddenMotionRenderers.Length];

        for (var i = 0; i < _hiddenMotionRenderers.Length; i++)
        {
            var targetRenderer = _hiddenMotionRenderers[i];
            if (targetRenderer == null)
                continue;

            _hiddenMotionRendererStates[i] = targetRenderer.enabled;
            targetRenderer.enabled = false;
        }
    }

    private void RestoreMotionRenderers()
    {
        if (_hiddenMotionRenderers == null || _hiddenMotionRendererStates == null)
            return;

        var count = Mathf.Min(_hiddenMotionRenderers.Length, _hiddenMotionRendererStates.Length);
        for (var i = 0; i < count; i++)
        {
            if (_hiddenMotionRenderers[i] != null)
                _hiddenMotionRenderers[i].enabled = _hiddenMotionRendererStates[i];
        }

        _hiddenMotionRenderers = null;
        _hiddenMotionRendererStates = null;
    }

    private void DestroySpawnedVFX()
    {
        foreach (var pair in _vfxInstances)
        {
            if (pair.Value != null)
                Destroy(pair.Value);
        }

        _vfxInstances.Clear();
        _endedStepVfxEvents.Clear();
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
        ResetAttackMotion(GetDefaultMotionLocalPosition());
        ResetTargetReaction();
        DestroySpawnedVFX();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        ResetAttackMotion(GetDefaultMotionLocalPosition());
        ResetTargetReaction();
    }

    private enum AttackSequenceSource
    {
        WeaponData,
        Manual
    }
}
