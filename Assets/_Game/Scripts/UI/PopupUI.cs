using DG.Tweening;
using Sirenix.OdinInspector;
using System;
using UnityEngine;
using UnityEngine.UI;

public class PopupUI : MonoBehaviour
{
    [SerializeField, Required] protected GameObject panel;
    [SerializeField, Required] protected RectTransform main;
    [SerializeField] protected float showDuration = 0.35f;
    [SerializeField] protected float hideDuration = 0.25f;
    [SerializeField] protected Ease showEase = Ease.OutBack;
    [SerializeField] protected Ease hideEase = Ease.InSine;
    [SerializeField] protected bool animateOnHide;
    [SerializeField] protected Button exitButton;
    
    protected bool _canClick;
    protected Tween _mainTween;
    protected Vector3 _originScale;

    protected virtual void Awake()
    {
        _originScale = main.localScale;

        if (exitButton != null)
        {
            exitButton.onClick.AddListener(OnClickExitButton);
        }
    }

    protected virtual void OnClickExitButton()
    {
        if (!_canClick) return;
        _canClick = false;

        AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxButton);
        Hide();
    }
    
    protected virtual void AnimateShow(Action callback = null)
    {
        StopAnimation();

        main.localScale = Vector3.zero;

        _mainTween = main.DOScale(_originScale, showDuration)
            .SetEase(showEase)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                _mainTween = null;
                OnShowComplete();
                callback?.Invoke();
            });
    }

    protected virtual void AnimateHide(Action callback = null)
    {
        StopAnimation();
        _canClick = false;

        main.localScale = _originScale;

        _mainTween = main.DOScale(Vector3.zero, hideDuration)
            .SetEase(hideEase)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                _mainTween = null;
                OnHideComplete();
                callback?.Invoke();
            });
    }

    protected virtual void StopAnimation()
    {
        _mainTween?.Kill();
        _mainTween = null;
    }

    protected virtual void OnShowComplete()
    {
        _canClick = true;
    }

    protected virtual void OnHideComplete()
    {
        panel.SetActive(false);
    }

    public bool IsShowing => panel != null && panel.activeInHierarchy;

    public virtual void Show(Action callback = null)
    {
        panel.SetActive(true);
        AnimateShow(callback);
    }

    public virtual void Hide(Action callback = null)
    {
        if (animateOnHide)
        {
            AnimateHide(callback);
        }
        else
        {
            StopAnimation();
            _canClick = false;

            OnHideComplete();
            callback?.Invoke();
        }
    }

    protected virtual void OnDisable()
    {
        StopAnimation();
        _canClick = false;
    }

    protected virtual void OnDestroy()
    {
        if (exitButton != null)
            exitButton.onClick.RemoveListener(OnClickExitButton);
    }
}