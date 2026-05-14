using System;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WinPopup : PopupUI
{
    [Header("Display")]
    [SerializeField] private TextMeshProUGUI coinText;
    [SerializeField] private TextMeshProUGUI levelText;

    [Header("Buttons")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button multiplyButton; 

    private Action _onClosed;
    private WinData _data;

    private new void Start()
    {
        base.Start();
        nextButton.onClick.AddListener(OnClickNext);
        multiplyButton.onClick.AddListener(OnClickMultiply);
    }

    public void Setup(WinData data, Action onClosed = null)
    {
        _data = data;
        _onClosed = onClosed;

        levelText?.SetText($"Level {data.LevelId + 1}");
        coinText?.SetText($"+{data.CoinEarned}");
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

    protected override void OnDestroy()
    {
        base.OnDestroy();
        nextButton.onClick.RemoveListener(OnClickNext);
        multiplyButton.onClick.RemoveListener(OnClickMultiply);
    }
}