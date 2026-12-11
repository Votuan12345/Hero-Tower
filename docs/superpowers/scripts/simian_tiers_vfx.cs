// Khỉ bậc 2/3 — VFX đổi màu (bước 2). Flipbook đã đổi màu bằng simian_tiers_recolor_tex.py → Particle Systems/Tiers/.
// Dựng <vfx>_T2/_T3 (prefab + mat) ghi đè tại chỗ (giữ GUID), rồi trỏ data bậc 2/3 theo propertyPath của bậc 1.
// Lớp phụ (cánh sen, lá trúc, ...) thêm sau khi có texture Codex.
const string D = "Assets/_Game/Data/Configs/Hero/DivineSimian/";
const string PS = "Assets/_Game/Model_Spine/Character/Divine Simian/Particle Systems/";
const string O = PS + "Tiers/";
var log = new System.Text.StringBuilder();
UnityEditor.AssetDatabase.Refresh();

var remapByTier = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.Dictionary<string, string>>
{
    { 2, new System.Collections.Generic.Dictionary<string, string>() },
    { 3, new System.Collections.Generic.Dictionary<string, string>() },
};

foreach (var name in new[] { "vfx_attack1", "vfx_attack2.1", "vfx_attack2.3", "vfx_attack4.0", "vfx_attack4.1" })
{
    var srcTexPath = PS + name + "_Flipbook.png";
    var srcImp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(srcTexPath);
    var srcMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(PS + name + ".mat");
    foreach (var t in new[] { 2, 3 })
    {
        var tag = "_T" + t;
        // texture: cùng thiết lập import với bản gốc
        var texPath = O + name + tag + "_Flipbook.png";
        var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texPath);
        if (imp == null) throw new System.Exception("missing " + texPath);
        var settings = new UnityEditor.TextureImporterSettings(); srcImp.ReadTextureSettings(settings); imp.SetTextureSettings(settings);
        imp.SetPlatformTextureSettings(srcImp.GetDefaultPlatformTextureSettings());
        foreach (var plat in new[] { "Android", "iPhone" }) { var ps = srcImp.GetPlatformTextureSettings(plat); if (ps.overridden) imp.SetPlatformTextureSettings(ps); }
        imp.SaveAndReimport();

        // material
        var matPath = O + name + tag + ".mat";
        var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
        if (mat == null) { mat = new UnityEngine.Material(srcMat); UnityEditor.AssetDatabase.CreateAsset(mat, matPath); }
        else mat.CopyPropertiesFromMaterial(srcMat);
        mat.mainTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath);
        UnityEditor.EditorUtility.SetDirty(mat);

        // prefab: ghi đè nội dung, giữ .meta
        var src = PS + name + ".prefab";
        var dst = O + name + tag + ".prefab";
        if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(dst) != null) { System.IO.File.Copy(src, dst, true); UnityEditor.AssetDatabase.ImportAsset(dst, UnityEditor.ImportAssetOptions.ForceUpdate); }
        else if (!UnityEditor.AssetDatabase.CopyAsset(src, dst)) throw new System.Exception("copy " + src);
        var root = UnityEditor.PrefabUtility.LoadPrefabContents(dst);
        int swapped = 0;
        try
        {
            foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] == srcMat) { mats[i] = mat; swapped++; }
                r.sharedMaterials = mats;
            }
            UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, dst);
        }
        finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
        log.Append(name + tag + " mats " + swapped + "; ");
        remapByTier[t][src] = dst;
    }
}

// data: ref theo bậc 1 cùng propertyPath
void rewire(string srcAsset, string dstAsset, System.Collections.Generic.Dictionary<string, string> remap)
{
    var s1 = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(srcAsset));
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(dstAsset));
    var it = s1.GetIterator(); int n = 0;
    while (it.Next(true))
    {
        if (it.propertyType != UnityEditor.SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
        if (!remap.TryGetValue(UnityEditor.AssetDatabase.GetAssetPath(it.objectReferenceValue), out var np)) continue;
        var target = so.FindProperty(it.propertyPath);
        if (target == null) { log.Append("MISSING " + it.propertyPath + "; "); continue; }
        target.objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(np);
        n++;
    }
    so.ApplyModifiedPropertiesWithoutUndo();
    log.Append(System.IO.Path.GetFileNameWithoutExtension(dstAsset) + " refs " + n + "; ");
}
foreach (var t in new[] { 2, 3 })
{
    rewire(D + "Weapon_Staff_Simian.asset", D + "Weapon_Staff_Simian_" + t + ".asset", remapByTier[t]);
    rewire(D + "Weapon_Cloud_Simian1.asset", D + "Weapon_Cloud_Simian_" + t + ".asset", remapByTier[t]);
}
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\simian_tiers_vfx.txt", log.ToString());
return log.ToString();
