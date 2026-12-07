// VFX Codex của Divine Simian: Mesh + căn View không lật theo Model khi hero quay mặt → đổi sang Billboard + căn Local (giống flipbook kiếm Chrono).
// Max Particle Size 0.5 → 1 (giống Chrono): VFX to bị kẹp theo chiều cao màn hình.
const string Dir = "Assets/_Game/Model_Spine/Character/Divine Simian/Particle Systems/";
var log = new System.Text.StringBuilder();
foreach (var n in new[] { "vfx_attack1", "vfx_attack2.1", "vfx_attack2.3", "vfx_attack4.0", "vfx_attack4.1" })
{
    var path = Dir + n + ".prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    foreach (var r in root.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true))
    {
        log.AppendLine(n + " " + r.renderMode + "/" + r.alignment + " -> Billboard/Local");
        r.renderMode = UnityEngine.ParticleSystemRenderMode.Billboard;
        r.alignment = UnityEngine.ParticleSystemRenderSpace.Local;
        r.maxParticleSize = 1f;
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\276879827534\scratchpad\simian_vfx_local_align.txt", log.ToString());
return "ok";
