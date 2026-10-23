using GSM.Models;
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
namespace GSM.Ads
{
    public class GSMInterstitialAds : MonoBehaviour
    {
        private GSMAdsData adsData;
        [SerializeField] private RawImage adsImage;
        [SerializeField] GameObject closeBtn;
        [SerializeField] Text countDownText;
        [SerializeField] Image countDownCircle;
        private float eslapseTime = 0, waitTime = 5;
        public System.Action onClose;
        public System.Action<GSMAdsData> onClickAd, onCloseAd;
        public void Spawn(GSMAdsData adsData, System.Action onClose, System.Action<GSMAdsData> onClickAdCallback = null, System.Action<GSMAdsData> onCloseAdCallback = null)
        {
            GameObject go = Instantiate(gameObject);
            DontDestroyOnLoad(go);
            go.GetComponent<GSMInterstitialAds>().Init(adsData, onClose, onClickAdCallback, onCloseAdCallback);
        }
        public void Init(GSMAdsData adsData, System.Action onClose, System.Action<GSMAdsData> onClickAdCallback = null, System.Action<GSMAdsData> onCloseAdCallback = null)
        {
            this.adsData = adsData;
            this.onClose = onClose;
            this.onClickAd = onClickAdCallback;
            this.onCloseAd = onCloseAdCallback;
        }
        void Start()
        {
            if (adsData != null)
            {
                if (File.Exists(adsData.GetAdsPath()))
                {
                    var fileData = File.ReadAllBytes(adsData.GetAdsPath());
                    var tex = new Texture2D(2, 2);
                    tex.LoadImage(fileData);
                    adsImage.texture = tex;
                }
                else adsImage.gameObject.SetActive(false);
            }
            StartCoroutine(DelayEnableBtn());
        }
        IEnumerator DelayEnableBtn()
        {
            var delay = new WaitForSecondsRealtime(1);
            eslapseTime = 0;
            closeBtn.SetActive(false);
            countDownCircle.gameObject.SetActive(true);
            while (eslapseTime < waitTime)
            {
                countDownText.text = Mathf.FloorToInt(waitTime - eslapseTime).ToString();
                countDownCircle.fillAmount = 1 - eslapseTime * 1f / waitTime;
                yield return delay;
                eslapseTime++;
            }
            countDownCircle.gameObject.SetActive(false);
            closeBtn.SetActive(true);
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
            if (onCloseAd != null) onCloseAd(adsData);
            else if (AdInhouseController.Instance != null) AdInhouseController.Instance.OnCLoseAd(adsData);
            
            Destroy(gameObject);
            try
            {
                onClose?.Invoke();
            }
            catch (Exception)
            {
            }
        }
    }
}