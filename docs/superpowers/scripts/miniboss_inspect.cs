// Dò cấu trúc prefab Nam_Level_3 + VFX/đạn hiện tại (chỉ đọc).
var log = new System.Text.StringBuilder();
System.Action<UnityEngine.Transform, int> dump = null;
dump = (t, d) =>
{
    var comps = string.Join(",", System.Linq.Enumerable.Select(t.GetComponents<UnityEngine.Component>(), c => c == null ? "null" : c.GetType().Name));
    var r = t.GetComponent<UnityEngine.Renderer>();
    log.AppendLine(new string(' ', d * 2) + t.name + (t.gameObject.activeSelf ? "" : " (off)") + " lp=" + t.localPosition + " ls=" + t.localScale + " le=" + t.localEulerAngles + " [" + comps + "]" + (r != null ? " layer=" + r.sortingLayerName + "/" + r.sortingOrder : ""));
    if (d < 2) foreach (UnityEngine.Transform c in t) dump(c, d + 1);
};
foreach (var enemyPath in new[] { "Assets/_Game/Prefabs/Boss/MiniBoss_Nam_Level_2.prefab", "Assets/_Game/Prefabs/Boss/MiniBoss_Nam_Level_3.prefab", "Assets/_Game/Prefabs/Boss/MiniBoss_Goblin_Level_2.prefab", "Assets/_Game/Prefabs/Boss/MiniBoss_Goblin_Level_3.prefab" }) {
if (!System.IO.File.Exists(enemyPath)) { log.AppendLine("MISSING " + enemyPath); continue; }
var e = UnityEditor.PrefabUtility.LoadPrefabContents(enemyPath);
log.AppendLine("=== " + enemyPath);
dump(e.transform, 0);
var ent = e.GetComponent<HeroTower.Entities.EnemyEntity>();
var so = new UnityEditor.SerializedObject(ent);
var it = so.GetIterator(); it.NextVisible(true);
while (it.NextVisible(false)) { if (it.propertyType == UnityEditor.SerializedPropertyType.ObjectReference) log.AppendLine("  ent." + it.name + " = " + it.objectReferenceValue); else if (it.isArray && it.propertyType == UnityEditor.SerializedPropertyType.Generic) { log.Append("  ent." + it.name + "[" + it.arraySize + "]:"); for (int k = 0; k < it.arraySize; k++) { var el = it.GetArrayElementAtIndex(k); if (el.propertyType == UnityEditor.SerializedPropertyType.ObjectReference) log.Append(" " + (el.objectReferenceValue ? el.objectReferenceValue.name : "null")); } log.AppendLine(); } else if (it.propertyType == UnityEditor.SerializedPropertyType.Float) log.AppendLine("  ent." + it.name + " = " + it.floatValue); }
var anim = e.GetComponentInChildren<HeroTower.Entities.EnemySpineAnimator>(true);
if (anim != null) { var so2 = new UnityEditor.SerializedObject(anim); var it2 = so2.GetIterator(); it2.NextVisible(true); while (it2.NextVisible(false)) log.AppendLine("  anim." + it2.name + " = " + (it2.propertyType == UnityEditor.SerializedPropertyType.String ? it2.stringValue : it2.propertyType.ToString())); }
if (System.IO.File.Exists(enemyPath)) {} var ra = e.GetComponent<HeroTower.Entities.EnemyRangedAttack>(); if (ra != null) { var so3 = new UnityEditor.SerializedObject(ra); var it3 = so3.GetIterator(); it3.NextVisible(true); while (it3.NextVisible(false)) log.AppendLine("  ra." + it3.name + " = " + (it3.propertyType == UnityEditor.SerializedPropertyType.ObjectReference ? (it3.objectReferenceValue ? it3.objectReferenceValue.name : "null") : it3.propertyType.ToString())); }
UnityEditor.PrefabUtility.UnloadPrefabContents(e); }
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/faa43cde-d71d-4333-bee3-09f4760d54e6/scratchpad/miniboss_inspect.txt", log.ToString());
return "ok";
