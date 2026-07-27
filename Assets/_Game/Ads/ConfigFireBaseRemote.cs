using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using Firebase.Extensions;
using System;

public class ConfigFireBaseRemote : MonoBehaviour
{
    Firebase.DependencyStatus dependencyStatus = Firebase.DependencyStatus.UnavailableOther;
    // Start is called before the first frame update
    void Start()
    {
        Invoke("DelayGetData", 2f);
    }

    void DelayGetData()
    {
        FetchDataAsync();
    }

    private int GetTimeShowAds()
    {
        int value = (int)Firebase.RemoteConfig.FirebaseRemoteConfig.DefaultInstance.GetValue("Time_Show_Ads").LongValue;
        if(value == 0)
        {
            value = 45;
        }
        return value;
    }
    
    // private int GetFirstTimeShowAds()
    // {
    //     int value = (int)Firebase.RemoteConfig.FirebaseRemoteConfig.DefaultInstance.GetValue("First_Time_Show_Ads").LongValue;
    //     if(value == 0)
    //     {
    //         value = 90;
    //     }
    //     return value;
    // }
    
    // private bool GetIsShowInterEndTurn()
    // {
    //     bool value = Firebase.RemoteConfig.FirebaseRemoteConfig.DefaultInstance.GetValue("isShowInterEndTurn").BooleanValue;
    //
    //     return value;
    // }

    private bool IsMkt()
    {
        return Firebase.RemoteConfig.FirebaseRemoteConfig.DefaultInstance.GetValue("isMkt").BooleanValue;
    }

    public Task FetchDataAsync()
    {
        Debug.Log("Fetching data...");
        System.Threading.Tasks.Task fetchTask =
        Firebase.RemoteConfig.FirebaseRemoteConfig.DefaultInstance.FetchAsync(
            TimeSpan.Zero);
        return fetchTask.ContinueWithOnMainThread(FetchComplete);
    }

    void FetchComplete(Task fetchTask)
    {
        var info = Firebase.RemoteConfig.FirebaseRemoteConfig.DefaultInstance.Info;
        switch (info.LastFetchStatus)
        {
            case Firebase.RemoteConfig.LastFetchStatus.Success:
                Firebase.RemoteConfig.FirebaseRemoteConfig.DefaultInstance.ActivateAsync()
                .ContinueWithOnMainThread(task =>
                {
                    ManagerAds.ins.timeShowAds = GetTimeShowAds();
                   //ManagerAds.ins.firstOpenTime = GetFirstTimeShowAds();
                    ManagerAds.ins.isMarketing = IsMkt();
                    //ManagerAds.ins.isShowInterEndTurn = GetIsShowInterEndTurn();
                    
                    Debug.Log(String.Format("Remote data loaded and ready (last fetch time {0}).",
                                   info.FetchTime));
                });

                break;
            case Firebase.RemoteConfig.LastFetchStatus.Failure:
                switch (info.LastFetchFailureReason)
                {
                    case Firebase.RemoteConfig.FetchFailureReason.Error:
                        Debug.Log("Fetch failed for unknown reason");
                        break;
                    case Firebase.RemoteConfig.FetchFailureReason.Throttled:
                        Debug.Log("Fetch throttled until " + info.ThrottledEndTime);
                        break;
                }
                break;
            case Firebase.RemoteConfig.LastFetchStatus.Pending:
                Debug.Log("Latest Fetch call still pending.");
                break;
        }

        if (fetchTask.IsCanceled)
        {
            Debug.Log("Fetch canceled.");
        }
        else if (fetchTask.IsFaulted)
        {
            Debug.Log("Fetch encountered an error.");
        }
        else if (fetchTask.IsCompleted)
        {
            Debug.Log("Fetch completed successfully!");
        }
    }
}
