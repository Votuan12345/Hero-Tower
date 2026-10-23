using UnityEditor;
using UnityEngine;

namespace GSM.Core
{
    public class GSMMenu
    {
        [MenuItem("GSM/GSM Settings")]
        public static void CreateOrOpenGSMSettings()
        {          
            // Kiểm tra xem asset đã tồn tại chưa
            GSMSettings settings = AssetDatabase.LoadAssetAtPath<GSMSettings>(GSMSettings.PATH);
            if (settings == null)
            {
                // Nếu không tồn tại, tạo một asset mới
                settings = ScriptableObject.CreateInstance<GSMSettings>();
                AssetDatabase.CreateAsset(settings, GSMSettings.PATH);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("GSMSettings asset created");
            }
            else
            {
                Debug.Log("GSMSettings asset opened");
            }

            // Mở asset trong Inspector
            EditorUtility.FocusProjectWindow();
            Selection.activeObject = settings;
        }

        
    }
}