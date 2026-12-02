// Chỉ đổi tốc độ phát vệt chém đòn B (SlashB_Chrono, ChopB_Chrono); giữ mọi chỉnh sửa khác trong prefab.
const float speed = 1.15f;
var log = "";
foreach (var name in new[] { "SlashB_Chrono", "ChopB_Chrono" })
{
    var path = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Sword/" + name + ".prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var m = ps.main;
        if (ps.gameObject == root) { m.duration = 0.984f / speed; continue; }
        log += name + "/" + ps.name + " " + m.simulationSpeed + "->" + speed + "; ";
        m.simulationSpeed = speed;
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
return log;
