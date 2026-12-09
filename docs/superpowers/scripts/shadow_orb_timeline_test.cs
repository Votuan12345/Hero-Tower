// Render timeline đòn cầu (Sách B) theo data Weapon_Book_Shadow: hero attack2.1 (skin sách, không mô phỏng lướt),
// tụ lực bám bone vfx_book1, cầu bay từ sách tới quái (xoay theo hướng bay), hit vòm nổ ở GetAttackTargetPosition xấp xỉ.
// Hero nguyên bản quay mặt -X nên quái đặt bên trái. Hàng 1 nền tối, hàng 2 nền be.
var outDir = @"C:/Users/VoTuan/AppData/Local/Temp/claude/s/375208197309/scratchpad/";
var weapon = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ShadowPrince/Weapon_Book_Shadow.asset");
var step = weapon.attackB.steps[0];
var cev = step.vfxEvents.Find(v => v.vfxPrefab != null && v.vfxPrefab.name == "Shadow_BookCharge");
var oev = step.worldTargetVfxEvents[0];
var hit = step.hitEvents[0];
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 6f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
cam.transform.position = new UnityEngine.Vector3(-5f, 3.6f, -20f);
const int W = 480, H = 400;
var rt = new UnityEngine.RenderTexture(W, H, 24); cam.targetTexture = rt;
var enemyPos = new UnityEngine.Vector3(-11f, 0f, 0f);
var times = new[] { 0.15f, 0.3f, 0.42f, 0.47f, 0.56f, 0.68f, 0.78f, 0.84f, 0.95f, 1.15f, 1.45f };
var bgs = new[] { new UnityEngine.Color(0.16f, 0.18f, 0.23f), new UnityEngine.Color(0.91f, 0.88f, 0.78f) };
var sheet = new UnityEngine.Texture2D(W * times.Length, H * 2, UnityEngine.TextureFormat.RGBA32, false);
var log = new System.Text.StringBuilder();
System.Action<UnityEngine.GameObject, float> sim = (go, t) => { foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>()) ps.Simulate(UnityEngine.Mathf.Max(0f, t), false, true); };
System.Func<Spine.Unity.SkeletonAnimation, float, UnityEngine.Vector3> bookAt = (sa, t) =>
{
    var te = sa.AnimationState.SetAnimation(0, step.animationName, false); te.MixDuration = 0f; te.TrackTime = t; te.TimeScale = 0f;
    sa.Update(0f); sa.LateUpdate();
    var b = sa.Skeleton.FindBone("vfx_book1"); return sa.transform.TransformPoint(b.WorldX, b.WorldY, 0f);
};
for (int bi = 0; bi < 2; bi++)
for (int ci = 0; ci < times.Length; ci++)
{
    var T = times[ci];
    cam.backgroundColor = bgs[bi];
    var root = new UnityEngine.GameObject("root");
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
    var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Hero_ShadowPrince.prefab"), scene);
    hero.transform.SetParent(root.transform, false);
    var sa = hero.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
    var skin = new Spine.Skin("combo");
    foreach (var n in new[] { "default", "clothes/co_ao_choang", "weapon/quyen_sach" }) { var sk = sa.Skeleton.Data.FindSkin(n); if (sk != null) skin.AddSkin(sk); }
    sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
    var releaseFrom = bookAt(sa, oev.delay);
    var bookNow = bookAt(sa, T);
    var enemy = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Enemies/Nam_Level_3.prefab"), scene);
    enemy.transform.SetParent(root.transform, false); enemy.transform.position = enemyPos;
    var esa = enemy.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(); if (esa != null) { esa.Initialize(true); esa.Update(0f); esa.LateUpdate(); }
    var er = enemy.GetComponentInChildren<UnityEngine.MeshRenderer>();
    float eh = er != null ? er.bounds.size.y : 4f;
    var targetPos = enemyPos + UnityEngine.Vector3.up * (eh / 2f - 0.25f);
    if (ci == 0 && bi == 0) log.AppendLine($"release from {releaseFrom} orbTarget {enemyPos + oev.worldOffset} hitPos~{targetPos} enemyH~{eh:0.00}");

    if (cev != null && T >= cev.delay && T < cev.delay + cev.autoDisableAfter)
    {
        var anchor = new UnityEngine.GameObject("anchor"); anchor.transform.SetParent(root.transform, false); anchor.transform.position = bookNow;
        var c = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(cev.vfxPrefab, scene);
        c.transform.SetParent(anchor.transform, false); c.transform.localPosition = cev.offset; c.transform.localScale = cev.localScale;
        sim(c, T - cev.delay);
    }
    if (T >= oev.delay && T < oev.delay + oev.autoDestroyAfter)
    {
        var to = enemyPos + oev.worldOffset;
        var p = HeroTower.Player.WorldVfxTravel.Evaluate(releaseFrom, to, (T - oev.delay) / oev.travelDuration);
        var o = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(oev.vfxPrefab, scene);
        o.transform.SetParent(root.transform, false); o.transform.position = p;
        o.transform.rotation = UnityEngine.Quaternion.Euler(0f, 0f, HeroTower.Player.WorldVfxTravel.HeadingDegrees(releaseFrom, to));
        sim(o, T - oev.delay);
    }
    if (T >= hit.delay && hit.hitVfxPrefab != null)
    {
        var h = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(hit.hitVfxPrefab, scene);
        h.transform.SetParent(root.transform, false); h.transform.position = targetPos;
        sim(h, T - hit.delay);
    }
    cam.Render();
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
    sheet.SetPixels(ci * W, (1 - bi) * H, W, H, tex.GetPixels());
    UnityEngine.Object.DestroyImmediate(root);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "shadow_orb_timeline.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
log.AppendLine("frames " + string.Join(" ", System.Array.ConvertAll(times, x => x.ToString("0.00"))));
System.IO.File.WriteAllText(outDir + "shadow_orb_timeline.txt", log.ToString());
return log.ToString();
