using System;
using System.Collections;
using UnityEngine;
using GSM.Models;
using GSM.Core;
using GSM.Users;
using TMPro;
using UnityEngine.UI;
using Newtonsoft.Json;
using GSM.Apps;
using GSM.Analytics;


#if UNITY_EDITOR
using UnityEditor;
#endif
public class CustomObject
{
    public string address { get; set; }
    public int age { get; set; }
    public DateTime birthDay { get; set; }
    public bool isMale { get; set; }
    public long updateTime { get; set; }
    public int[] progress { get; set; }
}
public class GSMSample : MonoBehaviour
{
    int score = 700;
    [SerializeField] TMP_Text txtStatus;
    [SerializeField] TMP_Text txtErrorMessage;
    [SerializeField] Text txtNewTonSoftStatus;
    [SerializeField] TMP_Text txtKeyHashStatus;
    private void Awake()
    {

        GSMCore.OnLoginSuccess += () =>
        {
            string deviceId = GSMCore.Instance.GetLoginInfo().deviceId;
            txtStatus.SetText($"Login Success: {deviceId}");
            if (GSMCore.Instance.GetInstallDate() != null)
            {
                Debug.Log($"installDate: {GSMCore.Instance.GetInstallDate()}");
            }
            Sample();
        };
        GSMCore.OnGetConfig += GSMCore_OnGetConfig;
        GSMCore.OnApiError += (url, status, error) =>
        {
            //Debug.LogError(error);
            txtErrorMessage.SetText(error);
        };
        GSM.Core.GSMCore.OnMaintain += (error) =>
        {
            Debug.Log("Main tain: " + error);

        };
        Debug.Log($"Platform: {Application.platform}");
#if UNITY_EDITOR
        EditorApplication.playModeStateChanged += LogPlayModeState;

        static void LogPlayModeState(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                GSM.Core.GSMCore.Instance.SendMessage("OnApplicationPause", true);
            }
        }
#endif
    }

    private void GSMCore_OnGetConfig(ConfigResponse configResponse)
    {
        GSMApp.CheckKeyhash((response) =>
        {
            Debug.Log(JsonConvert.SerializeObject(response));
            txtKeyHashStatus.text = "Keyhash: " + response.isValid.ToString();
        }, (statusCode, error) =>
        {
            Debug.Log($"Check Keyhash Error: {error}");
        });
    }

    // Start is called before the first frame update
    IEnumerator Start()
    {

        GSMSettings gsmSettings = GSMSettings.LoadSettings();
        var maxBannerUnit = gsmSettings.GetMAXAdUnit("banner1");
        if (maxBannerUnit != null)
        {
            Debug.Log("maxBannerUnit: " + maxBannerUnit.adUnitId);
        }
        var maxBannerUnit2 = gsmSettings.GetMAXAdUnit("banner2");
        if (maxBannerUnit2 != null)
        {
            Debug.Log("maxBannerUnit2: " + maxBannerUnit2.adUnitId);
        }
        //        GSM.Core.GSMCore.Instance.GetConfig(response =>
        //        {
        //#if UNITY_EDITOR
        //            //Mặc định Editor là Development
        //            GSMCore.Instance.SetEnvironment(GSM.Core.Environment.Development);
        //#else
        //                    //Khởi tạo GSM SDK với environment được config từ trên server
        //                    GSMCore.Instance.SetEnvironment(response.environment);
        //#endif
        //            GSMCore.Instance.SetUserClassify("userA");
        //            GSMCore.Instance.Init();
        //        });

        yield return 1;
    }
    private IEnumerator IEDelay()
    {
        yield return new WaitForSeconds(1);
        GSMUser.SetUserProperties(new Property(PropertyPreset.receiveData, ""));
    }
    private void Sample()
    {
        GSMNotificationData.ClaimNotificationData("68d5fcaf7f2bbe1dccbb4fb2", (item) =>
        {

        }, (statusCode, error) =>
        {

        });
        GSMNotificationData.ClaimNotificationDatas(new string[] { "68d60cbd7f2bbe1dccbd7147", "68d60cbd7f2bbe1dccbd7149", "68d5fcaf7f2bbe1dccbb4fb2" }, (items) =>
        {

        }, (statusCode, error) =>
        {

        });
        #region Set Properties
        //GSM.Users.GSMUser.SetUserProperties(new GSM.Models.Property[]
        //{
        //    new GSM.Models.Property(GSM.Models.PropertyPreset.name, "Sample"),
        //    new GSM.Models.Property(GSM.Models.PropertyPreset.avatar, "1"),
        //    new GSM.Models.Property(GSM.Models.PropertyPreset.facebookId, ""),
        //    new GSM.Models.Property(GSM.Models.PropertyPreset.email, "tuyennv@cscmobi.com"),
        //    new GSM.Models.Property(GSM.Models.PropertyPreset.firebaseId, "TslbnCoZ0DRzqEjxNRwSpqkFp0B2"),
        //    new GSM.Models.Property(GSM.Models.PropertyPreset.lang, "vi"),
        //    new GSM.Models.Property(GSM.Models.PropertyPreset.userType, "2"),
        //    new GSM.Models.Property(GSM.Models.PropertyPreset.scene, "MAP_1"),
        //    new GSM.Models.Property(GSM.Models.PropertyPreset.deviceName, "Iphone 12 Pro Max"),
        //    new GSM.Models.Property(GSM.Models.PropertyPreset.fcmToken, "ft_NRfpQT1eeZGxHRYTzBc:APA91bHdOglXL5WMG2rAQgz-lntf32f1N2I25XnyfvLu8ZVdHQGTVUn9GC7GnQ0adRURWynosPv7WDfyCq3_MMiMD04q-CYlV0A2nOayEIVXROv6Ny91rvGCCGIou2gbVEVhGOn4JN87"),

        //    //new GSM.Models.Property(GSM.Models.PropertyPreset.data, new Dictionary<string, object>()
        //    //    {
        //    //        {"address","Tam Thuan, Phuc tho, Ha noi" },
        //    //        {"age",33 },
        //    //        {"birthDay",new DateTime(1990,12,1) },
        //    //        {"isMale",true },
        //    //        {"updateTime",DateTime.Now.Ticks },
        //    //        { "progress",new int[]{1,2,3,4,5,6,7,8,9,10 } }
        //    //    }
        //    //),
        //    //new GSM.Models.Property(GSM.Models.PropertyPreset.data, new
        //    //{
        //    //    address="Tam Thuan, Phuc tho, Ha noi",
        //    //    age=33,
        //    //    birthDay=new DateTime(1990,12,1),
        //    //    isMale=true,
        //    //    updateTime=DateTime.Now.Ticks,
        //    //    progress=new int[]{1,2,3,4,5,6,7,8,9,10 }
        //    //}),
        //});
        //GSMUser.GetProperties(new PropertyPreset[]
        //{
        //    PropertyPreset.name
        //}, (json) =>
        //{
        //    Debug.Log($"User Properties: {json}");
        //    //Biến đổi từ json sang Dictionary để xử lý
        //    var dict = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
        //    string name = dict["name"].ToString();
        //    Debug.Log($"name: {name}");
        //});
        //GSMUser.GetProperties(new PropertyPreset[] {
        //    PropertyPreset.name,
        //    PropertyPreset.avatar,
        //    PropertyPreset.facebookId,
        //    PropertyPreset.email,
        //    PropertyPreset.scene,
        //}, (data) =>
        //{
        //    Debug.Log($"User Properties: {data}");
        //});
        #endregion
        //#region Level Log
        ////Tracking Level
        GSM.Analytics.GSMAnalytics.LevelLog("1_1_1", GSM.Analytics.LevelTrackingStatus.start, group: "A", userType: "2", subGroup: "");//Khi bắt đầu vào 1 level
        GSM.Analytics.GSMAnalytics.LevelLog("1_1_1", GSM.Analytics.LevelTrackingStatus.win, "A", "2");//Khi win 1 level

        GSM.Analytics.GSMAnalytics.LevelLog("1_2_1", GSM.Analytics.LevelTrackingStatus.start, group: "A", userType: "2", subGroup: "");//Khi bắt đầu vào 1 level
        GSM.Analytics.GSMAnalytics.LevelLog("1_2_1", GSM.Analytics.LevelTrackingStatus.win, "A", "2");//Khi win 1 level

        //GSM.Analytics.GSMAnalytics.LevelLog("1_3_1", GSM.Analytics.LevelTrackingStatus.start, group: "A", userType: "2", subGroup: "");//Khi bắt đầu vào 1 level
        //GSM.Analytics.GSMAnalytics.LevelLog("1_3_1", GSM.Analytics.LevelTrackingStatus.win, "A", "2");//Khi win 1 level

        //GSM.Analytics.GSMAnalytics.LevelLog("1_4_1", GSM.Analytics.LevelTrackingStatus.start, group: "A", userType: "2", subGroup: "");//Khi bắt đầu vào 1 level
        //GSM.Analytics.GSMAnalytics.LevelLog("1_4_1", GSM.Analytics.LevelTrackingStatus.win, "A", "2");//Khi win 1 level

        //GSM.Analytics.GSMAnalytics.LevelLog("2_1_1", GSM.Analytics.LevelTrackingStatus.start, group: "A", userType: "2", subGroup: "");//Khi bắt đầu vào 1 level
        //GSM.Analytics.GSMAnalytics.LevelLog("2_1_1", GSM.Analytics.LevelTrackingStatus.win, "A", "2");//Khi win 1 level

        //GSM.Analytics.GSMAnalytics.LevelLog("2_2_1", GSM.Analytics.LevelTrackingStatus.start, group: "A", userType: "2", subGroup: "");//Khi bắt đầu vào 1 level
        //GSM.Analytics.GSMAnalytics.LevelLog("2_2_1", GSM.Analytics.LevelTrackingStatus.lose, "A", "2");//Khi win 1 level

        //#endregion
        //#region Level Log For MiniGame
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_1_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_1_1", GSM.Analytics.LevelTrackingStatus.win);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_1_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_1_1", GSM.Analytics.LevelTrackingStatus.lose);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_1_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_1_1", GSM.Analytics.LevelTrackingStatus.quit);

        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_2_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_2_1", GSM.Analytics.LevelTrackingStatus.win);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_2_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_2_1", GSM.Analytics.LevelTrackingStatus.lose);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_2_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_2_1", GSM.Analytics.LevelTrackingStatus.quit);

        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_3_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_3_1", GSM.Analytics.LevelTrackingStatus.win);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_3_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_3_1", GSM.Analytics.LevelTrackingStatus.lose);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_3_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_3_1", GSM.Analytics.LevelTrackingStatus.quit);

        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_4_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_4_1", GSM.Analytics.LevelTrackingStatus.win);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_4_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_4_1", GSM.Analytics.LevelTrackingStatus.lose);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_4_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_4_1", GSM.Analytics.LevelTrackingStatus.quit);

        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_1", GSM.Analytics.LevelTrackingStatus.win);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_1", GSM.Analytics.LevelTrackingStatus.lose);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_1", GSM.Analytics.LevelTrackingStatus.quit);

        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_2", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_2", GSM.Analytics.LevelTrackingStatus.win);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_2", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_2", GSM.Analytics.LevelTrackingStatus.lose);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_2", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_2", GSM.Analytics.LevelTrackingStatus.quit);

        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_3", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_3", GSM.Analytics.LevelTrackingStatus.win);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_3", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_3", GSM.Analytics.LevelTrackingStatus.lose);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_3", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "1_5_3", GSM.Analytics.LevelTrackingStatus.quit);

        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_1_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_1_1", GSM.Analytics.LevelTrackingStatus.win);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_1_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_1_1", GSM.Analytics.LevelTrackingStatus.lose);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_1_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_1_1", GSM.Analytics.LevelTrackingStatus.quit);

        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_2_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_2_1", GSM.Analytics.LevelTrackingStatus.win);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_2_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_2_1", GSM.Analytics.LevelTrackingStatus.lose);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_2_1", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_2_1", GSM.Analytics.LevelTrackingStatus.quit);

        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_2_2", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_2_2", GSM.Analytics.LevelTrackingStatus.win);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_2_2", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_2_2", GSM.Analytics.LevelTrackingStatus.lose);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_2_2", GSM.Analytics.LevelTrackingStatus.start);
        //GSM.Analytics.GSMAnalytics.LevelLogForMiniGame("miniGame1", "2_2_2", GSM.Analytics.LevelTrackingStatus.quit);


        //#endregion
        //#region Task/Quest Log
        ////Tracking Task/Quest
        //GSM.Analytics.GSMAnalytics.TaskQuestLog("3", "q_1", 1, GSM.Analytics.TaskQuestStatus.start, group: "A", userType: "2"); //Khi bắt đầu 1 task/quest
        //GSM.Analytics.GSMAnalytics.TaskQuestLog("3", "q_1", 1, GSM.Analytics.TaskQuestStatus.candone, group: "A", userType: "2"); //Khi task/quest có thể hoàn thành thì client gửi trạng thái này
        //GSM.Analytics.GSMAnalytics.TaskQuestLog("3", "q_1", 1, GSM.Analytics.TaskQuestStatus.done, 240, "A", "2"); //Khi hoàn thành task/quest

        //GSM.Analytics.GSMAnalytics.TaskQuestLog("3", "q_1", 2, GSM.Analytics.TaskQuestStatus.start, group: "A", userType: "2"); //Khi bắt đầu 1 task/quest
        //GSM.Analytics.GSMAnalytics.TaskQuestLog("3", "q_1", 2, GSM.Analytics.TaskQuestStatus.candone, group: "A", userType: "2"); //Khi task/quest có thể hoàn thành thì client gửi trạng thái này
        //GSM.Analytics.GSMAnalytics.TaskQuestLog("3", "q_1", 2, GSM.Analytics.TaskQuestStatus.done, 500, "A", "2"); //Khi hoàn thành task/quest


        //#region Time
        //GSM.Utilities.GSMTime.GetUTCTime(time => { print("Time: " + time); });
        //#endregion
        //#region Gift code
        //GSM.Validator.ValidatorGiftCode.RedeemGiftCode("test2", response => Debug.Log("Gift code result: \n" + response), error => Debug.LogException(new Exception(error)));
        ////GSM.Validator.ValidatorGiftCode.RedeemGiftCode("test1", response => Debug.Log("Gift code result: \n" + response), error => Debug.LogError(error));
        ////GSM.Validator.ValidatorGiftCode.RedeemGiftCode("test1", response => Debug.Log("Gift code result: \n" + response), error => Debug.LogError(error));
        ////GSM.Validator.ValidatorGiftCode.RedeemGiftCode("testabc", response => Debug.Log("Gift code result: \n" + response), error => Debug.LogError(error));
        ////GSM.Validator.ValidatorGiftCode.RedeemGiftCode("gift5", response => Debug.Log("Gift code result: \n" + response), error => Debug.LogError(error));
        //#endregion
        //#region Validate IAP
        //string targetLevel = "3"; // là Level mục tiêu mà user muốn vượt qua
        //string productId = "com.cscmobi.cana.islands.tier2";
        //string purchaseToken = "bonlghknnoigpaegpeamnppf.AO-J1OzxViPPvXq9ZnZWF6w0DsHBCkRKkMibnrC2aOZwUC4lKvtURI4CPC_myA0C_Rpz4dRhbaNEMS2Pw2spYKdwNjWQWeiZKwNPuNtNyknKwg0KrQrRJKk";
        //string productName = "piggy_bank";
        //string group = "";
        //string subGroup = "";
        //string userType = "2";
        //string adid = null;
        //GSM.Validator.Inapp.InappData data = new GSM.Validator.Inapp.InappData(targetLevel, productId, purchaseToken, productName, group, userType, adid);

        //GSM.Validator.Inapp.Check(data, () => Debug.Log("Valid purchase"), () =>
        //{
        //    Debug.LogError("Invalid purchase");
        //});
        //#endregion
        //#region MailBox
        ////Active trigger point
        //GSMMailBox.ActivatedTriggerPoint("level7", () =>
        //{
        //    Debug.Log("Active TriggerPoint level7 success");
        //}, (statusCode, error) =>
        //{
        //    Debug.Log("Active TriggerPoint level7 false");
        //});
        ////Lấy số lượng mail
        //GSMMailBox.GetMailCount((count) =>
        //{
        //    Debug.Log($"Mail Count: {count}");

        //});
        ////Lấy số lượng mail
        //GSMMailBox.GetMailNumber((info) =>
        //{
        //    int normal = info.Normal;
        //    int reward = info.Reward;
        //    int openlink = info.OpenLink;
        //    int total = info.Total;
        //    Debug.Log($"Mail Reward: {reward}");
        //});
        ////Lấy chi tiết danh sách mail
        //GSMMailBox.GetMails(results =>
        //{
        //    foreach (var mail in results)
        //    {
        //        Debug.Log(JsonUtility.ToJson(mail));
        //        //Đánh dấu đọc mail
        //        GSMMailBox.ReadMail(mail.id, () =>
        //        {
        //            //xử lý khi đọc mail thành công
        //            Debug.Log($"Read mail '{mail.title}' success");
        //        }, (statusCode, error) =>
        //        {
        //            //xử lý khi đọc mail lỗi
        //            Debug.LogWarning($"Read mail '{mail.title}' error");
        //        });
        //        if (mail.type == MailContentType.Input && !mail.used)
        //        {
        //            GSMMailBox.SubmitInput(mail.id, "tuyennv@cscmobi.com", () =>
        //            {
        //                Debug.Log("Submit Email success");
        //            }, (statusCode, error) =>
        //            {

        //            });
        //        }
        //    }
        //}, LanguageCode.vi);

        //#endregion
        //#region Invite
        //GSMUser.GetInviteCount(inviteCount =>
        //{
        //    Debug.Log($"Inivte Count: {inviteCount}");
        //});

        //#endregion
        //#region Sendy
        ////GSMSendy.Subscribe("tuyennv@cscmobi.com", "tuyennv", new Dictionary<string, string>() { { "giftcode", "SUB2023" } }, () =>
        ////{
        ////    Debug.Log("Subscribe Success");
        ////}, (statusCode, error) =>
        ////{
        ////    if (statusCode == (long)StatusCode.Maintain)
        ////    {
        ////        //Xử lý khi có thông báo bảo trì
        ////    }
        ////    Debug.Log("Subscribe fail" + error);
        ////});
        ////GSMSendy.UnSubscribe("tuyennv@cscmobi.com", () =>
        ////{
        ////    Debug.Log("Unsubscribe Success");
        ////}, (statusCode, error) =>
        ////{
        ////    if (statusCode == (long)StatusCode.Maintain)
        ////    {
        ////        //Xử lý khi có thông báo bảo trì
        ////    }
        ////    Debug.Log("Unsubscribe fail" + error);
        ////});
        ////GSMSendy.Delete("tuyennv@cscmobi.com", () =>
        ////{
        ////    Debug.Log("Delete Success ");
        ////}, (statusCode, error) =>
        ////{
        ////    if (statusCode == (long)StatusCode.Maintain)
        ////    {
        ////        //Xử lý khi có thông báo bảo trì
        ////    }
        ////    Debug.Log("Delete fail" + error);
        ////});
        ////GSMSendy.CheckSubscribeStatus("tuyennv@cscmobi.com", status =>
        ////{
        ////    Debug.Log("Status " + status.ToString());
        ////}, (statusCode, error) =>
        ////{
        ////    if (statusCode == (long)StatusCode.Maintain)
        ////    {
        ////        //Xử lý khi có thông báo bảo trì
        ////    }
        ////    Debug.Log("CheckSubscribeStatus fail" + error);
        ////});
        //#endregion
        //#region Leaderboard
        //GSMLeaderboard.UpdateScore(1000, () =>
        //{
        //    Debug.Log("Update Score Leaderboard Success");
        //}, (statusCode, error) =>
        //{
        //    //Xử lý khi có lỗi xảy ra
        //});
        //GSMLeaderboard.GetLeaderBoardGlobal((info) =>
        //{
        //    string username = info.username; //Tên user
        //    string avatar = info.avatar; //avatar của user
        //    long score = info.score; //Số điểm của user
        //    int limit = info.limit; //Số lượng user tối đa được xếp hạng: ví dụ: 10000
        //    int rank = info.rank; //Thứ hạng của user; Nếu rank=-1 tức user có thứ hạng nằm ngoài [limit], ví dụ: 10000+
        //    var leaderboard = info.leaderboard; // Danh sách top 200 user
        //}, (statusCode, error) =>
        //{
        //    //Xử lý khi có lỗi xảy ra
        //});
        //GSMLeaderboard.GetLeaderBoardInCountry((info) =>
        //{
        //    string username = info.username; //Tên user
        //    string avatar = info.avatar; //avatar của user
        //    long score = info.score; //Số điểm của user
        //    int limit = info.limit; //Số lượng user tối đa được xếp hạng: ví dụ: 10000
        //    int rank = info.rank; //Thứ hạng của user; Nếu rank=-1 tức user có thứ hạng nằm ngoài [limit], ví dụ: 10000+
        //    var leaderboard = info.leaderboard; // Danh sách top 200 user
        //}, (statusCode, error) =>
        //{
        //    //Xử lý khi có lỗi xảy ra
        //});
        //GSMLeaderboard.GetLeaderBoardFriend(new List<string>() {"tuyen1","tuyen2" }, (info) =>
        //{
        //    string username = info.username; //Tên user
        //    string avatar = info.avatar; //avatar của user
        //    long score = info.score; //Số điểm của user
        //    int limit = info.limit; //Số lượng user tối đa được xếp hạng: ví dụ: 10000
        //    int rank = info.rank; //Thứ hạng của user; Nếu rank=-1 tức user có thứ hạng nằm ngoài [limit], ví dụ: 10000+
        //    var leaderboard = info.leaderboard; // Danh sách top 200 user
        //}, (statusCode, error) =>
        //{
        //    //Xử lý khi có lỗi xảy ra
        //});
        //#endregion
        //#region Leaderboard
        //GSMLeaderboadSeason.GetActiveEventsData((events) =>
        //{
        //    if (events.Length > 0)
        //    {
        //        var eventObj = events[0];
        //        Debug.Log("Event Leaderboard Season: " + JsonConvert.SerializeObject(eventObj));
        //        GSMLeaderboadSeason.UpdateScore(eventObj.id, 1000, () =>
        //        {
        //            Debug.Log("Update Score Leaderboard Season Success");
        //        }, (statusCode, error) =>
        //        {

        //        });
        //        GSMLeaderboadSeason.GetLeaderBoard(eventObj.id, (info) =>
        //        {
        //            string username = info.username; //Tên user
        //            string avatar = info.avatar; //avatar của user
        //            long score = info.score; //Số điểm của user
        //            int limit = info.limit; //Số lượng user tối đa được xếp hạng: ví dụ: 10000
        //            int rank = info.rank; //Thứ hạng của user; Nếu rank=-1 tức user có thứ hạng nằm ngoài [limit], ví dụ: 10000+
        //            var leaderboard = info.leaderboard; // Danh sách top 200 user
        //        });
        //    }
        //});


        //#endregion
        //#region Counter
        //GSM.Analytics.GSMAnalytics.CounterLog(new CounterItem[] {
        //    new CounterItem("0.Show",1),
        //    new CounterItem("1.Quit",1),
        //    new CounterItem("2.ClickBuy",1),
        //    new CounterItem("3.Success",1),
        //    new CounterItem("4.Failed",1),
        //    new CounterItem("4.0PurchasingUnavailable",5),
        //    new CounterItem("4.1ExistingPurchasePending",2),
        //    new CounterItem("4.2ProductUnavailable",2),
        //    new CounterItem("2.ClickBuy",1)
        //}, "inapp_tracking", "auto", "pigy_bank", "3", "7");
        //#endregion
    }
    public void SendEvent()
    {
        //#endregion
        #region Resource Log
        //Spend Gem        
        GSM.Analytics.GSMAnalytics.ResourceLog("1_1_1", GSM.Analytics.FlowType.spend, "gem", "map_1", "buy_item_t_01", 5, "A", "2");

        //Earn Gem        
        GSM.Analytics.GSMAnalytics.ResourceLog("1_2_1", GSM.Analytics.FlowType.earn, "gem", "map_1", "ads_relax", 5, "A", "2");

        //Spend Energy        
        GSM.Analytics.GSMAnalytics.ResourceLog("1_3_1", GSM.Analytics.FlowType.spend, "energy", "map_1", "r_04", 6, "A", "2");

        //Earn Energy        
        GSM.Analytics.GSMAnalytics.ResourceLog("1_4_1", GSM.Analytics.FlowType.earn, "energy", "map_1", "r_46", 50, "A", "2");

        //Spend Coin        
        GSM.Analytics.GSMAnalytics.ResourceLog("1_5_1", GSM.Analytics.FlowType.spend, "coin", "map_1", "decoration_d_03", 200, "A", "2");

        //Earn Coin        
        GSM.Analytics.GSMAnalytics.ResourceLog("1_6_1", GSM.Analytics.FlowType.earn, "coin", "map_1", "b_2", 20, "A", "2");
        #endregion
        #region Ads Log
        //Ad impression Log

        Debug.Log("Write AdsLog");
        GSM.Analytics.GSMAnalytics.AdImpressionLog("1_1_1", GSM.Analytics.AdPlatform.Ironsource, "facebook", "rewarded_video", 0.018829, "A", "2");

        //Ads Log
        GSM.Analytics.GSMAnalytics.AdsLog("1_1_1", GSM.Analytics.AdType.videoReward, "pearl_gem", "A", "2", GSM.Analytics.AdActionType.show);
        GSM.Analytics.GSMAnalytics.AdsLog("1_2_1", GSM.Analytics.AdType.videoReward, "pearl_gem", "A", "2", GSM.Analytics.AdActionType.click);
        GSM.Analytics.GSMAnalytics.AdsLog("1_3_1", GSM.Analytics.AdType.videoReward, "pearl_gem", "A", "2", GSM.Analytics.AdActionType.view);
        #endregion
        //#region Funnel Log
        //GSM.Analytics.GSMAnalytics.FunnelLog("tutorial_funnel", 1, "step 1", "A");
        //GSM.Analytics.GSMAnalytics.FunnelLog("tutorial_funnel", 2, "step 2", "A");
        //GSM.Analytics.GSMAnalytics.FunnelLog("tutorial_funnel", 3, "step 3", "A");
        //GSM.Analytics.GSMAnalytics.FunnelLog("tutorial_funnel", 4, "step 4", "A");
        //GSM.Analytics.GSMAnalytics.FunnelLog("tutorial_funnel", 5, "step 5", "A");
        //GSM.Analytics.GSMAnalytics.FunnelLog("tutorial_funnel", 6, "step 6", "A");
        //#endregion
    }
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {

            // Event progress
            GSM.Events.GSMEventProgress.UpdateScore("64acb5dec17ff6e545ff099b", score++);
            // Event timeline
            //GSM.Events.GSMEventTimeline.UpdateScore("648abb606bb077eb734a3099", 700);
        }

        else if (Input.GetKeyDown(KeyCode.Backspace))
        {
            GSM.Events.GSMEventProgress.GetEventData("level7", data =>
            {
                Debug.Log($"Event Progress {JsonUtility.ToJson(data)}");
                //GSM.Events.GSMEventProgress.UpdateScoreAndGetLeaderBoard(data.id, 250, response =>
                //{
                //    Debug.Log(GSM.Extension.JsonHelper.ArrayToJsonString(response));
                //});
            });

            GSM.Events.GSMEventTimeline.GetActiveEventsData(20, datas =>
            {
                foreach (GSM.Events.GSMEventTimeline.EventData data in datas)
                {
                    Debug.Log(JsonUtility.ToJson(data));
                    GSM.Events.GSMEventTimeline.UpdateScoreAndGetLeaderBoard(data.id, 250, response =>
                    {
                        Debug.Log(GSM.Extension.JsonHelper.ArrayToJsonString(response));
                    });
                }
            });
        }

        else if (Input.GetKeyDown(KeyCode.Return))
        {
            GSM.Events.GSMEventProgress.GetFinishEvents(data =>
            {
                foreach (GSM.Events.GSMEventProgress.EventFinishedData eventFinish in data)
                {
                    Debug.Log(JsonUtility.ToJson(eventFinish));
                    // Claim an unclaimed event
                    GSM.Events.GSMEventProgress.ClaimReward(eventFinish.id, () =>
                    {
                        Debug.Log("Claim reward succeeded");
                    }, (statusCode, error) =>
                    {
                        Debug.Log("Claim reward failed");
                    });

                    // try claim a claimed event
                    StartCoroutine(DelayRun(() =>
                    {
                        GSM.Events.GSMEventProgress.ClaimReward(eventFinish.id, () =>
                        {
                            Debug.Log("Claim reward succeeded");
                        }, (statusCode, error) =>
                        {
                            Debug.Log("Claim reward failed");
                        });
                    }, 3));
                }
            });
            GSM.Events.GSMEventTimeline.GetFinishEvents(data =>
            {
                foreach (GSM.Events.GSMEventTimeline.EventFinishedData eventFinish in data)
                {
                    Debug.Log(JsonUtility.ToJson(eventFinish));
                    // Claim an unclaimed event
                    GSM.Events.GSMEventTimeline.ClaimReward(eventFinish.id, () =>
                    {
                        Debug.Log("Claim reward succeeded");
                    }, (statusCode, error) =>
                    {
                        Debug.Log("Claim reward failed");
                    });

                    // try claim a claimed event
                    StartCoroutine(DelayRun(() =>
                    {
                        GSM.Events.GSMEventProgress.ClaimReward(eventFinish.id, () =>
                        {
                            Debug.Log("Claim reward succeeded");
                        }, (statusCode, error) =>
                        {
                            Debug.Log("Claim reward failed");
                        });
                    }, 3));
                }
            });
        }
        else if (Input.GetKeyDown(KeyCode.S))
        {
            DurationWatcher.StartWatch("map_1");
        }
        else if (Input.GetKeyDown(KeyCode.E))
        {
            int duration = DurationWatcher.StopWatch("map_1");
            Debug.Log($"Duration: {duration}");
        }
    }

    IEnumerator DelayRun(Action action, float delay)
    {
        yield return new WaitForSeconds(delay);
        action?.Invoke();
    }
    public void CheckNewtonsoft()
    {
        try
        {
            AppInfo appInfo = new AppInfo();
            appInfo.SetAdjustInfo(new AdjustInfo("adjust android key", "production", ""));
            string json = JsonConvert.SerializeObject(appInfo);
            if (!string.IsNullOrEmpty(json))
            {
                txtNewTonSoftStatus.text = "Parser success";
            }
            else
            {
                txtNewTonSoftStatus.text = "Parser fail";
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"CheckNewtonsoft fail: {ex.Message}");
            Debug.LogError($"CheckNewtonsoft fail: {ex.StackTrace}");

            txtNewTonSoftStatus.text = "Parser fail exception";
        }
    }
}
