using Cysharp.Threading.Tasks;
using DG.Tweening;
using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class LoadingScene : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Image loadingBar;

    [Header("Timing")]
    [SerializeField] private float minLoadTime  = 8f;  

    private CancellationTokenSource _cts;

    private void Start()
    {
        _cts = new CancellationTokenSource();
        RunLoading(_cts.Token).Forget();
    }

    private void OnDestroy()
    {
        _cts?.Cancel();
        _cts?.Dispose();
    }

    private async UniTaskVoid RunLoading(CancellationToken token)
    {
        var sceneOp = SceneManager.LoadSceneAsync(nameof(SceneId.Main));
        if (sceneOp != null)
        {
            sceneOp.allowSceneActivation = false;

            await UniTask.WhenAll(
                ShowAds(token),
                FillLoadingBar(minLoadTime, token)
            );

            sceneOp.allowSceneActivation = true;
        }
        else
        {
            Debug.LogError("Scene not found");
        }
    }

    // =============================================
    // Ads
    // =============================================

    private async UniTask ShowAds(CancellationToken token)
    {
        await UniTask.Delay(
            TimeSpan.FromSeconds(minLoadTime - 0.15f),
            cancellationToken: token
        );
        
         ManagerAds.ins.ShowAppOpenAd("Loading");
    }

    // =============================================
    // Loading Bar
    // =============================================

    private async UniTask FillLoadingBar(float duration, CancellationToken token)
    {
        loadingBar.fillAmount = 0f;

        await loadingBar
            .DOFillAmount(1f, duration)
            .SetEase(Ease.InOutQuad)
            .ToUniTask(cancellationToken: token);
    }
}