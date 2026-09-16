using System;
using DG.Tweening;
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

        private Tween _scaleLoopTween;
        
        private void Start()
        {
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
            if (!_canClick) return;
            _canClick = false;
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            Hide(() => _onRestart?.Invoke());
        }

        private void OnClickRevive()
        {
            if (!_canClick) return;

            if (ManagerAds.ins == null)
            {
                _canClick = false;

                AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxUseBooster);
                Hide(() => _onRevive?.Invoke());
            }
            else
            {
                ManagerAds.ins.ShowRewarded(success =>
                {
                    if (!success)
                    {
                        _canClick = true;
                        GameLogger.Log("Ads Revive Failed");
                        return;
                    }
                
                    _canClick = false;

                    AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxUseBooster);
                    Hide(() => _onRevive?.Invoke());
                }, "REWARD_REVIVE");
            }
        }

        public override void Show(Action callback = null)
        {
            UIManager.Instance?.HideDisplayUIRoot();

            if (reviveButton.transform.localScale != Vector3.one) reviveButton.transform.localScale = Vector3.one;
            if(outOfReviveButton.transform.localScale != Vector3.one) outOfReviveButton.transform.localScale = Vector3.one;
            
            Time.timeScale = 0f;
            StopTween();
            base.Show(callback);
        }

        public override void Hide(Action callback = null)
        {
            UIManager.Instance?.ShowDisplayUIRoot();

            StopTween();
            _onClosed?.Invoke();
            base.Hide(callback);
            Time.timeScale = 1f;
        }

        protected override void OnShowComplete()
        {
            if (reviveButton.gameObject.activeSelf)
            {
                ScaleTween(reviveButton.transform);
            }
            else if (outOfReviveButton.gameObject.activeSelf)
            {
                ScaleTween(outOfReviveButton.transform);
            }
            
            base.OnShowComplete();
        }

        protected void ScaleTween(Transform target)
        {
            StopTween();
            
            _scaleLoopTween = target.DOScale(Vector3.one * 0.85f, 0.8f)
                .SetEase(Ease.OutSine)
                .SetUpdate(true)
                .SetLoops(-1, LoopType.Yoyo);
        }
        
        protected void StopTween()
        {
            _scaleLoopTween?.Kill();
            _scaleLoopTween = null;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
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