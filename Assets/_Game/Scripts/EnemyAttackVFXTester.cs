using System.Collections;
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

    [Header("VFX Slot")]
    [SerializeField] private Transform vfxSlot;
    
    private Coroutine _delayRoutine;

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

        TriggerVFX();
    }

    [Button("Reset Idle"), GUIColor(1f, 0.6f, 0.3f)]
    private void ResetIdle()
    {
        StopDelayRoutine();

        if (skeletonAnimation != null && !string.IsNullOrEmpty(idleAnim))
            skeletonAnimation.AnimationState.SetAnimation(0, idleAnim, loop: true);
    }

    private void TriggerVFX()
    {
        if (attackVFXDelay <= 0f)
        {
            attackVFX.SetActive(true);
            return;
        }

        StopDelayRoutine();
        _delayRoutine = StartCoroutine(DelayedActivate());
    }

    private IEnumerator DelayedActivate()
    {
        attackVFX.SetActive(false);
        yield return new WaitForSeconds(attackVFXDelay);
        _delayRoutine = null;
        attackVFX.SetActive(true);
    }
    

    private void StopDelayRoutine()
    {
        if (_delayRoutine == null) return;
        StopCoroutine(_delayRoutine);
        _delayRoutine = null;
    }

    private void OnDestroy()
    {
        StopDelayRoutine();
    }
}
