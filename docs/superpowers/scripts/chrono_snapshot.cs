// Chụp Hero_Default vs Hero_ChronoKnight (preview scene): idle, súng lúc bắn, bay; đánh dấu đỏ = GunMuzzle (bone5), xanh = bone4.
var outDir = @"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\";
var log = "";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 4.6f;
cam.transform.position = new UnityEngine.Vector3(-0.8f, 3.6f, -20f);
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.18f, 0.2f, 0.24f, 1f);
const int S = 360;
var rt = new UnityEngine.RenderTexture(S, S, 24);
cam.targetTexture = rt;
var shots = new (string prefab, string clothes, string weapon, string anim, float t)[]
{
    ("Hero_Default", "clothes/original", "weapon/bow_1", "idle", 0f),
    ("Hero_ChronoKnight", "clothes/skin_giap", "weapon/unarmed", "idle", 0f),
    ("Hero_ChronoKnight", "clothes/skin_giap", "weapon/gun", "anim_vk_moi/ban_sung1", 0.6f),
    ("Hero_ChronoKnight", "clothes/skin_giap", "weapon/gun", "anim_vk_moi/ban_sung3", 1.167f),
    ("Hero_ChronoKnight", "clothes/skin_swing", "weapon/sword_kiem", "idle", 0.3f),
    ("Hero_ChronoKnight", "clothes/skin_swing", "weapon/gun", "anim_vk_moi/fly", 0.3f),
};
var sheet = new UnityEngine.Texture2D(S * shots.Length, S, UnityEngine.TextureFormat.RGBA32, false);
for (int i = 0; i < shots.Length; i++)
{
    var sh = shots[i];
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/" + sh.prefab + ".prefab");
    var e = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
    var sa = e.GetComponent<Spine.Unity.SkeletonAnimation>();
    sa.Initialize(true);
    var data = sa.Skeleton.Data;
    var skin = new Spine.Skin("combo");
    foreach (var n in new[] { "default", sh.clothes, sh.weapon }) { var sk = data.FindSkin(n); if (sk != null) skin.AddSkin(sk); else log += "noskin " + n + "; "; }
    sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
    sa.AnimationState.ClearTracks(); sa.Skeleton.SetToSetupPose();
    var te = sa.AnimationState.SetAnimation(0, sh.anim, false); te.MixDuration = 0f; te.TrackTime = sh.t; te.TimeScale = 0f;
    sa.Update(0f); sa.LateUpdate();
    cam.Render();
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(S, S, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, S, S), 0, 0);
    foreach (var (bn, col) in new[] { ("bone5", UnityEngine.Color.red), ("bone4", UnityEngine.Color.cyan), ("charge_point", UnityEngine.Color.yellow), ("bone2", UnityEngine.Color.green), ("bone6", UnityEngine.Color.magenta) })
    {
        var b = sa.Skeleton.FindBone(bn); if (b == null) continue;
        var w = sa.transform.TransformPoint(new UnityEngine.Vector3(b.WorldX, b.WorldY, 0));
        var sp = cam.WorldToScreenPoint(w);
        for (int dx = -4; dx <= 4; dx++) for (int dy = -1; dy <= 1; dy++) { tex.SetPixel((int)sp.x + dx, (int)sp.y + dy, col); tex.SetPixel((int)sp.x + dy, (int)sp.y + dx, col); }
        if (bn == "bone5") log += sh.anim + " bone5 local=" + e.transform.InverseTransformPoint(w) + "; ";
    }
    var tipT = e.transform.Find("GunMuzzle/Tip");
    var b2 = sa.Skeleton.FindBone("bone2");
    if (tipT != null && b2 != null)
    {
        var rr = b2.WorldRotationX * UnityEngine.Mathf.Deg2Rad; var lp = tipT.localPosition;
        var tw = sa.transform.TransformPoint(new UnityEngine.Vector3(b2.WorldX + lp.x * UnityEngine.Mathf.Cos(rr) - lp.y * UnityEngine.Mathf.Sin(rr), b2.WorldY + lp.x * UnityEngine.Mathf.Sin(rr) + lp.y * UnityEngine.Mathf.Cos(rr), 0));
        var tsp = cam.WorldToScreenPoint(tw);
        for (int dx = -7; dx <= 7; dx++) for (int dy = -2; dy <= 2; dy++) { tex.SetPixel((int)tsp.x + dx, (int)tsp.y + dy, UnityEngine.Color.white); tex.SetPixel((int)tsp.x + dy, (int)tsp.y + dx, UnityEngine.Color.white); }
    }
    tex.Apply();
    sheet.SetPixels(i * S, 0, S, S, tex.GetPixels());
    var bounds = e.GetComponent<UnityEngine.MeshRenderer>().bounds;
    log += sh.prefab + "/" + sh.anim + " bounds=" + bounds.size + "\n";
    UnityEngine.Object.DestroyImmediate(e);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "chrono_snapshot.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
System.IO.File.WriteAllText(outDir + "chrono_snapshot.txt", log);
return "ok";
