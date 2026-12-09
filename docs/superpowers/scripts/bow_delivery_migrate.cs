// Chạy 1 lần (2026-12-09): chuyển cờ usesProjectileFlightTiming (sequence) + overrideProjectileFlightTiming/projectileFlightTiming (step)
// sang WeaponAttackStep.delivery. Cờ = false → WorldTarget, còn lại → Arrow. Phải chạy TRƯỚC khi xoá các cờ cũ.
var log = new System.Text.StringBuilder();
var seqFields = typeof(HeroTower.Entities.WeaponDataSO).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:WeaponDataSO"))
{
    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
    var weapon = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(path);
    if (weapon == null) continue;
    var changed = false;
    foreach (var f in seqFields)
    {
        if (f.FieldType != typeof(HeroTower.Entities.WeaponAttackSequence)) continue;
        var seq = (HeroTower.Entities.WeaponAttackSequence)f.GetValue(weapon);
        if (seq?.steps == null) continue;
        foreach (var step in seq.steps)
        {
            if (step == null) continue;
            var timed = step.overrideProjectileFlightTiming ? !step.projectileFlightTiming : !seq.usesProjectileFlightTiming;
            var target = timed ? HeroTower.Entities.BowStepDelivery.WorldTarget : HeroTower.Entities.BowStepDelivery.Arrow;
            if (step.delivery != target || timed)
                log.AppendLine($"{path} {f.Name} {step.animationName} → {target}");
            if (step.delivery != target) { step.delivery = target; changed = true; }
        }
    }
    if (changed) UnityEditor.EditorUtility.SetDirty(weapon);
}
UnityEditor.AssetDatabase.SaveAssets();
return log.Length == 0 ? "no WorldTarget steps" : log.ToString();
