using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsButton : MonoBehaviour
{
    [Header("Ref")]
    [SerializeField] private GameObject onObj;
    [SerializeField] private GameObject offObj;
    [SerializeField] private Button button;

    [Header("State")]
    [SerializeField] private bool isOn = true;

    public event Action<bool> OnValueChanged;

    private void Awake()
    {
        button.onClick.AddListener(Toggle);
    }

    private void Toggle()
    {
        SetState(!isOn);
    }

    public void SetState(bool value)
    {
        SetState(value, true);
    }

    public void SetStateWithoutNotify(bool value)
    {
        SetState(value, false);
    }

    private void SetState(bool value, bool notify)
    {
        if (isOn == value)
        {
            ApplyVisual();
            return;
        }

        isOn = value;
        ApplyVisual();

        if (notify)
            OnValueChanged?.Invoke(isOn);
    }

    private void ApplyVisual()
    {
        onObj.SetActive(isOn);
        offObj.SetActive(!isOn);
    }
}
