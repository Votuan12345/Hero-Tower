// Chụp kiểm tra VFX Nam_Level_3: hàng 1 = quái + chớp cast; hàng 2 = đạn bay (mô phỏng di chuyển); hàng 3 = trúng.
var outPath = "C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/f094bd06-0b03-4a28-9f75-0ca4b1e28658/scratchpad/nam3_check2.png";
System.Func<string, UnityEngine.GameObject> load = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
int S = 300, cols = 5;
var sheet = new UnityEngine.Texture2D(S * cols, S * 3, UnityEngine.TextureFormat.RGBA32, false);
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.18f, 0.2f, 0.24f, 1f);
var rt = new UnityEngine.RenderTexture(S, S, 24); cam.targetTexture = rt;
var tex = new UnityEngine.Texture2D(S, S, UnityEngine.TextureFormat.RGBA32, false);
System.Action<int, int> grab = (row, col) =>
{
    cam.Render(); UnityEngine.RenderTexture.active = rt;
    tex.ReadPixels(new UnityEngine.Rect(0, 0, S, S), 0, 0); tex.Apply();
    sheet.SetPixels(col * S, (2 - row) * S, S, S, tex.GetPixels());
};
System.Action<UnityEngine.GameObject, float> sim = (go, t) =>
{
    foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
        if (ps.transform.parent == null || ps.transform.parent.GetComponent<UnityEngine.ParticleSystem>() == null) ps.Simulate(t, true, true, true);
};

// Hàng 1: quái + cast
var e = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(load("Assets/_Game/Prefabs/Enemies/Nam_Level_3.prefab"), scene);
var sa = e.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(true); sa.Initialize(true);
var cast = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(load("Assets/_Game/Prefabs/Particle/Combat/Nam/Poison Cast - Nam.prefab"), scene);
cast.transform.position = new UnityEngine.Vector3(1.9f, 7f, 0f);
cam.orthographicSize = 5f; cam.transform.position = new UnityEngine.Vector3(0.8f, 4.6f, -20f);
var times = new[] { 0.5f, 0.7f, 0.9f, 0.95f, 1.05f };
for (int c = 0; c < cols; c++)
{
    sa.AnimationState.ClearTracks(); sa.Skeleton.SetToSetupPose(); var te = sa.AnimationState.SetAnimation(0, "fight_co_effect", false); te.MixDuration = 0f; te.TrackTime = times[c]; te.TimeScale = 0f;
    sa.Update(0f); sa.LateUpdate();
    cast.SetActive(times[c] >= 0.9f);
    if (times[c] >= 0.9f) sim(cast, times[c] - 0.9f);
    var orbBone = sa.Skeleton.FindBone("qua_cau");
    var mk = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Quad); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(mk, scene);
    mk.transform.position = sa.transform.TransformPoint(new UnityEngine.Vector3(orbBone.WorldX, orbBone.WorldY, -1f)); mk.transform.localScale = UnityEngine.Vector3.one * 0.25f;
    grab(0, c);
    UnityEngine.Object.DestroyImmediate(mk);
}
UnityEngine.Object.DestroyImmediate(cast);

// Hàng 2: đạn bay sang phải 16 u/s
var orb = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(load("Assets/_Game/Prefabs/Arrow/PoisonOrb_NamEnemy.prefab"), scene);
orb.transform.position = new UnityEngine.Vector3(1.9f, 7f, 0f);
foreach (var ps in orb.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) { ps.Clear(true); }
var shots = new[] { 0.05f, 0.12f, 0.2f, 0.3f, 0.4f };
float tNow = 0f; int shot = 0; float dt = 1f / 60f;
var rootPs = orb.GetComponentInChildren<UnityEngine.ParticleSystem>();
rootPs.Simulate(0f, true, true, true);
while (shot < shots.Length)
{
    tNow += dt;
    orb.transform.position = new UnityEngine.Vector3(1.9f + 30f * tNow, 7f, 0f);
    rootPs.Simulate(dt, true, false, false);
    if (tNow >= shots[shot])
    {
        cam.orthographicSize = 3f; cam.transform.position = orb.transform.position + new UnityEngine.Vector3(-2f, 0f, -20f);
        grab(1, shot); shot++;
    }
}
UnityEngine.Object.DestroyImmediate(orb);
UnityEngine.Object.DestroyImmediate(e);

// Hàng 3: trúng
var hit = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(load("Assets/_Game/Prefabs/Particle/Combat/Nam/Poison Hit - Nam.prefab"), scene);
hit.transform.position = UnityEngine.Vector3.zero;
cam.orthographicSize = 2.5f; cam.transform.position = new UnityEngine.Vector3(0f, 0.5f, -20f);
var ht = new[] { 0.06f, 0.15f, 0.35f, 0.7f, 1.2f };
for (int c = 0; c < cols; c++) { sim(hit, ht[c]); grab(2, c); }

UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
