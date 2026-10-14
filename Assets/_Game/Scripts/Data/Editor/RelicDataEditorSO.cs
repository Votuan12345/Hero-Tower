#if UNITY_EDITOR
using System.IO;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

[CreateAssetMenu(menuName = "HeroTower/Edit Tools/Relic Data Editor", fileName = "RelicDataEditor")]
public class RelicDataEditorSO : ScriptableObject
{
    public RelicSaveData relicData;

    private string RelicFilePath =>
        Path.Combine(Application.persistentDataPath, "relicData.json");

    [ButtonGroup("Actions")]
    public void SaveData()
    {
        if (EditorUtility.DisplayDialog("Save Relic Data", "Save this data?", "Yes", "No"))
        {
            JsonDataHandler.SaveBase64(relicData, RelicFilePath);
            EditorUtility.SetDirty(this);
            Debug.Log("[RelicDataEditor] Saved.");
        }
    }

    [ButtonGroup("Actions")]
    public void ReloadData()
    {
        var loaded = JsonDataHandler.LoadBase64<RelicSaveData>(RelicFilePath);
        relicData = loaded ?? new RelicSaveData();
        EditorUtility.SetDirty(this);
        Debug.Log($"[RelicDataEditor] Reloaded. Discovered={relicData.DiscoveredCount}, HasUnseen={relicData.HasUnseen}");
    }

    [ButtonGroup("Actions")]
    public void DeleteData()
    {
        if (EditorUtility.DisplayDialog("Delete Relic Save", "Delete this data?", "Yes", "No"))
        {
            JsonDataHandler.DeleteData(RelicFilePath);
            relicData = new RelicSaveData();
            EditorUtility.SetDirty(this);
            Debug.Log("[RelicDataEditor] Deleted.");
        }
    }
}
#endif
