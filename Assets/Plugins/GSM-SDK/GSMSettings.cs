using GSM.Models.Mediations;
using System.Collections.Generic;
using UnityEngine;

namespace GSM.Core
{
    [CreateAssetMenu(fileName = "GSMSettings", menuName = "GSM/GSM Settings")]
    public class GSMSettings : ScriptableObject
    {
        public const string GSM_SETTING_RESOURCE = "GSMSettings";
        public const string PATH = "Assets/Plugins/GSM-SDK/Resources/" + GSM_SETTING_RESOURCE + ".asset";

        [SerializeField] public bool autoInit = true;

        [SerializeField] public string appId = "";
        [Tooltip("Đặt log để in ra console trong quá trình chạy")]
        [SerializeField] public bool logRuntime;
        [SerializeField] public int requestTimeOut = 2;
        [SerializeField] public int backgroundInterval = 5000;
        [SerializeField] public int backgroundIntervalMax = 10000;
        public bool isMaxEnable = false;
        //MAX
        [SerializeField] public List<MAXInfo.MAXAdUnit> androidMAXUnitIds = new List<MAXInfo.MAXAdUnit>();
        [SerializeField] public List<MAXInfo.MAXAdUnit> iosMAXUnitIds = new List<MAXInfo.MAXAdUnit>();
        private Dictionary<string, MAXInfo.MAXAdUnit> dictAndroidMaxUnitIds = new Dictionary<string, MAXInfo.MAXAdUnit>();
        private Dictionary<string, MAXInfo.MAXAdUnit> dictIOSMaxUnitIds = new Dictionary<string, MAXInfo.MAXAdUnit>();
        //Admob
        public bool isAdmobEnable = false;
        //Android
        [SerializeField] public List<AdmobInfo.AdmobAdUnit> androidAdmobUnitIds = new List<AdmobInfo.AdmobAdUnit>();
        private Dictionary<string, AdmobInfo.AdmobAdUnit> dictAndroidAdmobUnitIds = new Dictionary<string, AdmobInfo.AdmobAdUnit>();
        //IOS
        [SerializeField] public List<AdmobInfo.AdmobAdUnit> iosAdmobUnitIds = new List<AdmobInfo.AdmobAdUnit>();
        private Dictionary<string, AdmobInfo.AdmobAdUnit> dictIOSAdmobUnitIds = new Dictionary<string, AdmobInfo.AdmobAdUnit>();

        public string firebaseSDKVersion = "";
        public static GSMSettings LoadSettings()
        {
            GSMSettings settings = Resources.Load<GSMSettings>(GSM_SETTING_RESOURCE);
            settings.LoadDict();
            return settings;
        }
        private void LoadDict()
        {
            dictAndroidMaxUnitIds.Clear();
            dictIOSMaxUnitIds.Clear();
            dictAndroidAdmobUnitIds.Clear();
            dictIOSAdmobUnitIds.Clear();

            foreach (var item in androidMAXUnitIds)
            {
                dictAndroidMaxUnitIds[item.adName] = item;
            }
            foreach (var item in iosMAXUnitIds)
            {
                dictIOSMaxUnitIds[item.adName] = item;
            }
            foreach (var item in androidAdmobUnitIds)
            {
                dictAndroidAdmobUnitIds[item.adName] = item;
            }
            foreach (var item in iosAdmobUnitIds)
            {
                dictIOSAdmobUnitIds[item.adName] = item;
            }
        }
        public MAXInfo.MAXAdUnit GetMAXAdUnit(string name)
        {
#if UNITY_ANDROID
            if (dictAndroidMaxUnitIds.TryGetValue(name, out MAXInfo.MAXAdUnit maxAndroidAdUnit))
            {
                return maxAndroidAdUnit;
            }
#elif UNITY_IOS
            if (dictIOSMaxUnitIds.TryGetValue(name, out MAXInfo.MAXAdUnit maxIOSAdUnit))
            {
                return maxIOSAdUnit;
            }
#endif

            Debug.LogError($"Not found MaxAdUnit with name: '{name}'");
            return null;
        }
        public AdmobInfo.AdmobAdUnit GetAdmobAdUnit(string name)
        {
#if UNITY_ANDROID
            if (dictAndroidAdmobUnitIds.TryGetValue(name, out AdmobInfo.AdmobAdUnit androidAdUnit))
            {
                return androidAdUnit;
            }
#elif UNITY_IOS
            if (dictIOSAdmobUnitIds.TryGetValue(name, out AdmobInfo.AdmobAdUnit iosAdUnit))
            {
                return iosAdUnit;
            }
#endif

            Debug.LogError($"Not found AdmobAdUnit with name: '{name}'");
            return null;
        }

    }

}