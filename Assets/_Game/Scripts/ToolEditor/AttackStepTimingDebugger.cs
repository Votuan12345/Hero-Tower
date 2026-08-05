#if UNITY_EDITOR
using HeroTower.Entities;
using HeroTower.Player;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.ToolEditor
{
    public class AttackStepTimingDebugger : MonoBehaviour
    {
        [SerializeField] private PlayerSpineAnimator spineAnimator;

        [ShowInInspector, ReadOnly] private string _currentStepName = "-";
        [ShowInInspector, ReadOnly] private int _currentStepIndex = -1;
        [ShowInInspector, ReadOnly] private bool _isStepRunning;
        [ShowInInspector, ReadOnly] private float ElapsedSinceStepStart =>
            _isStepRunning ? Time.time - _stepStartTime : 0f;

        private float _stepStartTime;

        private void Reset()
        {
            if (spineAnimator == null)
                spineAnimator = GetComponentInParent<PlayerSpineAnimator>();
        }

        private void OnValidate()
        {
            if (spineAnimator == null)
                spineAnimator = GetComponentInParent<PlayerSpineAnimator>();
        }

        private void OnEnable()
        {
            if (spineAnimator == null) return;
            spineAnimator.DebugStepStarted += HandleStepStarted;
            spineAnimator.DebugStepEnded += HandleStepEnded;
        }

        private void OnDisable()
        {
            if (spineAnimator == null) return;
            spineAnimator.DebugStepStarted -= HandleStepStarted;
            spineAnimator.DebugStepEnded -= HandleStepEnded;
        }

        private void HandleStepStarted(WeaponAttackStep step, int stepIndex)
        {
            _currentStepName = step?.animationName ?? "(unnamed)";
            _currentStepIndex = stepIndex;
            _stepStartTime = Time.time;
            _isStepRunning = true;

            Debug.Log($"[AttackStepTimingDebugger] ▶ Step {stepIndex} '{_currentStepName}' bắt đầu — t=0.00s");
        }

        private void HandleStepEnded(WeaponAttackStep step, int stepIndex)
        {
            Debug.Log($"[AttackStepTimingDebugger] ⏹ Step {stepIndex} '{_currentStepName}' kết thúc — t={ElapsedSinceStepStart:F2}s");
            _isStepRunning = false;
        }

        [Button("Log Current Time")]
        private void LogCurrentTime()
        {
            if (!_isStepRunning)
            {
                Debug.LogWarning("[AttackStepTimingDebugger] Không có step nào đang chạy.");
                return;
            }

            Debug.Log($"[AttackStepTimingDebugger] Step {_currentStepIndex} '{_currentStepName}' → t = {ElapsedSinceStepStart:F2}s");
        }
    }
}
#endif