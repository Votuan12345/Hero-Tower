using System.Collections;
using System.Collections.Generic;
using HeroTower.Entities;
using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
using UnityEngine;

public class EnemyAttackVFXTester : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SkeletonAnimation skeletonAnimation;

    [Header("Animation")]
    [SerializeField] private string idleAnim = "idle";
    [SerializeField] private string attackAnim = "fight";

    [Header("Attack Data")]
    [SerializeField] private EnemyDataSO enemyData;
    [SerializeField] private List<AttackHitEvent> manualHitEvents = new();

    [Header("Attack VFX")]
    [SerializeField] private GameObject attackVFX;
    [SerializeField] private Vector3 attackVFXOffset;
    [SerializeField] private float attackVFXDelay;

    [Header("VFX Slot")]
    [SerializeField] private Transform vfxSlot;

    [Header("Hit Reaction Preview")]
    [SerializeField] private bool previewHitReaction = true;
    [SerializeField] private SkeletonAnimation targetSkeletonAnimation;
    [SerializeField] private string targetIdleAnim = "idle";
    [SerializeField] private string targetHurtAnim = "hurt";
    [SerializeField] private Color hitFlashColor = new(1f, 0.15f, 0.1f, 1f);
    [SerializeField, Min(0f)] private float hitFlashDuration = 0.1f;
    
    private readonly List<Coroutine> _delayRoutines = new();
    private readonly Dictionary<EnemyAttackVFXConfig, GameObject> _vfxInstances = new();
    private int _targetReactionVersion;
    private int _targetFlashVersion;
    private bool _hasTargetFlashRestoreColor;
    private Color _targetFlashRestoreColor;

    [Button("Play Attack"), GUIColor(0.4f, 0.8f, 0.4f)]
    private void PlayAttack()
    {
        if (skeletonAnimation == null)
        {
            Debug.LogWarning("[EnemyAttackVFXTester] skeletonAnimation is null.");
            return;
        }
        
        if (!string.IsNullOrEmpty(attackAnim))
        {
            skeletonAnimation.AnimationState.SetAnimation(0, attackAnim, loop: false);

            if (!string.IsNullOrEmpty(idleAnim))
                skeletonAnimation.AnimationState.AddAnimation(0, idleAnim, loop: true, delay: 0f);
        }

        TriggerVFXs();
        TriggerHitEvents();
    }

    [Button("Reset Idle"), GUIColor(1f, 0.6f, 0.3f)]
    private void ResetIdle()
    {
        StopDelayRoutines();
        DisableVFXs();
        ResetTargetReaction();

        if (skeletonAnimation != null && !string.IsNullOrEmpty(idleAnim))
            skeletonAnimation.AnimationState.SetAnimation(0, idleAnim, loop: true);
    }

    private void TriggerVFXs()
    {
        StopDelayRoutines();
        DisableVFXs();

        if (enemyData?.attackVFXs != null && enemyData.attackVFXs.Count > 0)
        {
            foreach (var hit in enemyData.attackVFXs)
                TriggerVFX(hit);
            return;
        }

        TriggerVFX(attackVFX, attackVFXDelay);
    }

    private void TriggerVFX(EnemyAttackVFXConfig config)
    {
        var instance = GetVFXInstance(config, out var useOffset);
        if (instance == null || config == null) return;

        TriggerVFX(instance, config.delay, useOffset, config.offset);
    }

    private void TriggerVFX(GameObject vfxGO, float delay, bool useOffset = false, Vector3 offset = default)
    {
        if (vfxGO == null) return;

        var parent = vfxSlot != null ? vfxSlot : transform;
        vfxGO.transform.SetParent(parent, false);
        if (useOffset)
            vfxGO.transform.localPosition = offset;

        vfxGO.SetActive(false);

        if (delay <= 0f)
        {
            vfxGO.SetActive(true);
            return;
        }

        _delayRoutines.Add(StartCoroutine(DelayedActivate(vfxGO, delay, useOffset, offset)));
    }

    private IEnumerator DelayedActivate(GameObject vfxGO, float delay, bool useOffset, Vector3 offset)
    {
        yield return new WaitForSeconds(delay);
        _delayRoutines.RemoveAll(r => r == null);
        if (useOffset)
            vfxGO.transform.localPosition = offset;

        vfxGO.SetActive(false);
        vfxGO.SetActive(true);
    }

    private void TriggerHitEvents()
    {
        if (!previewHitReaction)
            return;

        var hitEvents = GetHitEvents();
        foreach (var hitEvent in hitEvents)
            _delayRoutines.Add(StartCoroutine(PlayHitEvent(hitEvent)));
    }

    private IReadOnlyList<AttackHitEvent> GetHitEvents()
    {
        if (enemyData?.attackHitEvents != null && enemyData.attackHitEvents.Count > 0)
            return enemyData.attackHitEvents;

        if (manualHitEvents != null && manualHitEvents.Count > 0)
            return manualHitEvents;

        return DefaultHitEvents;
    }

    private static readonly IReadOnlyList<AttackHitEvent> DefaultHitEvents =
        new[] { new AttackHitEvent() };

    private IEnumerator PlayHitEvent(AttackHitEvent hitEvent)
    {
        hitEvent ??= new AttackHitEvent();

        var delay = Mathf.Max(0f, hitEvent.delay);
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        Debug.Log($"[EnemyAttackVFXTester] Hit event: delay={delay:F2}, hurt={hitEvent.playTargetHurt}");

        if (hitEvent.playTargetHurt)
            PlayTargetReaction();
    }

    private void PlayTargetReaction()
    {
        if (targetSkeletonAnimation == null)
        {
            Debug.Log("[EnemyAttackVFXTester] Hit reached, but targetSkeletonAnimation is null.");
            return;
        }

        var version = ++_targetReactionVersion;
        _delayRoutines.Add(StartCoroutine(PlayTargetFlash(version)));
        _delayRoutines.Add(StartCoroutine(PlayTargetHurt(version)));
    }

    private IEnumerator PlayTargetHurt(int version)
    {
        if (targetSkeletonAnimation?.AnimationState == null)
            yield break;

        if (string.IsNullOrWhiteSpace(targetHurtAnim) ||
            targetSkeletonAnimation.Skeleton?.Data?.FindAnimation(targetHurtAnim) == null)
        {
            Debug.LogWarning($"[EnemyAttackVFXTester] Target hurt animation not found: {targetHurtAnim}");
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

    private void StopDelayRoutines()
    {
        foreach (var routine in _delayRoutines)
        {
            if (routine == null) continue;
            StopCoroutine(routine);
        }
        _delayRoutines.Clear();
    }

    private void DisableVFXs()
    {
        foreach (var pair in _vfxInstances)
        {
            if (pair.Value != null)
                pair.Value.SetActive(false);
        }

        if (attackVFX != null)
            attackVFX.SetActive(false);
    }

    private GameObject GetVFXInstance(EnemyAttackVFXConfig config, out bool useOffset)
    {
        useOffset = false;
        if (config == null) return null;

        if (config.vfxPrefab != null)
        {
            useOffset = true;
            if (_vfxInstances.TryGetValue(config, out var instance) && instance != null)
                return instance;

            var parent = vfxSlot != null ? vfxSlot : transform;
            instance = Instantiate(config.vfxPrefab, parent);
            instance.transform.localPosition = config.offset;
            instance.SetActive(false);
            _vfxInstances[config] = instance;
            return instance;
        }

        return null;
    }

    private void DestroySpawnedVFX()
    {
        foreach (var pair in _vfxInstances)
        {
            if (pair.Value != null)
            {
                if (Application.isPlaying)
                    Destroy(pair.Value);
                else
                    DestroyImmediate(pair.Value);
            }
        }

        _vfxInstances.Clear();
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

    private void OnDestroy()
    {
        StopDelayRoutines();
        ResetTargetReaction();
        DestroySpawnedVFX();
    }

    private void OnDisable()
    {
        StopDelayRoutines();
        ResetTargetReaction();
    }
}
