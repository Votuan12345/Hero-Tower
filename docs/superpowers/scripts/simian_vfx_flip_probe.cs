// Probe: bounds của particle dưới Model scale âm/dương (giống SetFacing) để xem particle có lật/giữ cỡ đúng không.
var log = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
string[] paths = {
    "Assets/_Game/Model_Spine/Character/Divine Simian/Particle Systems/vfx_attack1.prefab",
    "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Sword/AttackFlipbooks/eff_sword_attacks_1.prefab" };
foreach (var p in paths)
foreach (var mx in new[] { -0.7f, 0.7f })
foreach (var ex in new[] { -0.34f, 0.34f })
foreach (var t in new[] { 0.05f, 0.2f })
{
    var model = new GameObject("Model"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(model, scene);
    model.transform.localScale = new Vector3(mx, 0.7f, 0.7f);
    var slot = new GameObject("SlotVFX").transform; slot.SetParent(model.transform, false); slot.localScale = Vector3.one * 2.857f;
    var go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(p), slot);
    go.transform.localPosition = new Vector3(-1.935f, 3.019f, 0f); go.transform.localScale = new Vector3(ex, 0.34f, 0.34f);
    var ps = go.GetComponentInChildren<ParticleSystem>();
    ps.Simulate(t, true, true);
    var parts = new ParticleSystem.Particle[4]; int n = ps.GetParticles(parts);
    var r = ps.GetComponent<ParticleSystemRenderer>();
    var mesh = new Mesh(); r.BakeMesh(mesh, true);
    var b = mesh.bounds;
    float minX = float.MaxValue, maxX = float.MinValue; int idxMin = -1;
    var verts = mesh.vertices; var uvs = mesh.uv;
    for (int i = 0; i < verts.Length; i++) { if (verts[i].x < minX) { minX = verts[i].x; idxMin = i; } if (verts[i].x > maxX) maxX = verts[i].x; }
    log.AppendLine(System.IO.Path.GetFileNameWithoutExtension(p) + " model.x=" + mx + " evt.x=" + ex + " t=" + t + " n=" + n
        + (n > 0 ? " pPos=" + parts[0].position + " pSize=" + parts[0].GetCurrentSize3D(ps) : "")
        + " bakedWorld center=" + b.center + " size=" + b.size + " uvAtMinX=" + (idxMin >= 0 && uvs.Length > idxMin ? uvs[idxMin].ToString() : "-")
        + " mode=" + r.renderMode + "/" + r.alignment + " space=" + ps.main.simulationSpace);
    UnityEngine.Object.DestroyImmediate(model);
}
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\276879827534\scratchpad\simian_flip_probe.txt", log.ToString());
return "ok";
