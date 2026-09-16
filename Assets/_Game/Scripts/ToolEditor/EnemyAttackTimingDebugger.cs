#if UNITY_EDITOR
using HeroTower.Entities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.ToolEditor
{
    public class EnemyAttackTimingDebugger : MonoBehaviour
    {
        [SerializeField] private EnemySpineAnimator spineAnimator;

        [ShowInInspector, ReadOnly] private bool _isAttacking;
        [ShowInInspector, ReadOnly]
        private float ElapsedSinceAttackStart =>
            _isAttacking ? Time.time - _attackStartTime : 0f;

        private float _attackStartTime;

        private void Reset()
        {
            if (spineAnimator == null)
                spineAnimator = GetComponentInParent<EnemySpineAnimator>();
        }

        private void OnValidate()
        {
            if (spineAnimator == null)
                spineAnimator = GetComponentInParent<EnemySpineAnimator>();
        }

        private void OnEnable()
        {
            if (spineAnimator == null) return;
            spineAnimator.DebugAttackStarted += HandleAttackStarted;
            spineAnimator.DebugAttackEnded += HandleAttackEnded;
        }

        private void OnDisable()
        {
            if (spineAnimator == null) return;
            spineAnimator.DebugAttackStarted -= HandleAttackStarted;
            spineAnimator.DebugAttackEnded -= HandleAttackEnded;
        }

        private void HandleAttackStarted()
        {
            _attackStartTime = Time.time;
            _isAttacking = true;

            Debug.Log($"[EnemyAttackTimingDebugger] [{ObjectLabel()}] ▶ Attack bắt đầu — t=0.00s", spineAnimator);
        }

        private void HandleAttackEnded()
        {
            Debug.Log($"[EnemyAttackTimingDebugger] [{ObjectLabel()}] ⏹ Attack kết thúc — t={ElapsedSinceAttackStart:F2}s", spineAnimator);
            _isAttacking = false;
        }

        private string ObjectLabel()
        {
            return spineAnimator != null ? spineAnimator.gameObject.name : gameObject.name;
        }

        [Button("Log Current Time")]
        private void LogCurrentTime()
        {
            if (!_isAttacking)
            {
                Debug.LogWarning($"[EnemyAttackTimingDebugger] [{ObjectLabel()}] Không có attack nào đang chạy.");
                return;
            }

            Debug.Log($"[EnemyAttackTimingDebugger] [{ObjectLabel()}] → t = {ElapsedSinceAttackStart:F2}s");
        }
    }
}
#endif