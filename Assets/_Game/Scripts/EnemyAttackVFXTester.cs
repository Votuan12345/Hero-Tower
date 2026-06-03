using System.Collections;
using System.Collections.Generic;
using HeroTower.Entities;
using Sirenix.OdinInspector;
using Spine.Unity;
using UnityEngine;

public class EnemyAttackVFXTester : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SkeletonAnimation skeletonAnimation;

    [Header("Animation")]
    [SerializeField] private string idleAnim = "idle";
    [SerializeField] private string attackAnim = "fight";

    [Header("Attack VFX")]
    [SerializeField] private GameObject attackVFX;
    [SerializeField] private Vector3 attackVFXOffset;
    [SerializeField] private float attackVFXDelay;
    [SerializeField] private List<EnemyAttackVFXConfig> comboAttackVFXs = new();

    [Header("VFX Slot")]
    [SerializeField] private Transform vfxSlot;
    
    private readonly List<Coroutine> _delayRoutines = new();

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
    }

    [Button("Reset Idle"), GUIColor(1f, 0.6f, 0.3f)]
    private void ResetIdle()
    {
        StopDelayRoutines();
        DisableVFXs();

        if (skeletonAnimation != null && !string.IsNullOrEmpty(idleAnim))
            skeletonAnimation.AnimationState.SetAnimation(0, idleAnim, loop: true);
    }

    private void TriggerVFXs()
    {
        StopDelayRoutines();
        DisableVFXs();

        if (comboAttackVFXs != null && comboAttackVFXs.Count > 0)
        {
            foreach (var hit in comboAttackVFXs)
                TriggerVFX(hit?.vfxObj, hit != null ? hit.delay : 0f);
            return;
        }

        TriggerVFX(attackVFX, attackVFXDelay);
    }

    private void TriggerVFX(GameObject vfxGO, float delay)
    {
        if (vfxGO == null) return;

        var parent = vfxSlot != null ? vfxSlot : transform;
        vfxGO.transform.SetParent(parent, false);

        vfxGO.SetActive(false);

        if (delay <= 0f)
        {
            vfxGO.SetActive(true);
            return;
        }

        _delayRoutines.Add(StartCoroutine(DelayedActivate(vfxGO, delay)));
    }

    private IEnumerator DelayedActivate(GameObject vfxGO, float delay)
    {
        yield return new WaitForSeconds(delay);
        _delayRoutines.RemoveAll(r => r == null);
        vfxGO.SetActive(false);
        vfxGO.SetActive(true);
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
        if (attackVFX != null)
            attackVFX.SetActive(false);

        if (comboAttackVFXs == null) return;
        foreach (var hit in comboAttackVFXs)
        {
            if (hit?.vfxObj == null) continue;
            hit.vfxObj.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        StopDelayRoutines();
    }
}
