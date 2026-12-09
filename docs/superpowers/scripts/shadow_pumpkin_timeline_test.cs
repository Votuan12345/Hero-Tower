// Render timeline đòn bí ngô (Sách A) theo đúng thông số prefab Shadow_PumpkinDrop + hit delay trong Weapon_Book_Shadow.
// Mốc t tính từ đầu step attack1.1. Hàng 1 nền tối, hàng 2 nền be.
var outDir = @"C:/Users/VoTuan/AppData/Local/Temp/claude/s/375208197309/scratchpad/";
var weapon = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ShadowPrince/Weapon_Book_Shadow.asset");
var step = weapon.attackA.steps[0];
var wev = step.worldTargetVfxEvents[0];
var hitT = step.hitEvents[0].delay;
var dropPrefab = wev.vfxPrefab;
var view = dropPrefab.GetComponent<HeroTower.Hero.PumpkinDropView>();
var so = new UnityEditor.SerializedObject(view);
float dropH = so.FindProperty("dropHeight").floatValue, tsc = so.FindProperty("appearTimeScale").floatValue,
      hold = so.FindProperty("hold").floatValue, fall = so.FindProperty("fall").floatValue,
      impactDelay = so.FindProperty("impactDelay").floatValue;
var boomPrefab = (UnityEngine.GameObject)so.FindProperty("explosionPrefab").objectReferenceValue;
var boomScale = so.FindProperty("explosionScale").vector3Value;
var pumpkinSrc = dropPrefab.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(true);
var appear = pumpkinSrc.skeletonDataAsset.GetSkeletonData(true).FindAnimation("vfx_xh_bingo").Duration / tsc;
float landT = wev.delay + appear + hold + fall, boomT = landT + impactDelay;
var info = $"spawn {wev.delay:0.000} appearEnd {wev.delay + appear:0.000} fallStart {wev.delay + appear + hold:0.000} land {landT:0.000} explode {boomT:0.000} HIT {hitT:0.000} | dropH {dropH} tsc {tsc} hold {hold} fall {fall} impactDelay {impactDelay}";

var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 7f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
cam.transform.position = new UnityEngine.Vector3(0f, 5f, -20f);
const int W = 360, H = 400;
var rt = new UnityEngine.RenderTexture(W, H, 24);
cam.targetTexture = rt;
var times = new[] { landT - 0.06f, landT + 0.06f, landT + 0.15f, boomT + 0.02f, boomT + 0.07f, boomT + 0.14f, boomT + 0.25f, boomT + 0.4f, boomT + 0.6f, boomT + 0.9f, boomT + 1.2f };
var bgs = new[] { new UnityEngine.Color(0.16f, 0.18f, 0.23f), new UnityEngine.Color(0.91f, 0.88f, 0.78f) };
var sheet = new UnityEngine.Texture2D(W * times.Length, H * bgs.Length, UnityEngine.TextureFormat.RGBA32, false);
for (int bi = 0; bi < bgs.Length; bi++)
for (int ci = 0; ci < times.Length; ci++)
{
    var T = times[ci];
    cam.backgroundColor = bgs[bi];
    var root = new UnityEngine.GameObject("root");
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
    var enemy = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Enemies/Nam_Level_3.prefab"), scene);
    enemy.transform.SetParent(root.transform, false);
    var esa = enemy.GetComponentInChildren<Spine.Unity.SkeletonAnimation>();
    if (esa != null) { esa.Initialize(true); esa.Update(0f); esa.LateUpdate(); }
    var lt = T - wev.delay;
    if (lt >= 0f && T < boomT)
    {
        var drop = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(dropPrefab, scene);
        drop.transform.SetParent(root.transform, false);
        drop.transform.localPosition = wev.worldOffset;
        var sa = drop.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(true);
        sa.Initialize(true);
        float y;
        if (lt < appear) { var te = sa.AnimationState.SetAnimation(0, "vfx_xh_bingo", false); te.TrackTime = lt * tsc; te.TimeScale = 0f; y = dropH; }
        else
        {
            var te = sa.AnimationState.SetAnimation(0, "idle_bingo", true); te.TrackTime = lt - appear; te.TimeScale = 0f;
            var p = UnityEngine.Mathf.Clamp01((lt - appear - hold) / fall);
            y = dropH * (1f - p * p);
            var since = lt - appear - hold - fall;
            if (since > 0f)
            {
                var sq = so.FindProperty("landSquash").vector2Value; var sw = so.FindProperty("burstSwell").vector2Value; var por = so.FindProperty("squashPortion").floatValue;
                var a = impactDelay * por; UnityEngine.Vector2 f;
                if (since < a) { var q = since / a; q = 1f - (1f - q) * (1f - q); f = UnityEngine.Vector2.Lerp(UnityEngine.Vector2.one, sq, q); }
                else { var q = (since - a) / (impactDelay - a); q = q * q; f = UnityEngine.Vector2.Lerp(sq, sw, q); }
                var bs = pumpkinSrc.transform.localScale; sa.transform.localScale = new UnityEngine.Vector3(bs.x * f.x, bs.y * f.y, bs.z);
            }
        }
        sa.transform.localPosition = new UnityEngine.Vector3(0f, y, 0f);
        sa.Update(0f); sa.LateUpdate();
    }
    if (T >= boomT && boomPrefab != null)
    {
        var boom = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(boomPrefab, scene);
        boom.transform.SetParent(root.transform, false);
        boom.transform.localScale = boomScale;
        foreach (var ps in boom.GetComponentsInChildren<UnityEngine.ParticleSystem>()) ps.Simulate(T - boomT, false, true);
    }
    cam.Render();
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
    sheet.SetPixels(ci * W, (bgs.Length - 1 - bi) * H, W, H, tex.GetPixels());
    UnityEngine.Object.DestroyImmediate(root);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "shadow_pumpkin_timeline.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
var times2 = string.Join(" ", System.Array.ConvertAll(times, x => x.ToString("0.00")));
System.IO.File.WriteAllText(outDir + "shadow_pumpkin_timeline.txt", info + "\nframes: " + times2);
return info + " | frames " + times2;
