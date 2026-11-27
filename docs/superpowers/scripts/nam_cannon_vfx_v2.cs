// Nấm súng: VFX pháo v2 — dựng lại nổ/khói kiểu 2D cartoon bằng texture ChatGPT (Texture/VFX/Enemy/Nam).
// Bỏ phần nổ/khói/vệt Epic Toon FX (layout 3D top-down, văng như nước). Giữ: chớp lửa sprite, tia lửa ETFX.
// Chạy sau nam_cannon_vfx_build.cs + nam_cannon_textures_apply.cs. Chạy lại an toàn.
var log = new System.Text.StringBuilder();
var matDir = "Assets/_Game/Materials/Particle/Nam/";
var vfxDir = "Assets/_Game/Prefabs/Particle/Combat/Nam/";
System.Func<string, UnityEngine.Material> mat = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + n + ".mat");
var mExplo = mat("M_nam_explosion_2x2");
var mSmoke = mat("M_nam_smoke_puff_2x2");

System.Func<float, float, UnityEngine.ParticleSystem.MinMaxCurve> range = (a, b) => new UnityEngine.ParticleSystem.MinMaxCurve(a, b);
System.Func<float, float, UnityEngine.AnimationCurve> line = (a, b) => UnityEngine.AnimationCurve.Linear(0f, a, 1f, b);
System.Func<UnityEngine.Color, float, UnityEngine.Gradient> fade = (c, holdUntil) =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(c, 0f), new UnityEngine.GradientColorKey(c, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(1f, 0f), new UnityEngine.GradientAlphaKey(1f, holdUntil), new UnityEngine.GradientAlphaKey(0f, 1f) });
    return g;
};
System.Action<UnityEngine.ParticleSystem, bool> sheet = (ps, overLife) =>
{
    var ts = ps.textureSheetAnimation;
    ts.enabled = true; ts.mode = UnityEngine.ParticleSystemAnimationMode.Grid;
    ts.numTilesX = 2; ts.numTilesY = 2; ts.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet;
    if (overLife) { ts.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(1f, line(0f, 1f)); ts.startFrame = 0f; }
    else { ts.frameOverTime = 0f; ts.startFrame = range(0f, 3.99f); }
};
// PS 2D: billboard, World, Hierarchy, không shape (trừ khi set), không emission liên tục.
System.Func<UnityEngine.Transform, string, UnityEngine.Material, int, int, UnityEngine.ParticleSystem> makePs = (parent, name, m, layer, order) =>
{
    var old = parent.Find(name);
    if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(parent, false);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    if (r == null) r = go.AddComponent<UnityEngine.ParticleSystemRenderer>();
    ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    r.sharedMaterial = m; r.sortingLayerID = layer; r.sortingOrder = order;
    r.renderMode = UnityEngine.ParticleSystemRenderMode.Billboard;
    var main = ps.main;
    main.loop = false; main.playOnAwake = true; main.duration = 1f;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    main.startSpeed = 0f; main.gravityModifier = 0f;
    var shape = ps.shape; shape.enabled = false;
    var em = ps.emission; em.rateOverTime = 0f;
    return ps;
};
System.Action<UnityEngine.ParticleSystem, float, short> burst = (ps, time, count) =>
    ps.emission.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(time, count) });
System.Action<UnityEngine.ParticleSystem, float> circle = (ps, radius) =>
{
    var shape = ps.shape; shape.enabled = true;
    shape.shapeType = UnityEngine.ParticleSystemShapeType.Circle; shape.radius = radius; shape.radiusThickness = 1f;
};

// ================= NỔ (dựng lại hoàn toàn, kích thước theo đơn vị world, prefab scale 1) =================
var hitPath = vfxDir + "Cannon Hit - Nam.prefab";
var hit = UnityEditor.PrefabUtility.LoadPrefabContents(hitPath);
var refR = hit.transform.Find("Explosion/Fire").GetComponent<UnityEngine.ParticleSystemRenderer>();
int layer = refR.sortingLayerID, baseOrder = refR.sortingOrder;
var sparks = hit.transform.Find("Explosion/Sparks");
sparks.SetParent(hit.transform, true);
sparks.localScale = UnityEngine.Vector3.one * 2.2f;
for (int i = hit.transform.childCount - 1; i >= 0; i--)
{
    var c = hit.transform.GetChild(i);
    if (c != sparks) UnityEngine.Object.DestroyImmediate(c.gameObject);
}
sparks.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = baseOrder + 3;

var smoke = makePs(hit.transform, "Smoke", mSmoke, layer, baseOrder);
{
    var main = smoke.main;
    main.duration = 1.6f; main.startLifetime = range(1.0f, 1.4f); main.startSize = range(1.8f, 2.8f);
    main.startSpeed = range(0.4f, 1.0f); main.startRotation = range(0f, 6.28f);
    main.startColor = new UnityEngine.Color(0.36f, 0.33f, 0.31f, 0.95f);
    burst(smoke, 0.12f, 6); circle(smoke, 0.9f);
    var vel = smoke.velocityOverLifetime; vel.enabled = true; vel.space = UnityEngine.ParticleSystemSimulationSpace.World;
    vel.x = 0f; vel.y = range(1.0f, 1.6f); vel.z = 0f;
    var limit = smoke.limitVelocityOverLifetime; limit.enabled = true; limit.dampen = 0.08f; limit.limit = 0.4f;
    var sol = smoke.sizeOverLifetime; sol.enabled = true; sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, line(0.7f, 1.35f));
    var col = smoke.colorOverLifetime; col.enabled = true; col.color = fade(UnityEngine.Color.white, 0.45f);
    var rol = smoke.rotationOverLifetime; rol.enabled = true; rol.z = range(-0.6f, 0.6f);
    sheet(smoke, false);
}
var small = makePs(hit.transform, "FireballSmall", mExplo, layer, baseOrder + 1);
{
    var main = small.main;
    main.duration = 0.5f; main.startLifetime = range(0.3f, 0.4f); main.startSize = range(1.8f, 2.6f);
    main.startSpeed = range(1.2f, 2.0f); main.startRotation = range(0f, 6.28f);
    burst(small, 0.05f, 3); circle(small, 0.6f);
    var limit = small.limitVelocityOverLifetime; limit.enabled = true; limit.dampen = 0.15f; limit.limit = 0.3f;
    var col = small.colorOverLifetime; col.enabled = true; col.color = fade(UnityEngine.Color.white, 0.75f);
    sheet(small, true);
}
var core = makePs(hit.transform, "Fireball", mExplo, layer, baseOrder + 2);
{
    var main = core.main;
    main.duration = 0.5f; main.startLifetime = 0.42f; main.startSize = 4.6f; main.maxParticles = 1;
    main.startRotation = range(-0.3f, 0.3f);
    burst(core, 0f, 1);
    var sol = core.sizeOverLifetime; sol.enabled = true; sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, line(0.75f, 1.15f));
    var col = core.colorOverLifetime; col.enabled = true; col.color = fade(UnityEngine.Color.white, 0.7f);
    sheet(core, true);
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(hit, hitPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(hit);
log.AppendLine("hit rebuilt (layer " + layer + " order " + baseOrder + ")");

// ================= HỌNG SÚNG: khói cartoon trôi theo nòng (prefab nằm dưới GunBone, scale 2.5, +X = nòng) =================
var muzzlePath = vfxDir + "Cannon Muzzle - Nam Gun.prefab";
var muzzle = UnityEditor.PrefabUtility.LoadPrefabContents(muzzlePath);
var oldSmoke = muzzle.transform.Find("AlongBarrel/Smoke");
if (oldSmoke != null) UnityEngine.Object.DestroyImmediate(oldSmoke.gameObject);
var ring = muzzle.transform.Find("AlongBarrel/Flash/SmokeRing");
if (ring != null) UnityEngine.Object.DestroyImmediate(ring.gameObject);
var flashR = muzzle.transform.Find("FlashSprite").GetComponent<UnityEngine.ParticleSystemRenderer>();
var mSmokeP = makePs(muzzle.transform, "Smoke", mSmoke, flashR.sortingLayerID, flashR.sortingOrder - 1);
{
    var main = mSmokeP.main;
    main.duration = 1f; main.startLifetime = range(0.7f, 1.0f); main.startSize = range(0.55f, 0.85f);
    main.startSpeed = range(0.1f, 0.3f); main.startRotation = range(0f, 6.28f);
    main.startColor = new UnityEngine.Color(0.93f, 0.91f, 0.87f, 0.9f);
    burst(mSmokeP, 0.03f, 4); circle(mSmokeP, 0.12f);
    var vel = mSmokeP.velocityOverLifetime; vel.enabled = true; vel.space = UnityEngine.ParticleSystemSimulationSpace.Local;
    vel.x = range(0.5f, 1.0f); vel.y = range(-0.1f, 0.25f); vel.z = 0f;
    var limit = mSmokeP.limitVelocityOverLifetime; limit.enabled = true; limit.dampen = 0.1f; limit.limit = 0.3f;
    var sol = mSmokeP.sizeOverLifetime; sol.enabled = true; sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, line(0.6f, 1.4f));
    var col = mSmokeP.colorOverLifetime; col.enabled = true; col.color = fade(UnityEngine.Color.white, 0.4f);
    sheet(mSmokeP, false);
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(muzzle, muzzlePath);
UnityEditor.PrefabUtility.UnloadPrefabContents(muzzle);
log.AppendLine("muzzle smoke rebuilt");

// ================= ĐẠN: vệt khói xám mảnh thay vệt ETFX vàng (prefab shell scale 3.5) =================
var bulletPath = "Assets/_Game/Prefabs/Arrow/Bullet_NamEnemy.prefab";
var bullet = UnityEditor.PrefabUtility.LoadPrefabContents(bulletPath);
var shell = bullet.transform.Find("CannonShell");
shell.Find("SmokeTrail").gameObject.SetActive(false);
var shellMain = shell.GetComponent<UnityEngine.ParticleSystem>().main;
shellMain.startSizeMultiplier = 0.55f;
var ballR = shell.Find("Ball").GetComponent<UnityEngine.ParticleSystemRenderer>();
var trail = makePs(shell, "Trail", mSmoke, ballR.sortingLayerID, ballR.sortingOrder - 1);
{
    var main = trail.main;
    main.loop = true; main.duration = 1f; main.maxParticles = 40;
    main.startLifetime = range(0.3f, 0.45f); main.startSize = range(0.16f, 0.24f); main.startRotation = range(0f, 6.28f);
    main.startColor = new UnityEngine.Color(0.86f, 0.84f, 0.8f, 0.8f);
    var em = trail.emission; em.rateOverDistance = 2.5f;
    var sol = trail.sizeOverLifetime; sol.enabled = true; sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, line(1f, 0.35f));
    var col = trail.colorOverLifetime; col.enabled = true; col.color = fade(UnityEngine.Color.white, 0.3f);
    sheet(trail, false);
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(bullet, bulletPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(bullet);
log.AppendLine("bullet trail rebuilt");

// Prefab ETFX để layer Default (vẽ sau nhân vật) → đưa cả bộ lên layer VFX như VFX khác của game.
foreach (var p in new[] { hitPath, muzzlePath, bulletPath })
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(p);
    foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.sortingLayerName = "VFX";
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, p);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}

var data = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Nam_2.asset");
data.rangedAttack.worldTargetVfx.localScale = UnityEngine.Vector3.one;
UnityEditor.EditorUtility.SetDirty(data);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
