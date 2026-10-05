using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class QaCoin : PopupUI
{
    [SerializeField] private Button addButton;
    [SerializeField] private Button removeButton;
    [SerializeField] private int    stepAmount  = 10;   
    [SerializeField] private float  holdDelay   = 0.5f;
    [SerializeField] private float  holdInterval = 0.1f;

#if UNITY_IOS
    protected void Start() => gameObject.SetActive(false);
#else
    protected void Start()
    {
        if (ManagerAds.ins != null && ManagerAds.ins.isMarketing)
        {
            SetupHoldButton(addButton,    () => AddCoin());
            SetupHoldButton(removeButton, () => RemoveCoin());
        }
        else gameObject.SetActive(false);
    }

    private void SetupHoldButton(Button button, System.Action onTick)
    {
        var holder = button.gameObject.AddComponent<HoldButtonHandler>();
        holder.Init(onTick, holdDelay, holdInterval);
    }

    private void AddCoin()
    {
        DataManager.Instance.AddCurrency(stepAmount);
    }

    private void RemoveCoin()
    {
        DataManager.Instance.SpendCurrency(stepAmount);
    }
#endif
}