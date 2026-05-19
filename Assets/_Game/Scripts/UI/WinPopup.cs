using System;
using System.Threading;
using DG.Tweening;
using HeroTower.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WinPopup : PopupUI
{
    [Header("Display")]
    [SerializeField] private TextMeshProUGUI coinText;
    [SerializeField] private TextMeshProUGUI levelText;

    [Header("Item Unlock Progress")]
    [SerializeField] private ItemUnlockProgressUI itemUnlockProgressUI;

    [Header("Buttons")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button multiplyButton;

    private Action _onClosed;
    private WinData _data;
    private CancellationTokenSource _cts;

    private new void Start()
    {
        base.Start();
        nextButton.onClick.AddListener(OnClickNext);
        multiplyButton.onClick.AddListener(OnClickMultiply);
    }

    public void Setup(WinData data, Action onClosed = null)
    {
        _data     = data;
        _onClosed = onClosed;

        levelText?.SetText($"Level {data.LevelId + 1}");
        coinText?.SetText($"+{data.CoinEarned}");
    }

    public override void Show(Action callback = null)
    {
        Time.timeScale = 0f;
        StopSequence();
        _cts = new CancellationTokenSource();
        
        var db = DataManager.Instance?.ItemUnlockDatabase;
        int currentLevel = _data.LevelId + 1; 
        itemUnlockProgressUI?.Setup(currentLevel, db, _cts.Token);

        base.Show(callback);
    }

    public override void Hide(Action callback = null)
    {
        base.Hide(callback);
        Time.timeScale = 1f;
    }

    protected override void OnShowComplete()
    {
        base.OnShowComplete();
        AnimateCoinText();
    }

    private void AnimateCoinText()
    {
        if (coinText == null) return;
        coinText.transform.DOKill();
        coinText.transform
            .DOPunchScale(Vector3.one * 0.4f, 0.4f, vibrato: 6)
            .SetUpdate(true);
    }

    private void OnClickNext()
    {
        if (!canClick) return;
        
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
        DataManager.Instance?.AddCurrency(_data.CoinEarned);
        Hide(() => _onClosed?.Invoke());
    }

    private void OnClickMultiply()
    {
        if (!canClick) return;
        // TODO: Show Reward Ads → multiply coin → AddCurrency → Hide
        GameLogger.Log("[WinPopup] Multiply Ads — stub");
    }

    private void StopSequence()
    {
        if (_cts == null) return;
        _cts.Cancel();
        _cts.Dispose();
        _cts = null;
    }

    private void OnDisable() => StopSequence();

    protected override void OnDestroy()
    {
        base.OnDestroy();
        StopSequence();
        nextButton.onClick.RemoveListener(OnClickNext);
        multiplyButton.onClick.RemoveListener(OnClickMultiply);
    }
}