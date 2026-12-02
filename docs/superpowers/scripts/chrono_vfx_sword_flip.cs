// VFX kiếm Chrono dựng hướng +x, hero nhìn -x → lật scale X = -1. Idempotent.
var log = "";
for (int i = 1; i <= 3; i++)
{
    var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_" + i + "_Chrono.asset");
    foreach (var seq in new[] { w.attackA, w.attackB, w.attackC, w.attackChest, w.attackTrap })
        if (seq?.steps != null)
            foreach (var st in seq.steps)
                foreach (var e in st.vfxEvents)
                    if (e.vfxPrefab != null && (e.vfxPrefab.name == "eff_combo_sword_attacks" || e.vfxPrefab.name == "eff_sword_attacks_3"))
                    { e.localScale = new UnityEngine.Vector3(-1f, 1f, 1f); log += w.name + "/" + st.animationName + "; "; }
    UnityEditor.EditorUtility.SetDirty(w);
}
UnityEditor.AssetDatabase.SaveAssets();
return log;
