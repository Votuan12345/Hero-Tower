using GSM.Models;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
namespace GSM.Ads
{
    public class GSMAdsIcon : MonoBehaviour
    {
        private GSMAdsData adsData;
        [SerializeField] private RawImage adsImage;
        [SerializeField] GameObject iconBackground;
        public int delay = 10;
        public System.Func<GSMAdsType, GSMAdsData> requestGetAdsData;
        public System.Action requestLoadAd;
        public System.Action<System.Action<GSMAdsData>> requestShowAd;
        public System.Action<GSMAdsData> onClickAd;

        IEnumerator Start()
        {
            iconBackground.SetActive(false);
            yield return new WaitForSecondsRealtime(delay);//wait for in house ads to init
            
            // Delegate fallback pattern
            var getAdsData = requestGetAdsData ?? ((type) => AdInhouseController.Instance?.GetAdsData(type));
            var loadIconAd = requestLoadAd ?? (() => AdInhouseController.Instance?.LoadIconAd());
            var showIconAd = requestShowAd ?? ((action) => AdInhouseController.Instance?.OnShowIconAd(action));
            
            if (getAdsData != null)
            {
                adsData = getAdsData(GSMAdsType.Icon);
                if (adsData == null)
                {
                    iconBackground.SetActive(false);
                    loadIconAd?.Invoke();
                    yield break;
                }
                showIconAd?.Invoke(data =>
                {
                    if (data != null && data.IsAdsAvaiable())
                    {
                        var fileData = File.ReadAllBytes(data.GetAdsPath());
                        var tex = new Texture2D(2, 2);
                        tex.LoadImage(fileData);
                        adsImage.texture = tex;
                        iconBackground.SetActive(true);
                    }
                    else
                        iconBackground.SetActive(false);
                });
            }


        }
        public void OnClickAds()
        {
            if (adsData == null) return;
            GSMAds.ActionAds(ActionAdsData.AdsActionType.Click, (int)adsData.type, adsData.id);
            Application.OpenURL(adsData.urlRedirect);
            
            if (onClickAd != null) onClickAd(adsData);
            else if (AdInhouseController.Instance != null) AdInhouseController.Instance.OnClickAd(adsData);
        }
    }
}