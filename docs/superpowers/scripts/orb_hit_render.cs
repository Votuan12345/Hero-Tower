// Render hit cầu tại tâm quái (Nam_Level_3), theo mốc thời gian. Hàng: Shadow_OrbBurstAir (×1.4 trong prefab) / Arcane Hit gốc của quái.
// Tâm = chân + (chiều cao chữ sức mạnh / 2 − 0.25), như BaseEntity.GetAttackTargetPosition khi chiều cao tính tương đối.
var outPath = @"G:/Project Unity/Hero Tower/docs/superpowers/vfx-briefs/shadow_prince/orb_hit_compare.png";
var paths = new[]
{
    "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/Shadow_OrbBurstAir.prefab",
    "Assets/_Game/Prefabs/Particle/Combat/Nam/Arcane Hit - Nam Range.prefab",
};
var times = new[] { 0.03f, 0.08f, 0.15f, 0.25f, 0.4f, 0.6f };
var bgs = new[] { new UnityEngine.Color(0.16f, 0.18f, 0.23f), new UnityEngine.Color(0.91f, 0.88f, 0.78f) };
const int W = 300, H = 340;
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 5.5f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
cam.transform.position = new UnityEngine.Vector3(0f, 4f, -20f);
var rt = new UnityEngine.RenderTexture(W, H, 24); cam.targetTexture = rt;
var sheet = new UnityEngine.Texture2D(W * times.Length, H * paths.Length * bgs.Length, UnityEngine.TextureFormat.RGBA32, false);
var log = new System.Text.StringBuilder();
int row = 0;
for (int pi = 0; pi < paths.Length; pi++)
for (int bi = 0; bi < bgs.Length; bi++, row++)
for (int ti = 0; ti < times.Length; ti++)
{
    cam.backgroundColor = bgs[bi];
    var enemy = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Enemies/Nam_Level_3.prefab"), scene);
    var esa = enemy.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(); if (esa != null) { esa.Initialize(true); esa.Update(0f); esa.LateUpdate(); }
    var pd = enemy.GetComponentInChildren<HeroTower.Map.PowerDisplay>(true);
    if (pd != null) pd.gameObject.SetActive(false);
    float h = pd != null ? pd.transform.position.y - enemy.transform.position.y : 6f;
    var center = enemy.transform.position + UnityEngine.Vector3.up * (h / 2f - 0.25f);
    var fx = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(paths[pi]), scene);
    fx.transform.position = center;
    foreach (var ps in fx.GetComponentsInChildren<UnityEngine.ParticleSystem>()) { ps.useAutoRandomSeed = false; }
    foreach (var ps in fx.GetComponentsInChildren<UnityEngine.ParticleSystem>())
        if (ps.transform.parent == fx.transform || ps.transform == fx.transform) ps.Simulate(times[ti], true, true);
    if (row == 0 && ti == 0) log.AppendLine($"enemy h={h:0.00} center={center}");
    cam.Render();
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
    sheet.SetPixels(ti * W, (paths.Length * bgs.Length - 1 - row) * H, W, H, tex.GetPixels());
    UnityEngine.Object.DestroyImmediate(fx); UnityEngine.Object.DestroyImmediate(enemy);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
log.AppendLine("times " + string.Join(" ", times));
return log.ToString();
