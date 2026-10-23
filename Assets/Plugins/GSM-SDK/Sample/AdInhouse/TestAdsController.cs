using GSM.Core;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TestAdsController : MonoBehaviour
{
    public Text textTime;
    // Start is called before the first frame update
    IEnumerator Start()
    {
        var delay = new WaitForSecondsRealtime(1);
        while (true)
        {
            textTime.text = GSMCore.Instance.GetTotalTimePlay().ToString();
            yield return delay;
        }
    }
    public void ShowInterstitial()
    {
        GSMCore.Instance.OnApplicationPause();
        CustomAdsController.Instance.ShowInterstitial(() =>
         {
             // Xử lý khi hoàn thành Ads
             //Ví dụ làm tăng lượt xem, đếm cooldown...
             Debug.Log("Ad Interstitial completed");
         }, () =>
         {
             Debug.Log("Ad Interstitial closed");
             GSMCore.Instance.OnApplicationResume();
             Debug.Log($"CurrentTime: {GSMCore.Instance.GetTotalTimePlay()}");
         });
    }
    public void ShowVideoAds()
    {
        GSMCore.Instance.OnApplicationPause();
        CustomAdsController.Instance.ShowVideoAds(() =>
        {
            // Xử lý khi hoàn thành Ads
            //Ví dụ làm tăng lượt xem, đếm cooldown...
            Debug.Log("User nhan thuong");
        },
        () => {
            Debug.Log("Video Ad closed");
            GSMCore.Instance.OnApplicationResume();
        }
        );
    }
}
