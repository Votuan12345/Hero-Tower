using GSM.Analytics;
using GSM.Core;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestEventBatch : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        PlayerPrefs.DeleteAll();
    }

    public void Login()
    {
        GSM.Core.GSMCore.Instance.GetConfig(response =>
        {
#if UNITY_EDITOR
            //Mặc định Editor là Development
            GSMCore.Instance.SetEnvironment(GSM.Core.Environment.Development);
#else
            //Khởi tạo GSM SDK với environment được config từ trên server
            GSMCore.Instance.SetEnvironment(response.environment);
#endif
            GSMCore.Instance.Init();
        });
    }
    public void SendEvent()
    {
        #region Level Log
        //Tracking Level
        GSM.Analytics.GSMAnalytics.LevelLog("1_1_1", GSM.Analytics.LevelTrackingStatus.start, group: "A", userType: "2", subGroup: "");//Khi bắt đầu vào 1 level
        GSM.Analytics.GSMAnalytics.LevelLog("1_1_1", GSM.Analytics.LevelTrackingStatus.win, "A", "2");//Khi win 1 level

        //GSM.Analytics.GSMAnalytics.LevelLog("1_2_1", GSM.Analytics.LevelTrackingStatus.start, group: "A", userType: "2", subGroup: "");//Khi bắt đầu vào 1 level
        //GSM.Analytics.GSMAnalytics.LevelLog("1_2_1", GSM.Analytics.LevelTrackingStatus.win, "A", "2");//Khi win 1 level

        //GSM.Analytics.GSMAnalytics.LevelLog("1_3_1", GSM.Analytics.LevelTrackingStatus.start, group: "A", userType: "2", subGroup: "");//Khi bắt đầu vào 1 level
        //GSM.Analytics.GSMAnalytics.LevelLog("1_3_1", GSM.Analytics.LevelTrackingStatus.win, "A", "2");//Khi win 1 level

        //GSM.Analytics.GSMAnalytics.LevelLog("1_4_1", GSM.Analytics.LevelTrackingStatus.start, group: "A", userType: "2", subGroup: "");//Khi bắt đầu vào 1 level
        //GSM.Analytics.GSMAnalytics.LevelLog("1_4_1", GSM.Analytics.LevelTrackingStatus.win, "A", "2");//Khi win 1 level

        //GSM.Analytics.GSMAnalytics.LevelLog("2_1_1", GSM.Analytics.LevelTrackingStatus.start, group: "A", userType: "2", subGroup: "");//Khi bắt đầu vào 1 level
        //GSM.Analytics.GSMAnalytics.LevelLog("2_1_1", GSM.Analytics.LevelTrackingStatus.win, "A", "2");//Khi win 1 level

        //GSM.Analytics.GSMAnalytics.LevelLog("2_2_1", GSM.Analytics.LevelTrackingStatus.start, group: "A", userType: "2", subGroup: "");//Khi bắt đầu vào 1 level
        //GSM.Analytics.GSMAnalytics.LevelLog("2_2_1", GSM.Analytics.LevelTrackingStatus.lose, "A", "2");//Khi win 1 level

        #endregion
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

        //#endregion
        //#region Resource Log
        ////Spend Gem        
        //GSM.Analytics.GSMAnalytics.ResourceLog("1_1_1", GSM.Analytics.FlowType.spend, "gem", "map_1", "buy_item_t_01", 5, "A", "2");

        ////Earn Gem        
        //GSM.Analytics.GSMAnalytics.ResourceLog("1_2_1", GSM.Analytics.FlowType.earn, "gem", "map_1", "ads_relax", 5, "A", "2");

        ////Spend Energy        
        //GSM.Analytics.GSMAnalytics.ResourceLog("1_3_1", GSM.Analytics.FlowType.spend, "energy", "map_1", "r_04", 6, "A", "2");

        ////Earn Energy        
        //GSM.Analytics.GSMAnalytics.ResourceLog("1_4_1", GSM.Analytics.FlowType.earn, "energy", "map_1", "r_46", 50, "A", "2");

        ////Spend Coin        
        //GSM.Analytics.GSMAnalytics.ResourceLog("1_5_1", GSM.Analytics.FlowType.spend, "coin", "map_1", "decoration_d_03", 200, "A", "2");

        ////Earn Coin        
        //GSM.Analytics.GSMAnalytics.ResourceLog("1_6_1", GSM.Analytics.FlowType.earn, "coin", "map_1", "b_2", 20, "A", "2");
        //#endregion
        //#region Ads Log
        ////Ad impression Log        
        //GSM.Analytics.GSMAnalytics.AdImpressionLog("1_1_1", GSM.Analytics.AdPlatform.Ironsource, "facebook", "rewarded_video", 0.018829, "A", "2");

        ////Ads Log
        //GSM.Analytics.GSMAnalytics.AdsLog("1_1_1", GSM.Analytics.AdType.videoReward, "pearl_gem", "A", "2", GSM.Analytics.AdActionType.show);
        //GSM.Analytics.GSMAnalytics.AdsLog("1_2_1", GSM.Analytics.AdType.videoReward, "pearl_gem", "A", "2", GSM.Analytics.AdActionType.click);
        //GSM.Analytics.GSMAnalytics.AdsLog("1_3_1", GSM.Analytics.AdType.videoReward, "pearl_gem", "A", "2", GSM.Analytics.AdActionType.view);
        //#endregion
        //#region Funnel Log
        //GSM.Analytics.GSMAnalytics.FunnelLog("tutorial_funnel", 1, "step 1", "A");
        //GSM.Analytics.GSMAnalytics.FunnelLog("tutorial_funnel", 2, "step 2", "A");
        //GSM.Analytics.GSMAnalytics.FunnelLog("tutorial_funnel", 3, "step 3", "A");
        //GSM.Analytics.GSMAnalytics.FunnelLog("tutorial_funnel", 4, "step 4", "A");
        //GSM.Analytics.GSMAnalytics.FunnelLog("tutorial_funnel", 5, "step 5", "A");
        //GSM.Analytics.GSMAnalytics.FunnelLog("tutorial_funnel", 6, "step 6", "A");
        //#endregion
    }

}
