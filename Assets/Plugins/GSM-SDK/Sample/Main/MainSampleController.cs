using GSM;
using GSM.Analytics;
using GSM.Apps;
using GSM.Core;
using GSM.Models.Mediations;
using GSM.Users;
using Newtonsoft.Json;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainSampleController : MonoBehaviour
{
    public MainGameUI gameUI;
    private void Awake()
    {
        PlayerPrefs.DeleteKey("GSMTotalTimePlay");
        PlayerPrefs.DeleteKey("is_first_session_time");
        PlayerPrefs.DeleteKey("GSMSessionTime");
        SetGSMEventHandler();

    }
    private void OnLoginSuccess()
    {
        gameUI.txtLoginStatus.text = "GSM Logged";
        GSMUser.GetProperties(data =>
        {
            //Debug.Log($"User Name: {data.name}");
            //Debug.Log($"User Avatar: {data.avatar}");
            //Debug.Log($"iapCount: {data.iapCount}");
            //Debug.Log($"iapRevenue: {data.iapRevenue}");
            //Debug.Log($"maxIAP: {data.maxIAP}");
            //Debug.Log($"avgIAP: {data.avgIAP}");

            if (data.data != null)
            {
                gameUI.txtIAPRevenue.text = JsonConvert.SerializeObject(data.data);
            }
        }, (statusCode, error) =>
        {
            Debug.LogError($"GSMUser.GetProperties error: {error}");
        });
        string dictData = JsonConvert.SerializeObject(new Dictionary<string, object>() { { "house", 1 }, { "leaf", 2 }, { "stone", 10 } });
        GSMAnalytics.LogUserData("map_1", dictData);
        GSMStorage.SetData(dictData);
        GSMStorage.GetDataAll((dataJson) =>
        {

        });
    }

    void Start()
    {

        SetButtonClickEvent();
        GSMCore.Instance.SetFunctionGetAdjustId(() => "gsmiduser");
        //GetGSMConfig();
    }

    private void GSMCore_OnGetConfig(GSM.Models.ConfigResponse configResponse)
    {
        Debug.Log("Environment: " + configResponse.environment);
    }

    private void SetGSMEventHandler()
    {
        GSMCore.OnLoginSuccess += OnLoginSuccess;
        GSMCore.OnApiError += Instance_OnApiError;

    }

    private void Instance_OnApiError(string apiUrl, long statusCode, string error)
    {
        Debug.LogError($"apiUrl: {apiUrl} - {statusCode}");
        Debug.LogError($"error: {error}");
    }

    private void SetButtonClickEvent()
    {
        gameUI.btnAdsInhouse.onClick.AddListener(BtnAdsInhouseClick);
        gameUI.btnLeaderboard.onClick.AddListener(BtnLeaderboardClick);
        gameUI.btnNotification.onClick.AddListener(BtnTestNotificationClick);
    }
    private void GetGSMConfig()
    {
        GSM.Core.GSMCore.Instance.GetConfig(response =>
        {
#if UNITY_EDITOR
            //Mặc định Editor là Development
            GSMCore.Instance.SetEnvironment(Environment.Development);
#else
            //Khởi tạo GSM SDK với environment được config từ trên server
            GSMCore.Instance.SetEnvironment(response.environment);
#endif
            var loginInfo = GSMCore.Instance.GetLoginInfo();
            gameUI.txtDeviceId.text = $"DeviceId: " + loginInfo.deviceId;
            gameUI.txtOS.text = $"OS: " + loginInfo.os;
            gameUI.txtVersion.text = $"Version: " + loginInfo.version;
            gameUI.txtPackageName.text = $"PackageName: " + loginInfo.pkName;
            gameUI.txtSdkVersion.text = $"SdkVersion: " + loginInfo.sdkVersion;
            //string data=response.data;
            //Xử lý logic cho data nếu có từ trên server trả về   
            CheckUpdate();
        });
    }
    public void CheckUpdate()
    {
        GSMApp.GetUpdate("en", (data) =>
        {
            string link = data.link; //Chuyển đến link update
            string version = data.version; //Hiển thị version cần update
            string message = data.message; //Hiển thị nội dung với message
            if (data.forceUpdate == 1)
            {
                //Xử lý bắt buộc game phải update app.
                gameUI.txtUpdateMessage.text = $"Force: " + message;
            }
            else if (data.forceUpdate == 0)
            {
                //Xử lý game có thể bỏ qua không cần update
                gameUI.txtUpdateMessage.text = $"Not Force: " + message;
            }
            InitGSM();
        }, () =>
        {
            //Xử lý vào màn hình game khi không có yêu cầu update
            gameUI.txtUpdateMessage.text = $"Nothing Update";
            InitGSM();
        }, (statusCode, error) =>
        {
            Debug.LogError(error);
            gameUI.txtUpdateMessage.text = $"Get Update Error: " + error;
            InitGSM();
        });
    }
    private void InitGSM()
    {

        GSMCore.Instance.SetUserClassify("userA");
        GSMCore.Instance.Init();
    }
    private void BtnAdsInhouseClick()
    {
        SceneManager.LoadScene("SampleAdsScene");
    }
    private void BtnLeaderboardClick()
    {
        SceneManager.LoadScene("LeaderBoardScene");
    }
    private void BtnTestNotificationClick()
    {
        SceneManager.LoadScene("TestNotification");
    }
}
