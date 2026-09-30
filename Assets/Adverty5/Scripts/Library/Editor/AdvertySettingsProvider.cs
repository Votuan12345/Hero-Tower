using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UIElements;

namespace Adverty5.Editor
{
    public class AdvertySettingsProvider : SettingsProvider
    {
        private const string PLATORM_SETTING_TITLE = "API-Key Setup";
        private const string SANDBOX_MODE_LABEL = "Sandbox Mode";
        private const string IMPVIZ_LABEL = "ImpViz™ ⓘ";
        private const string IMPVIZ_TOOLTIP =
            "Allows to visually debug ad impressions by coloring placement that was impressed.";
        private const string API_KEY_WARNING = "Invalid API key";
        private const string PLATFORM_LIST_VARIABLE_NAME = "platformSettings";
        private const string USE_GRADLE_PATCHER_TOOLTIP =
            "Disable if you use External Dependency Manager (Jar Resolver) otherwise Adverty " +
            "GradlePostProcessorScript will patch gradle files during build process";
        private const string USE_GRADLE_PATCHER = "Resolve Gradle Dependencies";
        private const int SPACE_INTERVAL = 5;
        private const string SETTINGS_PATH = "Project/Adverty";

        private SerializedObject serializedObject;
        private SerializedProperty serializedProperty;
        private ReorderableList settingsList;
        private List<string> platformNames = new List<string> { "Android", "iOS", "Other" };

        public AdvertySettingsProvider(string path, SettingsScope scope) : base(path, scope)
        {
        }

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            serializedObject = new SerializedObject(AdvertySettings.Instance);
            serializedProperty = serializedObject.FindProperty(PLATFORM_LIST_VARIABLE_NAME);
            settingsList = new ReorderableList(serializedObject, serializedProperty, false, true, true, true) {
                drawHeaderCallback = ReorderableListDrawHeader, drawElementCallback = ReorderableListDrawElement,
                elementHeightCallback = ReorderableListElementHeight, onAddDropdownCallback = ReorderableListAddElement,
                drawNoneElementCallback = ReorderableListNoElement
            };
        }

        public override void OnGUI(string searchContext)
        {
            GUILayout.Space(SPACE_INTERVAL * 3);

            serializedObject.Update();

            settingsList.DoLayoutList();

            settingsList.displayAdd = settingsList.count < System.Enum.GetValues(typeof(SupportedPlatform)).Length;

            GUILayout.Space(SPACE_INTERVAL);

            EditorGUIUtility.labelWidth = 200;
            AdvertySettings.SandboxMode =
                EditorGUILayout.Toggle(new GUIContent(SANDBOX_MODE_LABEL), AdvertySettings.SandboxMode);
            AdvertySettings.EnableGradlePostProcessor =
                EditorGUILayout.Toggle(new GUIContent(USE_GRADLE_PATCHER, USE_GRADLE_PATCHER_TOOLTIP),
                                       AdvertySettings.EnableGradlePostProcessor);

            GUILayout.Space(SPACE_INTERVAL);

            EditorGUILayout.LabelField(new GUIContent("Debugging"), EditorStyles.boldLabel);
            AdvertySettings.EnableImpViz =
                EditorGUILayout.Toggle(new GUIContent(IMPVIZ_LABEL, IMPVIZ_TOOLTIP), AdvertySettings.EnableImpViz);

            serializedObject.ApplyModifiedProperties();

            EditorUtility.SetDirty(AdvertySettings.Instance);
        }

        private void ReorderableListNoElement(Rect rect)
        {
            EditorGUI.LabelField(rect, "No API Key added", EditorStyles.label);
        }

        private void ReorderableListAddElement(Rect buttonRect, ReorderableList list)
        {
            GenericMenu menu = new GenericMenu();

            foreach (int platform in (int[])System.Enum.GetValues(typeof(SupportedPlatform)))
            {
                if (!AdvertySettings.Instance.platformSettings.Any(
                        platformSetting =>
                        { return (int)platformSetting.platform == platform; }))
                {
                    menu.AddItem(new GUIContent(System.Enum.GetName(typeof(SupportedPlatform), platform)), false,
                                 OnDropDownItemClicked, platform);
                }
            }

            menu.ShowAsContext();
        }

        private void OnDropDownItemClicked(object target)
        {
            int selectedPlatform = (int)target;

            settingsList.serializedProperty.arraySize++;
            settingsList.index = settingsList.serializedProperty.arraySize - 1;
            SerializedProperty element = settingsList.serializedProperty.GetArrayElementAtIndex(settingsList.index);
            element.FindPropertyRelative("platform").enumValueIndex = selectedPlatform;
            element.FindPropertyRelative("apiKey").stringValue = string.Empty;
            serializedObject.ApplyModifiedProperties();
        }

        private float ReorderableListElementHeight(int index)
        {
            if (index < 0)
            {
                return EditorGUIUtility.singleLineHeight;
            }

            SerializedProperty platformSettingElement = serializedProperty.GetArrayElementAtIndex(index);
            SerializedProperty apiKeyProperty = platformSettingElement.FindPropertyRelative("apiKey");
            apiKeyProperty.stringValue = apiKeyProperty.stringValue.Trim();
            if (IsAPIKeyValid(apiKeyProperty.stringValue))
            {
                return EditorGUIUtility.singleLineHeight * 2.5f;
            }

            return EditorGUIUtility.singleLineHeight * 5f;
        }

        private void ReorderableListDrawElement(Rect rect, int index, bool isActive, bool isFocused)
        {
            SerializedProperty platformSettingElement = serializedProperty.GetArrayElementAtIndex(index);

            SerializedProperty platformProperty = platformSettingElement.FindPropertyRelative("platform");
            EditorGUI.LabelField(new Rect(rect.x, rect.y + EditorGUIUtility.singleLineHeight * 0.1f, rect.width,
                                          EditorGUIUtility.singleLineHeight),
                                 platformNames[platformProperty.enumValueIndex], EditorStyles.boldLabel);
            SerializedProperty apiKeyProperty = platformSettingElement.FindPropertyRelative("apiKey");
            EditorGUI.PropertyField(new Rect(rect.x, rect.y + EditorGUIUtility.singleLineHeight * 1.25f, rect.width,
                                             EditorGUIUtility.singleLineHeight),
                                    apiKeyProperty);
            apiKeyProperty.stringValue = apiKeyProperty.stringValue.Trim();

            if (!IsAPIKeyValid(apiKeyProperty.stringValue))
            {
                EditorGUI.HelpBox(new Rect(rect.x, rect.y + EditorGUIUtility.singleLineHeight * 2.75f, rect.width,
                                           EditorGUIUtility.singleLineHeight * 2f),
                                  API_KEY_WARNING, MessageType.Warning);
            }
        }

        private void ReorderableListDrawHeader(Rect rect)
        {
            EditorGUI.LabelField(rect, PLATORM_SETTING_TITLE, EditorStyles.label);
        }

        private static bool IsAPIKeyValid(string key)
        {
            return !string.IsNullOrEmpty(key);
        }

        [SettingsProvider]
        public static SettingsProvider CreateAdvertySettingsProvider()
        {
            return new AdvertySettingsProvider(SETTINGS_PATH, SettingsScope.Project);
        }
    }
}
