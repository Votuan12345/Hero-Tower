// Pháp sư Nấm: VFX tụ lực phủ kín màn / ra tia dài khi anchor trượng bị lật (scale X = -1, BoneFollower followSkeletonFlip).
// Gốc: particle đang bay + Scaling Mode = Hierarchy dưới scale âm. Sửa: Scaling Mode = Local cho các lớp lỗi (đã quét bằng ảnh khi lật).
// Đồng thời hoàn tác mage_vfx_replace_cfxr_mats.cs (trả material CFXR, tắt custom vertex stream, xoá M_Mage_*). Chạy lại an toàn.
var log = new System.Text.StringBuilder();
var G = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/";
var oldStar = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(G + "cfxr magic star hdr ab.mat");
var oldGlow = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(G + "cfxr proc glow soft add.mat");
var newStar = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/_Game/Materials/Particle/Nam/M_Mage_Star.mat");
var newGlow = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/_Game/Materials/Particle/Nam/M_Mage_GlowAdd.mat");

var localScaling = new System.Collections.Generic.Dictionary<string, string[]> {
    { "Assets/_Game/Prefabs/Particle/Combat/Nam/Arcane Charge - Nam Range.prefab", new[] { "Source/Small glows", "Stars" } },
    { "Assets/_Game/Prefabs/Particle/Combat/Nam/Poison Charge - Nam.prefab", new[] { "Source/Small glows", "Stars" } },
    { "Assets/_Game/Prefabs/Particle/Combat/Nam/Arcane Hit - Nam Range.prefab", new[] { "Sparks" } } };

var prefabs = new[] {
    "Assets/_Game/Prefabs/Particle/Combat/Nam/Arcane Charge - Nam Range.prefab",
    "Assets/_Game/Prefabs/Particle/Combat/Nam/Arcane Cast - Nam Range.prefab",
    "Assets/_Game/Prefabs/Particle/Combat/Nam/Arcane Hit - Nam Range.prefab",
    "Assets/_Game/Prefabs/Arrow/ArcaneOrb_NamEnemy.prefab",
    "Assets/_Game/Prefabs/Particle/Combat/Nam/Poison Charge - Nam.prefab",
    "Assets/_Game/Prefabs/Particle/Combat/Nam/Poison Cast - Nam.prefab",
    "Assets/_Game/Prefabs/Particle/Combat/Nam/Poison Hit - Nam.prefab",
    "Assets/_Game/Prefabs/Arrow/PoisonOrb_NamEnemy.prefab" };
foreach (var path in prefabs)
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    bool changed = false;
    foreach (var r in root.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true))
    {
        var rel = UnityEditor.AnimationUtility.CalculateTransformPath(r.transform, root.transform);
        UnityEngine.Material back = (newStar != null && r.sharedMaterial == newStar) ? oldStar : (newGlow != null && r.sharedMaterial == newGlow) ? oldGlow : null;
        if (back != null)
        {
            r.sharedMaterial = back;
            var so = new UnityEditor.SerializedObject(r);
            so.FindProperty("m_UseCustomVertexStreams").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            changed = true;
            log.AppendLine("  revert " + System.IO.Path.GetFileNameWithoutExtension(path) + " / " + rel + " → " + back.name);
        }
        if (localScaling.ContainsKey(path) && System.Array.IndexOf(localScaling[path], rel) >= 0)
        {
            var m = r.GetComponent<UnityEngine.ParticleSystem>().main;
            m.scalingMode = UnityEngine.ParticleSystemScalingMode.Local;
            changed = true;
            log.AppendLine("  scalingMode Local " + System.IO.Path.GetFileNameWithoutExtension(path) + " / " + rel);
        }
    }
    if (changed) UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
foreach (var p in new[] { "Assets/_Game/Materials/Particle/Nam/M_Mage_Star.mat", "Assets/_Game/Materials/Particle/Nam/M_Mage_GlowAdd.mat" })
    if (UnityEditor.AssetDatabase.DeleteAsset(p)) log.AppendLine("  deleted " + p);
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "mage_flip_fix.txt"), log.ToString());
return log.ToString();
