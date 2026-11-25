// Dò cấu trúc prefab Nam_Level_3 + VFX/đạn hiện tại (chỉ đọc).
var log = new System.Text.StringBuilder();
System.Action<UnityEngine.Transform, int> dump = null;
dump = (t, d) =>
{
    var comps = string.Join(",", System.Linq.Enumerable.Select(t.GetComponents<UnityEngine.Component>(), c => c == null ? "null" : c.GetType().Name));
    var r = t.GetComponent<UnityEngine.Renderer>();
    log.AppendLine(new string(' ', d * 2) + t.name + (t.gameObject.activeSelf ? "" : " (off)") + " lp=" + t.localPosition + " ls=" + t.localScale + " le=" + t.localEulerAngles + " [" + comps + "]" + (r != null ? " layer=" + r.sortingLayerName + "/" + r.sortingOrder : ""));
    if (d < 4) foreach (UnityEngine.Transform c in t) dump(c, d + 1);
};
foreach (var p in new[] {
    "Assets/_Game/Prefabs/Arrow/PoisonBall_NamEnemy.prefab",
    "Assets/_Game/Prefabs/Arrow/Bullet_NamEnemy.prefab",
    "Assets/_Game/Prefabs/Particle/Combat/Nam/Poison Hit - Nam.prefab",
    "Assets/_Game/Prefabs/Particle/Combat/Nam/LightGlow - Nam Poison.prefab" })
{
    log.AppendLine("=== " + p);
    dump(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p).transform, 0);
}
var enemyPath = "Assets/_Game/Prefabs/Enemies/Nam_Level_3.prefab";
var e = UnityEditor.PrefabUtility.LoadPrefabContents(enemyPath);
log.AppendLine("=== " + enemyPath);
dump(e.transform, 0);
var ent = e.GetComponent<HeroTower.Entities.EnemyEntity>();
var so = new UnityEditor.SerializedObject(ent);
var it = so.GetIterator(); it.NextVisible(true);
while (it.NextVisible(false)) if (it.propertyType == UnityEditor.SerializedPropertyType.ObjectReference) log.AppendLine("  ent." + it.name + " = " + it.objectReferenceValue);
var anim = e.GetComponentInChildren<HeroTower.Entities.EnemySpineAnimator>(true);
if (anim != null) { var so2 = new UnityEditor.SerializedObject(anim); var it2 = so2.GetIterator(); it2.NextVisible(true); while (it2.NextVisible(false)) log.AppendLine("  anim." + it2.name + " = " + (it2.propertyType == UnityEditor.SerializedPropertyType.String ? it2.stringValue : it2.propertyType.ToString())); }
var sa = e.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(true);
sa.Initialize(true);
var sk = sa.Skeleton;
foreach (var an in new[] { "idle", "fight_co_effect" })
{
    var a = sk.Data.FindAnimation(an);
    foreach (var tt in new[] { 0f, 0.6f, 0.9f })
    {
        sk.SetToSetupPose(); a.Apply(sk, 0, tt, false, null, 1f, Spine.MixBlend.Setup, Spine.MixDirection.In); sk.UpdateWorldTransform(Spine.Skeleton.Physics.Update);
        foreach (var bn in new[] { "sach", "effect", "qua_cau", "skull_lv3_arm_fr_4" })
        {
            var b = sk.FindBone(bn);
            var w = sa.transform.TransformPoint(new UnityEngine.Vector3(b.WorldX, b.WorldY, 0));
            log.AppendLine("  " + an + "@" + tt + " " + bn + " rootLocal=" + e.transform.InverseTransformPoint(w));
        }
    }
}
UnityEditor.PrefabUtility.UnloadPrefabContents(e);
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/f094bd06-0b03-4a28-9f75-0ca4b1e28658/scratchpad/nam3_inspect.txt", log.ToString());
return "ok";
