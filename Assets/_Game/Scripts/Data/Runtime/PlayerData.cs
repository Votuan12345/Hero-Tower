using UnityEngine;

[System.Serializable]
public class PlayerData
{
    [SerializeField] private bool isSoundOn;
    [SerializeField] private bool isMusicOn;
    [SerializeField] private bool isVibrateOn;
    
    [SerializeField] private int currentLevelId;
    [SerializeField] private int currency;
    [SerializeField] private bool isTutorialDone;
    
    public bool IsSoundOn
    {
        get => isSoundOn;
        set => isSoundOn = value;
    }

    public bool IsMusicOn
    {
        get => isMusicOn;
        set => isMusicOn = value;
    }

    public bool IsVibrateOn
    {
        get => isVibrateOn;
        set => isVibrateOn = value;
    }
    
    public int CurrentLevelId => currentLevelId;
    
    public int Currency => currency;
    
    public bool IsTutorialDone
    {
        get => isTutorialDone;
        set => isTutorialDone = value;
    }
    
    public PlayerData()
    {
        isSoundOn = true;
        isMusicOn = true;
        isVibrateOn = true;
        currentLevelId = 0;
        currency = 0;
        isTutorialDone = false;
    }
    
    public void SetCurrentLevel(int levelId)
    {
        currentLevelId = Mathf.Max(0, levelId);
    }
    
    public void AddCurrency(int amount)
    {
        currency = Mathf.Max(0, currency + amount);
    }

    public bool SpendCurrency(int amount)
    {
        if (currency < amount) return false;
        currency -= amount;
        return true;
    }
}