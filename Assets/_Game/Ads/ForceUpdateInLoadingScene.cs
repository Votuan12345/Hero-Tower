using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using Google.Play.AppUpdate;

public class ForceUpdateInLoadingScene : MonoBehaviour
{
    [Header("Retry")]
    [SerializeField, Min(1f)] private float retryDelaySeconds = 3f;
    [Header("Continue existing Loading scene flow")]
    [Tooltip("Invoked when Google Play confirms no update is required. Hook your existing loading flow here.")]
    [SerializeField] private UnityEvent onUpdateCheckCompleted;
    private AppUpdateManager appUpdateManager;
    private bool checking;
    private bool updateCheckComplete;

    /// <summary>
    /// True after the update check succeeds and no update is required.
    /// Your existing Loading script can wait for this before continuing.
    /// </summary>
    public bool IsUpdateCheckComplete => updateCheckComplete;

    private void Awake()
    {
        appUpdateManager = new AppUpdateManager();
    }

    private void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        StartCoroutine(CheckUpdateThenContinueLoading());
#else
        MarkUpdateCheckComplete();
#endif
    }

    private void OnApplicationFocus(bool hasFocus)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (hasFocus && !checking && !updateCheckComplete)
            StartCoroutine(CheckUpdateThenContinueLoading());
#endif
    }

    private IEnumerator CheckUpdateThenContinueLoading()
    {
        if (checking || updateCheckComplete)
            yield break;

        checking = true;
        var infoOperation = appUpdateManager.GetAppUpdateInfo();
        yield return infoOperation;

        if (infoOperation.Error != AppUpdateErrorCode.NoError)
        {
            Debug.LogWarning("GetAppUpdateInfo failed: " + infoOperation.Error);
            checking = false;
            yield return new WaitForSecondsRealtime(retryDelaySeconds);
            StartCoroutine(CheckUpdateThenContinueLoading());
            yield break;
        }

        AppUpdateInfo info = infoOperation.GetResult();
        bool updateAvailable = info.UpdateAvailability == UpdateAvailability.UpdateAvailable;
        bool immediateUpdateInProgress = info.UpdateAvailability == UpdateAvailability.DeveloperTriggeredUpdateInProgress;
        if (!updateAvailable && !immediateUpdateInProgress)
        {
            checking = false;
            MarkUpdateCheckComplete();
            yield break;
        }
        var options = AppUpdateOptions.ImmediateAppUpdateOptions();
        var updateOperation = appUpdateManager.StartUpdate(info, options);
        yield return updateOperation;
        Debug.Log("Immediate update returned. Status: " +updateOperation.Status + ", error: " + updateOperation.Error);
        // Immediate update usually restarts the app. On restart, this Loading
        // scene checks again. If the update was cancelled or failed, remain here
        // and retry; do not signal completion.
        checking = false;
        yield return new WaitForSecondsRealtime(retryDelaySeconds);
        StartCoroutine(CheckUpdateThenContinueLoading());
    }

    private void MarkUpdateCheckComplete()
    {
        if (updateCheckComplete) return;
        updateCheckComplete = true;
        Debug.Log("Update check complete. Loading scene may continue.");
        onUpdateCheckCompleted?.Invoke();
    }

}
