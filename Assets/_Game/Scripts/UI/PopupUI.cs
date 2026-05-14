using DG.Tweening;
using System;
using UnityEngine;
using UnityEngine.UI;

public class PopupUI : MonoBehaviour
{
    [SerializeField] protected GameObject panel;
    [SerializeField] protected RectTransform main;
    [SerializeField] protected float showDuration = 0.35f;
    [SerializeField] protected float hideDuration = 0.25f;
    [SerializeField] protected bool animateOnHide;
    [SerializeField] protected Button exitButton;
    
    protected bool canClick;

    protected virtual void Start()
    {
        if (exitButton != null)
        {
            exitButton.onClick.AddListener(OnClickExitButton);
        }
    }

    protected virtual void OnClickExitButton()
    {
        
    }
    
    protected virtual void AnimateShow(Action callback = null)
    {
        main.localScale = Vector3.zero;
        main.DOScale(Vector3.one, showDuration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                OnShowComplete();
                callback?.Invoke();
            });
    }

    protected virtual void AnimateHide(Action callback = null)
    {
        canClick = false;

        main.localScale = Vector3.one;
        main.DOScale(Vector3.zero, hideDuration)
            .SetEase(Ease.Linear)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                OnHideComplete();
                callback?.Invoke();
            });
    }

    protected virtual void OnShowComplete()
    {
        canClick = true;
    }

    protected virtual void OnHideComplete()
    {
        panel.SetActive(false);
    }

    public virtual void Show(Action callback = null)
    {
        panel?.SetActive(true);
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
            canClick = false;
            OnHideComplete();
            callback?.Invoke();
        }
    }

    protected virtual void OnDestroy()
    {
        main.DOKill();
    }
}