using System;
using DG.Tweening;
using HeroTower.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class LosePopup : PopupUI
    {
        [Header("Buttons")] [SerializeField] private Button restartButton;
        [SerializeField] private Button reviveButton;
        [SerializeField] private Button outOfReviveButton;

        private Action _onRestart;
        private Action _onRevive;
        private Action _onClosed;

        private Tween _reviveTween;
        
        private new void Start()
        {
            base.Start();
            restartButton.onClick.AddListener(OnClickRestart);
            reviveButton.onClick.AddListener(OnClickRevive);
            outOfReviveButton.onClick.AddListener(OnClickRestart);
        }

        public void Setup(Action onRestart = null, Action onRevive = null, bool canRevive = true,
            Action onClosed = null)
        {
            _onRestart = onRestart;
            _onRevive = onRevive;
            _onClosed = onClosed;

            if (canRevive)
            {
                reviveButton.gameObject.SetActive(true);
                restartButton.gameObject.SetActive(true);
                outOfReviveButton.gameObject.SetActive(false);
            }
            else
            {
                reviveButton.gameObject.SetActive(false);
                restartButton.gameObject.SetActive(false);
                outOfReviveButton.gameObject.SetActive(true);
            }
        }

        private void OnClickRestart()
        {
            if (!canClick) return;
            canClick = false;
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            Hide(() => _onRestart?.Invoke());
        }

        private void OnClickRevive()
        {
            if (!canClick) return;

            if (ManagerAds.ins == null)
            {
                canClick = false;

                AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxUseBooster);
                Hide(() => _onRevive?.Invoke());
            }
            else
            {
                ManagerAds.ins.ShowRewarded(success =>
                {
                    if (!success)
                    {
                        canClick = true;
                        GameLogger.Log("Ads Revive Failed");
                        return;
                    }
                
                    canClick = false;

                    AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxUseBooster);
                    Hide(() => _onRevive?.Invoke());
                }, "REWARD_REVIVE");
            }
        }

        public override void Show(Action callback = null)
        {
            Time.timeScale = 0f;
            StopTween();
            base.Show(callback);
        }

        public override void Hide(Action callback = null)
        {
            StopTween();
            _onClosed?.Invoke();
            base.Hide(callback);
            Time.timeScale = 1f;
        }

        protected override void OnShowComplete()
        {
            StopTween();
            _reviveTween = reviveButton.transform.DOScale(Vector3.one * 1.15f, 0.3f)
                .SetEase(Ease.OutSine)
                .SetUpdate(true)
                .SetLoops(-1, LoopType.Yoyo);
            base.OnShowComplete();
        }

        protected void StopTween()
        {
            _reviveTween?.Kill();
            _reviveTween = null;
        }

        private void OnDisable()
        {
            StopTween();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            restartButton.onClick.RemoveListener(OnClickRestart);
            reviveButton.onClick.RemoveListener(OnClickRevive);
            outOfReviveButton.onClick.RemoveListener(OnClickRevive);
        }
    }
}