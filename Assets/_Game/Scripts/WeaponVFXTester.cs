using System;
using System.Collections;
using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Player;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
using UnityEngine;

public class WeaponVFXTester : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SkeletonAnimation skeletonAnimation;
    [SerializeField] private PlayerAppearanceController appearanceController;

    [Header("Weapon Data")]
    [SerializeField] private WeaponDataSO weaponData;

    [Header("Scene VFX Bindings")]
    [SerializeField] private List<SceneVFXBinding> attackAVfx = new();
    [SerializeField] private List<SceneVFXBinding> attackBVfx = new();

    private const string AnimIdle = "idle";
    private Coroutine _playRoutine;

    [Button("Apply Weapon Skin"), GUIColor(0.4f, 0.6f, 1f)]
    private void ApplyWeaponSkin()
    {
        if (appearanceController == null)
        {
            Debug.LogWarning("[WeaponVFXTester] appearanceController is null.");
            return;
        }

        if (weaponData == null)
        {
            Debug.LogWarning("[WeaponVFXTester] weaponData is null.");
            return;
        }

        appearanceController.SetWeapon(weaponData);
        Debug.Log($"[WeaponVFXTester] Applied weapon skin: {weaponData.skinName}");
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
        HideAllSceneVFX();

        if (skeletonAnimation != null)
            skeletonAnimation.AnimationState.SetAnimation(0, AnimIdle, loop: true);
    }

    [Button("Hide All Scene VFX")]
    private void HideAllSceneVFX()
    {
        HideBindings(attackAVfx);
        HideBindings(attackBVfx);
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
        HideAllSceneVFX();
        ApplyWeaponSkin();

        _playRoutine = StartCoroutine(PlayAttackRoutine(isAttackA));
    }

    private IEnumerator PlayAttackRoutine(bool isAttackA)
    {
        var steps = GetSteps(isAttackA);
        var bindings = isAttackA ? attackAVfx : attackBVfx;

        Debug.Log($"[WeaponVFXTester] Play {(isAttackA ? "Attack A" : "Attack B")} - {steps.Count} step(s).");

        for (int stepIndex = 0; stepIndex < steps.Count; stepIndex++)
        {
            var step = steps[stepIndex];
            if (step == null) continue;

            TriggerStepVFX(step, bindings, stepIndex);
            yield return PlayAnimationStep(step);
        }

        skeletonAnimation.AnimationState.AddAnimation(0, AnimIdle, loop: true, delay: 0f);
        _playRoutine = null;
    }

    private IEnumerator PlayAnimationStep(WeaponAttackStep step)
    {
        var animName = step.animationName;
        var fallbackDuration = Mathf.Max(0f, step.fallbackDuration);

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

        bool completed = false;
        TrackEntry trackEntry = skeletonAnimation.AnimationState.SetAnimation(0, animName, loop: false);
        trackEntry.Complete += _ => completed = true;
        trackEntry.Interrupt += _ => completed = true;

        Debug.Log($"[WeaponVFXTester] Step anim: {animName}");

        while (!completed)
            yield return null;
    }

    private void TriggerStepVFX(WeaponAttackStep step, List<SceneVFXBinding> bindings, int stepIndex)
    {
        if (bindings == null) return;

        foreach (var binding in bindings)
        {
            if (binding == null || binding.stepIndex != stepIndex || binding.sceneVfx == null)
                continue;

            var dataEvent = GetDataVFXEvent(step, binding.vfxIndex);
            var delay = binding.useDataDelay && dataEvent != null
                ? dataEvent.delay
                : binding.delayOverride;

            var offset = binding.useDataOffset && dataEvent != null
                ? dataEvent.offset
                : binding.offsetOverride;

            StartCoroutine(PlaySceneVFX(binding.sceneVfx, offset, delay));
        }
    }

    private IEnumerator PlaySceneVFX(GameObject sceneVfx, Vector3 localOffset, float delay)
    {
        if (sceneVfx == null) yield break;

        sceneVfx.SetActive(false);

        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        sceneVfx.transform.localPosition = localOffset;
        sceneVfx.SetActive(true);
    }

    private List<WeaponAttackStep> GetSteps(bool isAttackA)
    {
        var sequence = weaponData?.GetAttackSequence(isAttackA);
        if (sequence != null && sequence.HasSteps)
            return sequence.steps;

        var weaponType = weaponData != null ? weaponData.weaponType : WeaponType.Unarmed;
        return new List<WeaponAttackStep>
        {
            new()
            {
                animationName = PlayerSpineAnimator.GetDefaultAttackAnim(weaponType, isAttackA),
                fallbackDuration = 0.4f
            }
        };
    }

    private static WeaponAttackVFXEvent GetDataVFXEvent(WeaponAttackStep step, int vfxIndex)
    {
        if (step?.vfxEvents == null) return null;
        if (vfxIndex < 0 || vfxIndex >= step.vfxEvents.Count) return null;
        return step.vfxEvents[vfxIndex];
    }

    private static void HideBindings(List<SceneVFXBinding> bindings)
    {
        if (bindings == null) return;

        foreach (var binding in bindings)
        {
            if (binding?.sceneVfx != null)
                binding.sceneVfx.SetActive(false);
        }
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
            Debug.Log($"[WeaponVFXTester]   Step {i}: anim={step?.animationName}, vfx={vfxCount}");
        }
    }

    private void StopCurrentRoutine()
    {
        if (_playRoutine != null)
        {
            StopCoroutine(_playRoutine);
            _playRoutine = null;
        }

        StopAllCoroutines();
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
    }

    [Serializable]
    private class SceneVFXBinding
    {
        [Min(0)] public int stepIndex;
        [Min(0)] public int vfxIndex;
        public GameObject sceneVfx;

        [Header("Delay")]
        public bool useDataDelay = true;
        [HideIf(nameof(useDataDelay))]
        public float delayOverride;

        [Header("Offset")]
        public bool useDataOffset = true;
        [HideIf(nameof(useDataOffset))]
        public Vector3 offsetOverride;
    }
}
