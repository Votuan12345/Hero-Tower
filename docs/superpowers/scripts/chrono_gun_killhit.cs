// Súng Chrono: hit thường = chớp + tia lửa ở chỗ đạn chạm; hit kết liễu thêm cụm Gun_HitBoss_Chrono ở chân quái (user chốt 2026-12-02). Idempotent.
const string G = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Gun/";
var log = "";
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(G + "Gun_Hit_Chrono.prefab");
    foreach (UnityEngine.Transform c in root.transform)
        c.gameObject.SetActive(c.name == "Impact flash" || c.name == "Impact sparks");
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, G + "Gun_Hit_Chrono.prefab"); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log += "hit=flash+sparks; ";
}
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(G + "Gun_HitBoss_Chrono.prefab");
    var ripple = root.transform.Find("Ground ripple"); var vortex = root.transform.Find("Electric vortex");
    float dy = -ripple.localPosition.y;
    float dd = -vortex.GetComponent<UnityEngine.ParticleSystem>().main.startDelay.constant;
    foreach (UnityEngine.Transform c in root.transform)
    {
        bool keep = c.name != "Impact flash" && c.name != "Impact sparks";
        c.gameObject.SetActive(keep);
        if (!keep) continue;
        c.localPosition += new UnityEngine.Vector3(0f, dy, 0f);
        var m = c.GetComponent<UnityEngine.ParticleSystem>().main; m.startDelay = UnityEngine.Mathf.Max(0f, m.startDelay.constant + dd);
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, G + "Gun_HitBoss_Chrono.prefab"); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log += "kill dy=" + dy + " dd=" + dd + "; ";
}
var hit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(G + "Gun_Hit_Chrono.prefab");
var kill = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(G + "Gun_HitBoss_Chrono.prefab");
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Gun_Chrono.asset");
void Set(HeroTower.Entities.AttackHitEvent h, bool killVfx)
{
    if (h == null) return;
    h.hitVfxPrefab = hit;
    h.killHitVfxPrefab = killVfx ? kill : null; h.killHitVfxDelay = 0.12f; h.killHitVfxLifetime = 1.5f;
    h.scaleHitVfxByTargetHeight = true;
}
foreach (var (seq, killVfx) in new[] { (w.attackA, true), (w.attackB, true), (w.attackC, true), (w.attackTrap, false) })
{
    if (seq == null || seq.steps.Count == 0) continue;
    var s = seq.steps[0];
    foreach (var h in s.hitEvents) Set(h, killVfx);
    if (s.hasFinalShot) Set(s.finalShotHit, killVfx);
    log += s.animationName + (killVfx ? "+kill " : " ");
}
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssets();
return log;
