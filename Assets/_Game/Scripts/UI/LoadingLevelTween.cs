using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadingLevelTween : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI loadingText;
    [SerializeField] private string baseText = "Loading";
    [SerializeField] private float interval = 0.35f;
    [SerializeField] private Image loadingImage;
    
    private CancellationTokenSource _cts;

    private void OnEnable()
    {
        StartAnimate();
    }

    private void OnDisable()
    {
        StopAnimate();
    }

    private void StartAnimate()
    {
        StopAnimate();

        var gameManager = GameManager.Instance;
        // if (DataManager.Instance != null && gameManager != null)
        // {
        //     var level = DataManager.Instance.PlayerData.CurrentLevelId;
        //     var colorTheme = gameManager.GetColorTheme(gameManager.GetMapType(level));
        //     loadingImage.color = colorTheme;
        // } 
        _cts = new CancellationTokenSource();
        AnimateAsync(_cts.Token).Forget();
    }

    private void StopAnimate()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }
    }

    
    private async UniTask AnimateAsync(CancellationToken token)
    {
        int dotCount = 1;

        try
        {
            while (!_cts.IsCancellationRequested)
            {
                loadingText.SetText(ZString.Concat(baseText, new string('.', dotCount)));
                dotCount++;
                
                if(dotCount > 3) dotCount = 1;
            
                await UniTask.Delay(TimeSpan.FromSeconds(interval), cancellationToken: token);
            }
        }
        catch (OperationCanceledException){}
    }
}
