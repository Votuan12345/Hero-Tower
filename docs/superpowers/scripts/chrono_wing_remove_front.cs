// Bỏ WingVfx_Front (user 2026-12-04: chỉ giữ cánh sau lưng). Gỡ khỏi SpineAnimationActiveObjects.targets trước khi xoá. Idempotent.
const string Path = "Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab";
var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
if (stage != null && stage.assetPath == Path && stage.scene.isDirty) return "ABORT: prefab đang mở và có thay đổi chưa lưu";

var root = UnityEditor.PrefabUtility.LoadPrefabContents(Path);
var log = new System.Text.StringBuilder();
try
{
    UnityEngine.GameObject front = null;
    foreach (var c in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (c.name == "WingVfx_Front") { front = c.gameObject; break; }
    if (front == null) return "WingVfx_Front không còn";

    foreach (var comp in root.GetComponentsInChildren<HeroTower.Hero.SpineAnimationActiveObjects>(true))
    {
        var so = new UnityEditor.SerializedObject(comp);
        var list = so.FindProperty("targets");
        for (int i = list.arraySize - 1; i >= 0; i--)
        {
            var e = list.GetArrayElementAtIndex(i);
            if (e.objectReferenceValue == front || e.objectReferenceValue == null) { e.objectReferenceValue = null; list.DeleteArrayElementAtIndex(i); log.Append("removed target " + i + "; "); }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        log.Append("targets left=" + list.arraySize + "; ");
    }

    UnityEngine.Object.DestroyImmediate(front);
    log.Append("WingVfx_Front destroyed; ");
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, Path);
}
finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
return log.ToString();
