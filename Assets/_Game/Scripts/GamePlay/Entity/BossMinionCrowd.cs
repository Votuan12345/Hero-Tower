using System.Collections.Generic;
using DG.Tweening;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Entities
{
    // Nấm lùn trang trí quanh Boss Nấm: chỉ hiển thị, không ảnh hưởng combat. BossSpineAnimator điều khiển.
    public class BossMinionCrowd : MonoBehaviour
    {
        [SerializeField] private List<SkeletonAnimation> minions = new();
        [SerializeField] private string appearAnimation = "1start_xuat_hien";
        [SerializeField] private string idleAnimation = "idle";
        [SerializeField] private string shoutAnimation = "gam_gian_du";
        [SerializeField] private string dieAnimation = "die";
        [SerializeField, Min(0f)] private float shoutStagger = 0.12f;
        [SerializeField, Min(0f)] private float dieShrinkDelay = 0.35f;
        [SerializeField, Min(0f)] private float dieShrinkDuration = 0.3f;

        private readonly List<Vector3> _baseScales = new();

        private void Awake()
        {
            foreach (var minion in minions)
                _baseScales.Add(minion != null ? minion.transform.localScale : Vector3.one);
        }

        private void OnDisable()
        {
            foreach (var minion in minions)
                if (minion != null) minion.transform.DOKill();
        }

        public void Hide()
        {
            for (var i = 0; i < minions.Count; i++)
            {
                var minion = minions[i];
                if (minion == null) continue;

                minion.transform.DOKill();
                minion.transform.localScale = _baseScales[i];
                minion.gameObject.SetActive(false);
            }
        }

        // Chui từ đất lên → gầm → idle. Con đã mọc rồi thì chỉ gầm lại.
        public void Sprout()
        {
            foreach (var minion in minions)
            {
                if (minion == null) continue;
                if (minion.gameObject.activeSelf)
                {
                    Shout(0f);
                    return;
                }
            }

            foreach (var minion in minions)
            {
                if (minion == null) continue;

                minion.gameObject.SetActive(true);
                minion.Initialize(false);

                var state = minion.AnimationState;
                state.SetAnimation(0, appearAnimation, false).TimeScale = Random.Range(0.9f, 1.15f);
                state.AddAnimation(0, shoutAnimation, false, 0f);
                state.AddAnimation(0, idleAnimation, true, 0f).TimeScale = Random.Range(0.85f, 1.15f);
            }
        }

        public void Shout(float delay)
        {
            for (var i = 0; i < minions.Count; i++)
            {
                var minion = minions[i];
                if (minion == null || !minion.gameObject.activeInHierarchy) continue;

                var state = minion.AnimationState;
                var start = delay + i * shoutStagger;
                // AddAnimation với delay <= 0 = chờ hết vòng idle → con đầu phải Set thẳng.
                if (start <= 0f)
                    state.SetAnimation(0, shoutAnimation, false);
                else
                {
                    state.SetAnimation(0, idleAnimation, true);
                    state.AddAnimation(0, shoutAnimation, false, start);
                }
                state.AddAnimation(0, idleAnimation, true, 0f);
            }
        }

        public void Die()
        {
            foreach (var minion in minions)
            {
                if (minion == null || !minion.gameObject.activeInHierarchy) continue;

                minion.AnimationState.SetAnimation(0, dieAnimation, false);
                minion.transform.DOKill();
                minion.transform.DOScale(Vector3.zero, dieShrinkDuration)
                    .SetDelay(dieShrinkDelay)
                    .SetEase(Ease.InBack);
            }
        }
    }
}
