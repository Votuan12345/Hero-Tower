// 2026-12-07: phóng to VFX súng Chrono ×1.3 (đạn, nổ nòng, hit, nổ đất, tụ lực) + khiên boss bao quanh hero.
// Ghi giá trị tuyệt đối (gốc user chỉnh tay × 1.3) nên chạy lại vẫn ra cùng kết quả. Runtime: event.localScale ghi đè scale gốc prefab;
// đạn lấy scale từ Weapon.flyArrowTransform; hit/nổ đất lấy scale gốc prefab.
const string WP = "Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Gun_Chrono.asset";
const string D = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Gun/";
const float K = 1.3f;
const float ShieldScale = 2.5f;          // gốc 1.8
const float ShieldOffsetY = -0.52f;      // gốc -0.111: hạ vòng đáy xuống ngang chân
const float MuzzleShotOffsetX = -2.51f;  // gốc -2: giữ tâm chớp nòng (con ở x≈1.7) đứng yên khi phóng to
var log = new System.Text.StringBuilder();
var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(WP));
void Set(string path, Vector3 v) { var p = so.FindProperty(path); log.AppendLine(path + " " + p.vector3Value + " -> " + v); p.vector3Value = v; }
Set("flyArrowTransform.localScale", Vector3.one * K);
foreach (var a in new[] { "attackA", "attackB", "attackTrap" })
{
    var e = a + ".steps.Array.data[0].releaseVfxEvents.Array.data[0].";
    Set(e + "localScale", Vector3.one * K);
    Set(e + "offset", new Vector3(MuzzleShotOffsetX, 0f, 0f));
}
const string C = "attackC.steps.Array.data[0].";
Set(C + "vfxEvents.Array.data[0].localScale", Vector3.one * K);                       // Gun_Charge_Chrono
Set(C + "vfxEvents.Array.data[1].localScale", Vector3.one * ShieldScale);             // Gun_Shield_Chrono
Set(C + "vfxEvents.Array.data[1].offset", new Vector3(0f, ShieldOffsetY, 0f));
Set(C + "releaseVfxEvents.Array.data[0].localScale", Vector3.one * 2.2f * K);        // Gun_Muzzle_Chrono
Set(C + "finalReleaseVfxEvents.Array.data[0].localScale", Vector3.one * 2.9f * K);   // viên cuối
so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.AssetDatabase.SaveAssetIfDirty(so.targetObject);
foreach (var (n, s) in new[] { ("Gun_Hit_Chrono", 0.6f * K), ("Gun_HitBoss_Chrono", 2.4f * K), ("Gun_GroundBurst_Chrono", 2.4f * K) })
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(D + n + ".prefab");
    log.AppendLine(n + " root " + root.transform.localScale + " -> " + s);
    root.transform.localScale = Vector3.one * s;
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, D + n + ".prefab"); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
return log.ToString();
