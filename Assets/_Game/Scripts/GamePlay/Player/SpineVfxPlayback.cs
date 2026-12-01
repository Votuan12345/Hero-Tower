using Spine.Unity;
using UnityEngine;

namespace HeroTower.Player
{
    // VFX vũ khí được bật/tắt lại cùng 1 instance mỗi đòn → chạy lại anim từ đầu mỗi lần bật.
    [RequireComponent(typeof(SkeletonAnimation))]
    public class SpineVfxPlayback : MonoBehaviour
    {
        [SerializeField] private SkeletonAnimation skeleton;
        [SerializeField] private string animationName = "animation";
        [SerializeField] private float timeScale = 1f;
        [Tooltip("Tự tắt GameObject khi anim chạy xong.")]
        [SerializeField] private bool hideOnComplete = true;

        private void Reset() => skeleton = GetComponent<SkeletonAnimation>();

        private void OnEnable()
        {
            if (skeleton == null) skeleton = GetComponent<SkeletonAnimation>();
            if (skeleton == null) return;

            skeleton.Initialize(false);
            if (skeleton.AnimationState == null) return;

            var entry = skeleton.AnimationState.SetAnimation(0, animationName, false);
            entry.TimeScale = timeScale;
            if (hideOnComplete)
                entry.Complete += _ => gameObject.SetActive(false);
            skeleton.Update(0f);
        }

#if UNITY_EDITOR
        public void SetupEditor(SkeletonAnimation target, string animation)
        {
            skeleton = target;
            animationName = animation;
        }
#endif
    }
}
