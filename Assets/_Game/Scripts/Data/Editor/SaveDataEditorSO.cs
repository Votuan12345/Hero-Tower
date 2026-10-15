#if UNITY_EDITOR
using System.IO;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

// Sửa chung playerData.json + relicData.json. Nên dùng ngoài Play mode (DataManager sẽ ghi đè khi save).
[CreateAssetMenu(menuName = "HeroTower/Edit Tools/Save Data Editor", fileName = "SaveDataEditor")]
public class SaveDataEditorSO : ScriptableObject
{
    [TabGroup("Data", "Player")]
    public PlayerData playerData;

    [TabGroup("Data", "Relic")]
    public RelicSaveData relicData;

    private string PlayerFilePath =>
        Path.Combine(Application.persistentDataPath, "playerData.json");

    private string RelicFilePath =>
        Path.Combine(Application.persistentDataPath, "relicData.json");

    [ButtonGroup("Actions")]
    public void SaveAll()
    {
        if (EditorUtility.DisplayDialog("Save All Data", "Save Player + Relic data?", "Yes", "No"))
        {
            JsonDataHandler.SaveBase64(playerData, PlayerFilePath);
            JsonDataHandler.SaveBase64(relicData, RelicFilePath);
            EditorUtility.SetDirty(this);
            Debug.Log("[SaveDataEditor] Saved Player + Relic.");
        }
    }

    [ButtonGroup("Actions")]
    public void ReloadAll()
    {
        playerData = JsonDataHandler.LoadBase64<PlayerData>(PlayerFilePath) ?? new PlayerData();
        relicData = JsonDataHandler.LoadBase64<RelicSaveData>(RelicFilePath) ?? new RelicSaveData();
        EditorUtility.SetDirty(this);
        Debug.Log($"[SaveDataEditor] Reloaded. Level={playerData.CurrentLevelId}, Currency={playerData.Currency}, " +
                  $"RelicDiscovered={relicData.DiscoveredCount}, RelicHasUnseen={relicData.HasUnseen}");
    }

    [ButtonGroup("Actions")]
    public void DeleteAll()
    {
        if (EditorUtility.DisplayDialog("Delete All Save", "Delete Player + Relic data?", "Yes", "No"))
        {
            JsonDataHandler.DeleteData(PlayerFilePath);
            JsonDataHandler.DeleteData(RelicFilePath);
            playerData = new PlayerData();
            relicData = new RelicSaveData();
            EditorUtility.SetDirty(this);
            Debug.Log("[SaveDataEditor] Deleted Player + Relic.");
        }
    }
}
#endif
