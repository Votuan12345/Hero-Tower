using GSM.Models;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
namespace GSM.Ads
{
    public class GSMVideoAds : MonoBehaviour
    {
        private GSMAdsData adsData;
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField] private GameObject closeBtn, installBtn;
        [SerializeField] private Text countDownText;
        [SerializeField] private Image countDownCircle;
        private RenderTexture renderTexture;
        public System.Action onClose, onUserEarnedReward;
        public System.Action<GSMAdsData> onClickAd, onCloseAd;
        float eslapseTime = 0, waitTime = 15;
        private int width = 1920;
        private int height = 1080;
        public void Spawn(GSMAdsData element, System.Action onUserEarnedReward, System.Action onClose, System.Action<GSMAdsData> onClickAdCallback = null, System.Action<GSMAdsData> onCloseAdCallback = null)
        {
            GameObject go = Instantiate(gameObject);
            DontDestroyOnLoad(go);
            go.GetComponent<GSMVideoAds>().Init(element, onUserEarnedReward, onClose, onClickAdCallback, onCloseAdCallback);
        }
        void Start()
        {
            if (adsData != null)
            {
                if (File.Exists(adsData.GetAdsPath()))
                {
                    videoPlayer.url = adsData.GetAdsPath();
                    renderTexture = new RenderTexture(width, height, 1);
                    videoPlayer.GetComponent<RawImage>().texture = renderTexture;
                    videoPlayer.targetTexture = renderTexture;
                }
            }

            StartCoroutine(DelayEnableBtn());
        }
        public void Init(GSMAdsData element, System.Action onUserEarnedReward, System.Action onClose, System.Action<GSMAdsData> onClickAdCallback = null, System.Action<GSMAdsData> onCloseAdCallback = null)
        {
            this.adsData = element;
            this.onUserEarnedReward = onUserEarnedReward;
            this.onClose = onClose;
            this.onClickAd = onClickAdCallback;
            this.onCloseAd = onCloseAdCallback;
        }
        private IEnumerator DelayEnableBtn()
        {
            var delay = new WaitForSecondsRealtime(1);
            eslapseTime = 0;
            closeBtn.SetActive(false);
            while (eslapseTime < waitTime)
            {
                countDownText.text = (waitTime - eslapseTime).ToString();
                countDownCircle.fillAmount = 1 - eslapseTime * 1f / waitTime;
                yield return delay;
                eslapseTime++;
            }
            countDownCircle.gameObject.SetActive(false);
            closeBtn.SetActive(true);
            installBtn.SetActive(true);
            try
            {
                onUserEarnedReward?.Invoke();
            }
            catch (System.Exception)
            {

            }
        }
        public void OnClickAds()
        {
            if (adsData == null) return;
            GSMAds.ActionAds(ActionAdsData.AdsActionType.Click, (int)adsData.type, adsData.id);
            if (onClickAd != null) onClickAd(adsData);
            else if (AdInhouseController.Instance != null) AdInhouseController.Instance.OnClickAd(adsData);
        }
        public void OnClickClose()
        {
            Destroy(renderTexture);
            Destroy(gameObject);
            if (onCloseAd != null) onCloseAd(adsData);
            else if (AdInhouseController.Instance != null) AdInhouseController.Instance.OnCLoseAd(adsData);
            
            try
            {
                onClose?.Invoke();
            }
            catch (System.Exception)
            {

            }
        }
    }
}
