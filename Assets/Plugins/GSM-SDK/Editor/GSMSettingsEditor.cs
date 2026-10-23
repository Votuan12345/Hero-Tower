using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static GSM.Models.Mediations.AdmobInfo;
using static GSM.Models.Mediations.MAXInfo;

namespace GSM.Core
{
    [CustomEditor(typeof(GSMSettings))]
    public class GSMSettingsEditor : Editor
    {
        public string GetGsmSDKVersion()
        {
            return typeof(GSMMonoBehaviour).Assembly.GetName().Version.ToString();
        }
        public override void OnInspectorGUI()
        {
            GSMSettings settings = (GSMSettings)target;
            // Bắt đầu kiểm tra thay đổi
            EditorGUI.BeginChangeCheck();
            string errorMessage = "";
            bool isValid = true;

            // Bắt đầu vẽ UI cho Inspector
            EditorGUILayout.LabelField($"GSM Settings (version:{GetGsmSDKVersion()})", EditorStyles.boldLabel);
            settings.autoInit = EditorGUILayout.Toggle(new GUIContent("Auto Init", "Tự động khởi tạo GSM"), settings.autoInit);
            settings.appId = EditorGUILayout.TextField("App ID", settings.appId);            
            settings.logRuntime = EditorGUILayout.Toggle(new GUIContent("Log Runtime", "Đặt log để in ra console trong quá trình chạy"), settings.logRuntime);
            settings.requestTimeOut = EditorGUILayout.IntField(new GUIContent("Request Timeout", "Thời gian chờ request"), settings.requestTimeOut);
            settings.backgroundInterval = EditorGUILayout.IntField(new GUIContent("Background Interval (Miliseconds)", "Thời gian lặp lại gửi event Log"), settings.backgroundInterval);
            settings.backgroundIntervalMax = EditorGUILayout.IntField(new GUIContent("Background Interval Max (Miliseconds)", "Thời gian lặp lại gửi event Log khi lỗi mạng hoặc server"), settings.backgroundIntervalMax);

            settings.isMaxEnable = EditorGUILayout.Toggle(new GUIContent("Enable Max"), settings.isMaxEnable);

            if (settings.isMaxEnable)
            {
                EditorGUILayout.Space(10);
                EditorGUILayout.LabelField("Max SDK", EditorStyles.boldLabel);
                EditorGUILayout.Space(10);

                EditorGUILayout.BeginVertical("box");
                // Thêm nhãn lớn cho Android MAX UnitIds
                EditorGUILayout.LabelField("Android MAX UnitIds", EditorStyles.boldLabel);
                if (!RenderMAXAdUnits(settings.androidMAXUnitIds))
                {
                    isValid = false;
                }
                EditorGUILayout.EndVertical();

                EditorGUILayout.Space(10);

                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField("IOS MAX UnitIds", EditorStyles.boldLabel);
                if (!RenderMAXAdUnits(settings.iosMAXUnitIds))
                {
                    isValid = false;
                }
                EditorGUILayout.EndVertical();

                EditorGUILayout.Space(10);
                EditorGUILayout.Space(10);
            }
            else
            {
                settings.androidMAXUnitIds.Clear();
                settings.iosMAXUnitIds.Clear();
            }

            settings.isAdmobEnable = EditorGUILayout.Toggle(new GUIContent("Enable Admob"), settings.isAdmobEnable);
            if (settings.isAdmobEnable)
            {
                EditorGUILayout.Space(10);
                EditorGUILayout.LabelField("Admob", EditorStyles.boldLabel);                
                EditorGUILayout.Space(10);
                EditorGUILayout.LabelField("Android", EditorStyles.largeLabel);
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField("Android Admob UnitIds", EditorStyles.boldLabel);
                if (!RenderAdmobAdUnits(settings.androidAdmobUnitIds))
                {
                    isValid = false;
                }
                EditorGUILayout.EndVertical();

                EditorGUILayout.Space(10);
                EditorGUILayout.LabelField("IOS", EditorStyles.largeLabel);
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField("IOS Admob UnitIds", EditorStyles.boldLabel);
                if (!RenderAdmobAdUnits(settings.iosAdmobUnitIds))
                {
                    isValid = false;
                }
                EditorGUILayout.EndVertical();

            }
            else
            {

                settings.androidAdmobUnitIds.Clear();
                settings.iosAdmobUnitIds.Clear();
            }
            EditorGUILayout.Space(10);
            settings.firebaseSDKVersion = GSMSettingsAutoUpdater.GetFirebaseAppUnityVersion();
            if (!string.IsNullOrEmpty(settings.firebaseSDKVersion))
            {
                EditorGUILayout.LabelField($"Firebase Sdk Version ({settings.firebaseSDKVersion})", EditorStyles.boldLabel);
            }
            
            
            if (!isValid)
            {
                errorMessage = "Có lỗi dữ liệu nhập, nên không thể lưu settings!";
                GUIStyle errorStyle = new GUIStyle();
                errorStyle.normal.textColor = Color.red; // Thiết lập màu chữ thành đỏ
                errorStyle.fontStyle = FontStyle.Bold; // Đặt kiểu chữ đậm (tùy chọn)

                // Hiển thị thông báo lỗi màu đỏ
                GUILayout.Label(errorMessage, errorStyle);
            }
            else
            {
                if (EditorGUI.EndChangeCheck())
                {
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    //Repaint(); // Vẽ lại giao diện để hiển thị nút "Save Settings"
                }
            }


        }

        private bool RenderMAXAdUnits(List<MAXAdUnit> adUnits)
        {
            bool isValid = true;
            for (int i = 0; i < adUnits.Count; i++)
            {
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.LabelField($"Ad Unit {i + 1}", EditorStyles.miniBoldLabel);

                GUIStyle errorStyle = new GUIStyle();
                errorStyle.normal.textColor = Color.red; // Thiết lập màu chữ thành đỏ
                errorStyle.fontStyle = FontStyle.Bold; // Đặt kiểu chữ đậm (tùy chọn)


                // Hiển thị Ad Unit Name trên một dòng riêng
                string name = EditorGUILayout.TextField("Ad Name", adUnits[i].adName).Trim();
                if (!string.IsNullOrEmpty(name))
                {
                    var count = adUnits.Where(i => i.adName.ToLower() == name.ToLower()).Count(); ;
                    if (count > 1)
                    {
                        EditorGUILayout.LabelField("Đã tồn tại", errorStyle);
                        isValid = false;
                    }
                }

                adUnits[i].adName = name;

                // Hiển thị Ad Unit ID trên một dòng riêng
                adUnits[i].adUnitId = EditorGUILayout.TextField("Ad Unit ID", adUnits[i].adUnitId).Trim();

                // Hiển thị Ad Format trên một dòng riêng
                adUnits[i].adFormat = (MAXAdFormat)EditorGUILayout.EnumPopup("Ad Format", adUnits[i].adFormat);

                // Nút Remove trên một dòng riêng
                if (GUILayout.Button("Remove", GUILayout.Width(100)))
                {
                    adUnits.RemoveAt(i);
                    EditorUtility.SetDirty(target); // Đánh dấu settings đã thay đổi
                    break;
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(5); // Tạo khoảng cách giữa các nhóm
            }

            if (GUILayout.Button("Add New MAX AdUnit", GUILayout.Width(150)))
            {
                var item = new MAXAdUnit("", MAXAdFormat.Banner);
                item.adName = string.Empty;
                adUnits.Add(item);
                EditorUtility.SetDirty(target); // Đánh dấu settings đã thay đổi
                //AssetDatabase.SaveAssets();        // Lưu thay đổi
                Repaint();
            }
            return isValid;
        }

        private bool RenderAdmobAdUnits(List<AdmobAdUnit> adUnits)
        {
            bool isValid = true;
            for (int i = 0; i < adUnits.Count; i++)
            {
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.LabelField($"Ad Unit {i + 1}", EditorStyles.miniBoldLabel);
                GUIStyle errorStyle = new GUIStyle();
                errorStyle.normal.textColor = Color.red; // Thiết lập màu chữ thành đỏ
                errorStyle.fontStyle = FontStyle.Bold; // Đặt kiểu chữ đậm (tùy chọn)

                // Hiển thị Ad Unit Name trên một dòng riêng
                string name = EditorGUILayout.TextField("Ad Name", adUnits[i].adName).Trim();
                if (!string.IsNullOrEmpty(name))
                {
                    var count = adUnits.Where(i => i.adName.ToLower() == name.ToLower()).Count(); ;
                    if (count > 1)
                    {
                        EditorGUILayout.LabelField("Đã tồn tại", errorStyle);
                        isValid = false;
                    }
                }

                // Hiển thị Ad Unit Name trên một dòng riêng
                adUnits[i].adName = name;

                // Hiển thị Ad Unit ID trên một dòng riêng
                adUnits[i].adUnitId = EditorGUILayout.TextField("Ad Unit ID", adUnits[i].adUnitId).Trim();

                // Hiển thị Ad Format trên một dòng riêng
                adUnits[i].adFormat = (AdmobAdFormat)EditorGUILayout.EnumPopup("Ad Format", adUnits[i].adFormat);

                // Nút Remove trên một dòng riêng
                if (GUILayout.Button("Remove", GUILayout.Width(100)))
                {
                    adUnits.RemoveAt(i);
                    EditorUtility.SetDirty(target); // Đánh dấu settings đã thay đổi
                    break;
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(5); // Tạo khoảng cách giữa các nhóm
            }

            if (GUILayout.Button("Add New Admob AdUnit", GUILayout.Width(150)))
            {
                var item = new AdmobAdUnit("", AdmobAdFormat.Banner300x250);
                item.adName = string.Empty;
                adUnits.Add(item);
                EditorUtility.SetDirty(target); // Đánh dấu settings đã thay đổi
                Repaint();
            }
            return isValid;
        }
        
    }
}
