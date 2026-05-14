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
        if (isOn == value)
            return;

        isOn = value;

        onObj.SetActive(isOn);
        offObj.SetActive(!isOn);

        OnValueChanged?.Invoke(isOn);
    }
}