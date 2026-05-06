using UnityEngine;

public class FrameRateSettings : MonoBehaviour
{
    [SerializeField] private int targetFrameRate = 60;
    [SerializeField] private bool disableVSync = true;

    private void Awake()
    {
        Apply();
    }

    private void Apply()
    {
        if (disableVSync)
        {
            QualitySettings.vSyncCount = 0;
        }

        Application.targetFrameRate = targetFrameRate;
    }
}