using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Cysharp.Text;
using Cysharp.Threading.Tasks;

public class RewardUI : MonoBehaviour
{
    [SerializeField] private RewardCollector coinCollector;
    [SerializeField] private TextMeshProUGUI moneyCollectedTxt;
    [SerializeField] private RewardValue rewardPrefab;
    [SerializeField] private RectTransform moneyPos;

    private int currentMoney = 0;
    private RewardEffectQueue rewardQueue;

    private void Awake()
    {
        rewardQueue = new RewardEffectQueue();
    }

    private void Start()
    {
        //currentMoney = DataManager.Instance.PlayerData.Money;

        coinCollector.OnRewardCollected += SetMoneyCollectedTxt;
        SetMoneyCollectedTxt(0);
    }

    public void StartRewardEffect(int money)
    {
        if (money <= 0)
        {
            currentMoney += money;
            return;
        }

        rewardQueue
            .Enqueue(() =>
                coinCollector.CollectRewards(
                    moneyPos,
                    money,
                    rewardPrefab
                )
            )
            .Forget();
    }

    private void SetMoneyCollectedTxt(int money)
    {
        currentMoney += money;

        using (var sb = MoneyFormatter.Format(currentMoney))
        {
            moneyCollectedTxt.SetText(sb);
        }
    }
}