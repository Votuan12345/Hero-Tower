// Combo Boss lưỡi hái (attackC) = bản sao A → Chest → B đang có trong asset. Chỉ ghi attackC.
// Boss: lốc xoáy (vfx_attack2) ở B scale 1.5, worldOffset (1, -0.5); vòng xoáy (vfx_attack3) ở Chest scale 1.1.
var log = new System.Text.StringBuilder();
const string Path = "Assets/_Game/Data/Configs/Hero/ShadowPrince/Weapon_Scythe_Shadow.asset";
var scythe = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(Path);

System.Func<HeroTower.Entities.WeaponAttackStep, HeroTower.Entities.WeaponAttackStep> clone = s =>
{
    var c = new HeroTower.Entities.WeaponAttackStep();
    UnityEditor.EditorJsonUtility.FromJsonOverwrite(UnityEditor.EditorJsonUtility.ToJson(s), c);
    return c;
};
System.Func<UnityEngine.Vector3, float, UnityEngine.Vector3> withSize = (v, size) =>
    new UnityEngine.Vector3(UnityEngine.Mathf.Sign(v.x) * size, UnityEngine.Mathf.Sign(v.y) * size, UnityEngine.Mathf.Sign(v.z) * size);

var boss = new HeroTower.Entities.WeaponAttackSequence();
foreach (var s in scythe.attackA.steps) boss.steps.Add(clone(s));
foreach (var s in scythe.attackChest.steps)
{
    var c = clone(s);
    foreach (var v in c.vfxEvents)
        if (v.vfxPrefab != null && v.vfxPrefab.name == "vfx_attack3") v.localScale = withSize(v.localScale, 1.1f);
    boss.steps.Add(c);
}
foreach (var s in scythe.attackB.steps)
{
    var c = clone(s);
    foreach (var w in c.worldTargetVfxEvents)
        if (w.vfxPrefab != null && w.vfxPrefab.name == "vfx_attack2")
        {
            w.localScale = withSize(w.localScale, 1.5f);
            w.worldOffset = new UnityEngine.Vector3(1f, -0.5f, w.worldOffset.z);
        }
    boss.steps.Add(c);
}

UnityEditor.Undo.RecordObject(scythe, "Shadow Scythe Boss Combo");
scythe.attackC = boss;
UnityEditor.EditorUtility.SetDirty(scythe);
UnityEditor.AssetDatabase.SaveAssetIfDirty(scythe);

foreach (var s in scythe.attackC.steps)
{
    log.Append(s.animationName).Append(" hits=");
    foreach (var h in s.hitEvents) log.Append(h.delay.ToString("0.##")).Append(',');
    foreach (var v in s.vfxEvents) log.Append($" vfx={v.vfxPrefab?.name} off={v.offset} sc={v.localScale}");
    foreach (var w in s.worldTargetVfxEvents) log.Append($" world={w.vfxPrefab?.name} off={w.worldOffset} sc={w.localScale}");
    log.AppendLine();
}
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/s/869922709609/scratchpad/boss_combo.txt", log.ToString());
return log.ToString();
