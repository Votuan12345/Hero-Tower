using System.Collections.Generic;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Hero
{
    // Bật nhóm object (vd. VFX lửa cánh) chỉ khi anim track 0 nằm trong danh sách.
    public class SpineAnimationActiveObjects : MonoBehaviour
    {
        [SerializeField] private SkeletonAnimation skeletonAnimation;
        [SerializeField] private List<string> animations = new();
        [SerializeField] private List<GameObject> targets = new();

        private bool _active = true;

        private void OnEnable()
        {
            SetActive(false);
            if (skeletonAnimation == null) return;
            if (skeletonAnimation.AnimationState == null) skeletonAnimation.Initialize(false);
            skeletonAnimation.AnimationState.Start += OnStart;
            var current = skeletonAnimation.AnimationState.GetCurrent(0);
            if (current != null) OnStart(current);
        }

        private void OnDisable()
        {
            if (skeletonAnimation != null && skeletonAnimation.AnimationState != null)
                skeletonAnimation.AnimationState.Start -= OnStart;
        }

        private void OnStart(TrackEntry entry)
        {
            if (entry.TrackIndex != 0) return;
            SetActive(entry.Animation != null && animations.Contains(entry.Animation.Name));
        }

        private void SetActive(bool active)
        {
            if (_active == active) return;
            _active = active;
            foreach (var target in targets)
                if (target != null) target.SetActive(active);
        }
    }
}
