using UnityEditor;

namespace Adverty5.Editor
{
    internal static class SettingsWindow
    {
        private const string SETTINGS_MENU_ITEM_PATH = "Tools/Adverty5/Settings";
        private const int MENU_QUEUE_VALUE = 1000;
        private const string SETTINGS_PATH = "Project/Adverty";

        [MenuItem(SETTINGS_MENU_ITEM_PATH, false, MENU_QUEUE_VALUE)]
        public static void ShowWindow()
        {
            SettingsService.OpenProjectSettings(SETTINGS_PATH);
        }
    }
}
