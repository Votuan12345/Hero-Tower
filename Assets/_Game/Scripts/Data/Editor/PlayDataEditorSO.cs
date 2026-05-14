#if UNITY_EDITOR
using System.IO;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

[CreateAssetMenu(menuName = "HeroTower/Edit Tools/Play Data Editor", fileName = "PlayDataEditor")]
public class PlayDataEditorSO : ScriptableObject
{
    public PlayerData playerData;

    private string PlayerFilePath =>
        Path.Combine(Application.persistentDataPath, "playerData.json");

    [ButtonGroup("Actions")]
    public void SaveData()
    {
        if (EditorUtility.DisplayDialog("Save Play Data", "Save this data?", "Yes", "No"))
        {
            JsonDataHandler.SaveBase64(playerData, PlayerFilePath);
            EditorUtility.SetDirty(this);
            Debug.Log("[PlayDataEditor] Saved.");
        }
    }

    [ButtonGroup("Actions")]
    public void ReloadData()
    {
        var loaded = JsonDataHandler.LoadBase64<PlayerData>(PlayerFilePath);
        playerData = loaded ?? new PlayerData();
        EditorUtility.SetDirty(this);
        Debug.Log($"[PlayDataEditor] Reloaded. Level={playerData.CurrentLevelId}, Currency={playerData.Currency}");
    }

    [ButtonGroup("Actions")]
    public void DeleteData()
    {
        if (EditorUtility.DisplayDialog("Delete Save", "Delete this data?", "Yes", "No"))
        {
            JsonDataHandler.DeleteData(PlayerFilePath);
            playerData = new PlayerData();
            EditorUtility.SetDirty(this);
            Debug.Log("[PlayDataEditor] Deleted.");
        }
    }
}
#endif