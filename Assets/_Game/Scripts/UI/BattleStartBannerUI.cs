using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Level;
using Spine.Unity;
using TMPro;
using UnityEngine;

namespace HeroTower.UI
{
    public class BattleStartBannerUI : MonoBehaviour, IBattleStartPresenter
    {
        [Tooltip("Object con chứa spine + chữ: bật khi chạy, tắt khi xong. Root giữ script luôn active.")]
        [SerializeField] private GameObject contentRoot;
        [SerializeField] private SkeletonGraphic spine;
        [SerializeField] private string animationName = "run";

        [Header("Text")]
        [Tooltip("Cha của các chữ trên ruy băng — nảy theo nhịp anim.")]
        [SerializeField] private RectTransform textRoot;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private string levelFormat = "LEVEL {0}";

        [Header("Audio")]
        [SerializeField] private AudioClip clashSfx;

        [Header("Timing (unscaled, khớp anim 'run' 1.4s)")]
        [SerializeField, Min(0f)] private float textInAt = 0.17f;
        [SerializeField, Min(0f)] private float clashAt = 1f;
        [SerializeField, Min(0f)] private float releaseInputAt = 1.1f;
        [SerializeField, Min(0f)] private float textOutAt = 1.23f;
        [SerializeField, Min(0f)] private float endAt = 1.4f;

        private Sequence _sequence;

        private void Awake() => SetHidden();

        private void OnDisable()
        {
            KillSequence();
            SetHidden();
        }

        public async UniTask PlayAsync(int levelNumber, CancellationToken token)
        {
            if (contentRoot == null || spine == null) return;

            KillSequence();
            if (levelText != null) levelText.SetText(string.Format(levelFormat, levelNumber));

            contentRoot.SetActive(true);
            spine.Initialize(false);
            spine.AnimationState?.SetAnimation(0, animationName, false);

            var sequence = DOTween.Sequence().SetUpdate(true);
            if (textRoot != null)
            {
                textRoot.localScale = Vector3.zero;
                sequence.Insert(textInAt, textRoot.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutBack));
                sequence.Insert(clashAt, textRoot.DOPunchScale(Vector3.one * 0.15f, 0.2f, 6, 0.5f));
                // Khớp root bone của spine: thu chiều cao về 0 ở cuối anim.
                sequence.Insert(textOutAt, textRoot.DOScaleY(0f, Mathf.Max(0.01f, endAt - textOutAt)).SetEase(Ease.InSine));
            }

            sequence.InsertCallback(clashAt, PlayClashSfx);
            sequence.InsertCallback(endAt, SetHidden);
            _sequence = sequence;

            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(releaseInputAt), ignoreTimeScale: true, cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
                KillSequence();
                SetHidden();
                throw;
            }
        }

        private void PlayClashSfx()
        {
            if (clashSfx != null) AudioManager.Instance?.PlaySFX(clashSfx);
        }

        private void KillSequence()
        {
            _sequence?.Kill();
            _sequence = null;
        }

        private void SetHidden()
        {
            if (contentRoot != null) contentRoot.SetActive(false);
        }
    }
}
