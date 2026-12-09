// Canh hit bí ngô = lúc bí ngô CHẠM ĐẤT (worldVfx delay + PumpkinDropView.LandTime); lúc nổ chỉ là hình + rung cam burstShake. Chạy lại mỗi khi đổi hold/fall/impactDelay/appearTimeScale
// trên prefab Shadow_PumpkinDrop hoặc delay spawn bí ngô. Chỉ ghi delay của hit đầu tiên trong step có bí ngô, không đụng field khác.
var path = "Assets/_Game/Data/Configs/Hero/ShadowPrince/Weapon_Book_Shadow.asset";
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(path);
var log = new System.Text.StringBuilder();
var seqs = new (string name, HeroTower.Entities.WeaponAttackSequence seq)[] {
    ("A", w.attackA), ("B", w.attackB), ("C", w.attackC), ("Chest", w.attackChest), ("Trap", w.attackTrap) };
UnityEditor.Undo.RecordObject(w, "Sync pumpkin hit");
foreach (var (name, seq) in seqs)
{
    if (seq?.steps == null) continue;
    for (int i = 0; i < seq.steps.Count; i++)
    {
        var step = seq.steps[i];
        if (step.worldTargetVfxEvents == null || step.hitEvents == null || step.hitEvents.Count == 0) continue;
        foreach (var ev in step.worldTargetVfxEvents)
        {
            var view = ev.vfxPrefab != null ? ev.vfxPrefab.GetComponent<HeroTower.Hero.PumpkinDropView>() : null;
            if (view == null) continue;
            var old = step.hitEvents[0].delay;
            step.hitEvents[0].delay = ev.delay + view.LandTime;
            log.Append($"{name}[{i}] {step.animationName}: {old:0.0000} -> {step.hitEvents[0].delay:0.0000}\n");
            break;
        }
    }
}
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssetIfDirty(w);
System.IO.File.WriteAllText(@"C:/Users/VoTuan/AppData/Local/Temp/claude/s/375208197309/scratchpad/pumpkin_hit_sync.txt", log.ToString());
return log.ToString();
