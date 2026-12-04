// Cánh Chrono (WingVfx_Back/Front): SortingGroup + SortingOffsetFollower (player − 1). Idempotent, không đụng vị trí/scale.
const string Path = "Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab";
var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
if (stage != null && stage.assetPath == Path && stage.scene.isDirty) return "ABORT: prefab đang mở và có thay đổi chưa lưu";

var root = UnityEditor.PrefabUtility.LoadPrefabContents(Path);
var log = new System.Text.StringBuilder();
try
{
    foreach (var name in new[] { "WingVfx_Back", "WingVfx_Front" })
    {
        UnityEngine.Transform t = null;
        foreach (var c in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (c.name == name) { t = c; break; }
        if (t == null) { log.Append(name + " missing; "); continue; }

        var follower = t.GetComponent<Spine.Unity.BoneFollower>();
        var target = follower != null && follower.skeletonRenderer != null ? follower.skeletonRenderer.GetComponent<UnityEngine.MeshRenderer>() : null;

        if (t.GetComponent<UnityEngine.Rendering.SortingGroup>() == null) t.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
        var s = t.GetComponent<HeroTower.Player.SortingOffsetFollower>() ?? t.gameObject.AddComponent<HeroTower.Player.SortingOffsetFollower>();
        var so = new UnityEditor.SerializedObject(s);
        so.FindProperty("target").objectReferenceValue = target;
        so.FindProperty("orderOffset").intValue = -1;
        so.ApplyModifiedPropertiesWithoutUndo();
        log.Append(name + " -> " + (target != null ? target.name : "NO TARGET") + "; ");
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, Path);
}
finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
return log.ToString();
