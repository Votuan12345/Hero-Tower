using Spine.Unity;
using UnityEngine;

namespace HeroTower.Map
{
    [ExecuteAlways]
    [RequireComponent(typeof(SkeletonAnimation))]
    public class SpineMapDecor : MonoBehaviour
    {
        [SerializeField] private SkeletonAnimation skeleton;
        [SerializeField] private string animationName = "max";

        [Tooltip("Nghỉ ngẫu nhiên (giây) giữa 2 lần chạy anim — lúc này decor đang ẩn.")]
        [SerializeField] private Vector2 hiddenDelayRange = new(0.5f, 2.5f);
        [SerializeField] private Vector2 speedRange = new(0.8f, 1.1f);
        [Tooltip("Quãng trôi (local) trong mỗi lần chạy anim; về lại chỗ cũ khi đã ẩn.")]
        [SerializeField] private Vector2 drift = new(0.5f, 0f);

        [Tooltip("Bù lệch của nội dung Spine so với gốc (đơn vị local, tự lật theo Flip X).")]
        [SerializeField] private Vector2 contentOffset;
        [Tooltip("Frame hiện trong Edit mode để dễ xếp (setup pose có thể trong suốt).")]
        [SerializeField] private float editorPreviewTime = 1f;

        private float _waitTimer = -1f;

        private void Reset() => skeleton = GetComponent<SkeletonAnimation>();

        private void OnEnable()
        {
            if (skeleton == null) skeleton = GetComponent<SkeletonAnimation>();
            if (skeleton == null) return;

            skeleton.UpdateLocal += ApplyOffset;
            if (!Application.isPlaying)
            {
                skeleton.OnAnimationRebuild += ApplyEditorPreview;
                ApplyEditorPreview(skeleton);
            }
        }

        private void OnDisable()
        {
            if (skeleton == null) return;
            skeleton.UpdateLocal -= ApplyOffset;
            skeleton.OnAnimationRebuild -= ApplyEditorPreview;
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            PlayCycle(randomStart: true);
        }

        private void Update()
        {
            if (!Application.isPlaying || _waitTimer < 0f) return;

            _waitTimer -= Time.deltaTime;
            if (_waitTimer < 0f) PlayCycle(randomStart: false);
        }

        private void PlayCycle(bool randomStart)
        {
            if (skeleton == null || skeleton.AnimationState == null) return;
            var anim = skeleton.Skeleton.Data.FindAnimation(animationName);
            if (anim == null) return;

            var entry = skeleton.AnimationState.SetAnimation(0, anim, false);
            entry.TimeScale = Random.Range(speedRange.x, speedRange.y);
            if (randomStart) entry.TrackTime = Random.Range(0f, anim.Duration);
            entry.Complete += _ => _waitTimer = Random.Range(hiddenDelayRange.x, hiddenDelayRange.y);
        }

        private void ApplyOffset(ISkeletonAnimation _)
        {
            var entry = skeleton.AnimationState?.GetCurrent(0);
            var progress = Application.isPlaying && entry != null && entry.AnimationEnd > 0f
                ? Mathf.Clamp01(entry.AnimationTime / entry.AnimationEnd)
                : 0f;

            var s = skeleton.Skeleton;
            s.X = contentOffset.x * Mathf.Sign(s.ScaleX) + drift.x * progress;
            s.Y = contentOffset.y + drift.y * progress;
        }

        private void ApplyEditorPreview(ISkeletonAnimation _)
        {
            if (Application.isPlaying || skeleton == null || skeleton.AnimationState == null) return;
            var anim = skeleton.Skeleton.Data.FindAnimation(animationName);
            if (anim == null) return;

            var entry = skeleton.AnimationState.GetCurrent(0);
            if (entry == null || entry.Animation != anim)
                entry = skeleton.AnimationState.SetAnimation(0, anim, false);
            entry.TrackTime = Mathf.Min(editorPreviewTime, anim.Duration);
            skeleton.Update(0f);
        }

#if UNITY_EDITOR
        public void SetupEditor(SkeletonAnimation target, string animation, Vector2 offset)
        {
            skeleton = target;
            animationName = animation;
            contentOffset = offset;
        }
#endif
    }
}
