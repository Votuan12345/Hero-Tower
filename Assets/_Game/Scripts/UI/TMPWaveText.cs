using TMPro;
using UnityEngine;

namespace HeroTower.UI
{
    // Sóng chữ: từng ký tự nhấp nhô lên xuống lệch pha theo thứ tự. Chạy khi object được bật (OnEnable),
    // sau `duration` biên độ giảm dần về phẳng rồi dừng hẳn (không update nữa). duration ≤ 0 = chạy suốt lúc active.
    [RequireComponent(typeof(TMP_Text))]
    public class TMPWaveText : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [Tooltip("Độ cao nhấp nhô (đơn vị UI).")]
        [SerializeField] private float amplitude = 12f;
        [Tooltip("Tốc độ sóng (radian/giây).")]
        [SerializeField] private float speed = 10f;
        [Tooltip("Độ lệch pha giữa 2 ký tự liền nhau (radian).")]
        [SerializeField] private float charPhaseGap = 0.6f;
        [Tooltip("Thời gian chạy (giây, unscaled). ≤ 0 = chạy suốt lúc active.")]
        [SerializeField] private float duration = 1f;
        [Tooltip("Thời gian cuối để biên độ giảm dần về 0 (nằm trong duration).")]
        [SerializeField, Min(0f)] private float settleDuration = 0.3f;

        private float _startTime;
        private bool _running;

        private void Reset() => label = GetComponent<TMP_Text>();

        private void Awake()
        {
            if (label == null) label = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            _startTime = Time.unscaledTime;
            _running = label != null;
        }

        private void OnDisable() => Stop();

        private void LateUpdate()
        {
            if (!_running) return;

            var elapsed = Time.unscaledTime - _startTime;
            var strength = 1f;

            if (duration > 0f)
            {
                if (elapsed >= duration)
                {
                    Stop();
                    return;
                }

                var settleStart = duration - settleDuration;
                if (settleDuration > 0f && elapsed > settleStart)
                    strength = 1f - (elapsed - settleStart) / settleDuration;
            }

            label.ForceMeshUpdate();
            var textInfo = label.textInfo;

            for (int i = 0; i < textInfo.characterCount; i++)
            {
                var charInfo = textInfo.characterInfo[i];
                if (!charInfo.isVisible) continue;

                var vertices = textInfo.meshInfo[charInfo.materialReferenceIndex].vertices;
                var offset = new Vector3(0f, Mathf.Sin(elapsed * speed - i * charPhaseGap) * amplitude * strength, 0f);

                for (int k = 0; k < 4; k++)
                    vertices[charInfo.vertexIndex + k] += offset;
            }

            label.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }

        // Trả mesh về phẳng và ngừng update.
        private void Stop()
        {
            if (!_running) return;

            _running = false;
            if (label != null) label.ForceMeshUpdate();
        }
    }
}
