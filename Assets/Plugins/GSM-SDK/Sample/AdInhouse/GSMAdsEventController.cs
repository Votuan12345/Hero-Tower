using GSM;
using GSM.Models;
using System;
using UnityEngine;

public class GSMAdsEventController : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        // Đăng ký sự kiện Click vào Ad
        AdInhouseController.OnAdClickEvent += ClickAd;

        // Đăng ký sự kiện Open Ad
        AdInhouseController.OnAdOpenedEvent += OpenAd;

        // Đăng ký sự kiện Close Ad
        AdInhouseController.OnAdCloseEvent += CloseAd;

        // Đăng ký sự kiện Load Ad Fail
        AdInhouseController.OnAdLoadFailEvent += LoadAdFail;

        // Đăng ký sự kiện Open Ad Fail
        AdInhouseController.OnAdOpenFailEvent += OpenAdFail;
    }

    void OpenAd(GSMAdsData adsData)
    {
        Debug.Log($"Opened Ad: {JsonUtility.ToJson(adsData)}");
    }
    void CloseAd(GSMAdsData adsData)
    {
        Debug.Log($"Close Ad: {JsonUtility.ToJson(adsData)}");
    }
    void ClickAd(GSMAdsData adsData)
    {
        Debug.Log($"Click Ad: {JsonUtility.ToJson(adsData)}");
    }
    void LoadAdFail(Exception exception)
    {
        Debug.LogException(exception);
    }
    void OpenAdFail(GSMAdsData adsData, Exception exception)
    {
        Debug.LogError($"Open Ad {adsData.fileName} fail: {exception.Message}");
    }
}
