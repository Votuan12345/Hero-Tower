// 2026-12-07: user đã tự scale vệt chém đòn A lên 1.3 → nhân 1.3 cho vệt chém 2D chính (Chrono_Attack3, eff_sword_attacks_1) ở mọi đòn kiếm còn lại; giữ dấu lật, không đụng Shafts/Flash/Smoke. Idempotent: chỉ scale event còn |scale| ≈ 1.
const string P = "Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset";
const float K = 1.3f;
var mainNames = new System.Collections.Generic.HashSet<string> { "Chrono_Attack3", "eff_sword_attacks_1" };
var asset = UnityEditor.AssetDatabase.LoadMainAssetAtPath(P);
var so = new UnityEditor.SerializedObject(asset);
var log = new System.Text.StringBuilder();
foreach (var atk in new[] { "attackA", "attackB", "attackC", "attackChest", "attackTrap" })
{
    var steps = so.FindProperty(atk + ".steps");
    if (steps == null) continue;
    for (int s = 0; s < steps.arraySize; s++)
    {
        var step = steps.GetArrayElementAtIndex(s);
        foreach (var listName in new[] { "vfxEvents", "motion.vfxEvents", "releaseVfxEvents", "finalReleaseVfxEvents" })
        {
            var list = step.FindPropertyRelative(listName);
            if (list == null) continue;
            for (int i = 0; i < list.arraySize; i++)
            {
                var ev = list.GetArrayElementAtIndex(i);
                var prefab = ev.FindPropertyRelative("vfxPrefab").objectReferenceValue;
                if (prefab == null || !mainNames.Contains(prefab.name)) continue;
                var sc = ev.FindPropertyRelative("localScale");
                var v = sc.vector3Value;
                string tag = atk + " / " + step.FindPropertyRelative("animationName").stringValue + " / " + listName + "[" + i + "] " + prefab.name;
                if (Mathf.Abs(Mathf.Abs(v.y) - 1f) > 0.01f) { log.AppendLine("skip " + tag + " " + v); continue; }
                sc.vector3Value = v * K;
                log.AppendLine("scale " + tag + " " + v + " -> " + sc.vector3Value);
            }
        }
    }
}
so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.EditorUtility.SetDirty(asset);
UnityEditor.AssetDatabase.SaveAssetIfDirty(asset);
return log.ToString();
