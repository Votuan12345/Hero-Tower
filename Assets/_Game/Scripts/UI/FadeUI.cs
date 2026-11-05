using UnityEngine;
using DG.Tweening;
using System;
using Cysharp.Threading.Tasks;
using HeroTower.Level;
using Sirenix.OdinInspector;

[RequireComponent(typeof(CanvasGroup))]
public class FadeUI : MonoBehaviour, IScreenFader
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private bool ignoreTimeScale;
    [SerializeField] private Ease fadeInEase = Ease.Linear;
    [SerializeField] private Ease fadeOutEase = Ease.Linear;
    
    private Tween currentTween;
    private FadeState fadeState = FadeState.Idle;

    private enum FadeState
    {
        Idle,
        FadingIn,
        FadingOut
    }

    private void Awake()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }
    }

    [Button("FadeIn")]
    public void FadeIn(float duration = 0.5f, float delay = 0f, Action onComplete = null)
    => FadeInAsync(duration, delay, onComplete).Forget();

    [Button("FadeOut")]
    public void FadeOut(float duration = 0.5f, float delay = 0f, Action onComplete = null)
        => FadeOutAsync(duration, delay, onComplete).Forget();

    public async UniTask FadeInAsync(float duration = 0.5f, float delay = 0f, Action onComplete = null)
    {
        var token = this.GetCancellationTokenOnDestroy();

        try
        {
            if (fadeState == FadeState.FadingIn)
                return;

            fadeState = FadeState.FadingIn;

            currentTween?.Kill();

            canvasGroup.gameObject.SetActive(true);
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.alpha = 0f;

            if (delay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(delay), ignoreTimeScale: ignoreTimeScale, cancellationToken: token);

            currentTween = canvasGroup
                .DOFade(1f, duration)
                .SetEase(fadeInEase)
                .SetUpdate(ignoreTimeScale)
                .SetLink(canvasGroup.gameObject);

            await currentTween.AsyncWaitForCompletion();

            onComplete?.Invoke();
        }
        catch (OperationCanceledException) { }
        finally
        {
            fadeState = FadeState.Idle;
        }
    }

    public async UniTask FadeOutAsync(float duration = 0.5f, float delay = 0f, Action onComplete = null)
    {
        var token = this.GetCancellationTokenOnDestroy();

        try
        {
            if (fadeState == FadeState.FadingOut)
                return;

            fadeState = FadeState.FadingOut;

            currentTween?.Kill();

            canvasGroup.gameObject.SetActive(true);
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.alpha = 1f;

            if (delay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(delay), ignoreTimeScale: ignoreTimeScale, cancellationToken: token);

            currentTween = canvasGroup
                .DOFade(0f, duration)
                .SetEase(fadeOutEase)
                .SetUpdate(ignoreTimeScale)
                .SetLink(canvasGroup.gameObject);

            await currentTween.AsyncWaitForCompletion();

            canvasGroup.gameObject.SetActive(false);

            onComplete?.Invoke();
        }
        catch (OperationCanceledException) { }
        finally
        {
            fadeState = FadeState.Idle;
        }
    }

    public void SetFadeIn()
    {
        canvasGroup.gameObject.SetActive(true);
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 1f;
    }

    public void SetFadeOut()
    {
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 0f;
        canvasGroup.gameObject.SetActive(false);
    }

    UniTask IScreenFader.FadeInAsync(float duration, float delay) => FadeInAsync(duration, delay);

    UniTask IScreenFader.FadeOutAsync(float duration, float delay) => FadeOutAsync(duration, delay);

    private void OnDestroy()
    {
        currentTween?.Kill();
    }
}
