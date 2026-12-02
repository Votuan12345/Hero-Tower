// Xoá asset theo nấc + VFX chém bổ cyan cũ của Chrono (user đồng ý 2026-12-02). Giữ Chop2_*.
var log = "";
const string D = "Assets/_Game/Data/Configs/Hero/ChronoKnight/";
const string P = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Sword/";
var paths = new System.Collections.Generic.List<string>();
foreach (var n in new[] { "Weapon_Sword_2_Chrono", "Weapon_Sword_3_Chrono", "Weapon_Gun_2_Chrono", "Weapon_Gun_3_Chrono", "Skin_Armor_2_Chrono", "Skin_Armor_3_Chrono" }) paths.Add(D + n + ".asset");
foreach (var part in new[] { "Slash", "Shafts", "Crater" }) for (int t = 1; t <= 3; t++) paths.Add(P + "Chop " + part + "_T" + t + "_Chrono.prefab");
paths.Add(P + "Chop_GroundBurst_Chrono.prefab");
paths.Add(P + "Materials");
paths.Add(P + "Textures");
foreach (var p in paths)
{
    if (!System.IO.File.Exists(p) && !System.IO.Directory.Exists(p)) { log += "skip " + p + "; "; continue; }
    log += (UnityEditor.AssetDatabase.DeleteAsset(p) ? "del " : "FAIL ") + System.IO.Path.GetFileName(p) + "; ";
}
UnityEditor.AssetDatabase.SaveAssets();
return log;
