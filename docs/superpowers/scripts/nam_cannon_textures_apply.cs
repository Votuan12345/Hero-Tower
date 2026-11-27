// Gắn 4 texture ChatGPT vẽ (Texture/VFX/Enemy/Nam) vào bộ VFX pháo của Nấm súng.
// Chạy SAU nam_cannon_vfx_build.cs. Chạy lại an toàn (tạo mới phần FlashSprite/Ball nếu thiếu, ghi đè material).
var log = new System.Text.StringBuilder();
var texDir = "Assets/_Game/Texture/VFX/Enemy/Nam/";
var matDir = "Assets/_Game/Materials/Particle/Nam/";
var vfxDir = "Assets/_Game/Prefabs/Particle/Combat/Nam/";
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/_Game/Materials/Particle/Nam")) UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Materials/Particle", "Nam");

foreach (var n in new[] { "nam_cannonball", "nam_muzzle_flash_2x2", "nam_smoke_puff_2x2", "nam_explosion_2x2" })
{
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texDir + n + ".png");
    imp.alphaIsTransparency = true;
    imp.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    imp.SaveAndReimport();
}

// Material: copy material khói alpha-blend của Epic Toon FX (URP Particles/Unlit), chỉ đổi texture.
var smokeSrc = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Epic Toon FX/Prefabs/Environment/Smoke/White/SmokeBurstWhite.prefab")
    .transform.Find("Clouds").GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial;
System.Func<string, UnityEngine.Material> mat = n =>
{
    var path = matDir + "M_" + n + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(smokeSrc); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    else m.CopyPropertiesFromMaterial(smokeSrc);
    var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texDir + n + ".png");
    if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
    if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", UnityEngine.Color.white);
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
};
var mBall = mat("nam_cannonball");
var mFlash = mat("nam_muzzle_flash_2x2");
var mSmoke = mat("nam_smoke_puff_2x2");
var mExplo = mat("nam_explosion_2x2");
log.AppendLine("smoke src shader=" + smokeSrc.shader.name);

System.Action<UnityEngine.ParticleSystem, bool> sheet2x2 = (ps, playOverLife) =>
{
    var ts = ps.textureSheetAnimation;
    ts.enabled = true;
    ts.mode = UnityEngine.ParticleSystemAnimationMode.Grid;
    ts.numTilesX = 2; ts.numTilesY = 2;
    ts.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet;
    if (playOverLife)
    {
        ts.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, 0f, 1f, 1f));
        ts.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    }
    else
    {
        ts.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
        ts.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 3.99f);
    }
};
System.Action<UnityEngine.ParticleSystem, UnityEngine.Material, bool> retexture = (ps, m, playOverLife) =>
{
    ps.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = m;
    sheet2x2(ps, playOverLife);
};
System.Func<UnityEngine.Transform, string, UnityEngine.ParticleSystemRenderer, int, UnityEngine.ParticleSystem> newPs = (parent, name, sortingFrom, orderOffset) =>
{
    var t = parent.Find(name);
    if (t == null) { t = new UnityEngine.GameObject(name).transform; t.SetParent(parent, false); }
    t.localPosition = UnityEngine.Vector3.zero; t.localRotation = UnityEngine.Quaternion.identity; t.localScale = UnityEngine.Vector3.one;
    var ps = t.GetComponent<UnityEngine.ParticleSystem>();
    if (ps == null) ps = t.gameObject.AddComponent<UnityEngine.ParticleSystem>();
    var r = t.GetComponent<UnityEngine.ParticleSystemRenderer>();
    if (r == null) r = t.gameObject.AddComponent<UnityEngine.ParticleSystemRenderer>();
    r.sortingLayerID = sortingFrom.sortingLayerID;
    r.sortingOrder = sortingFrom.sortingOrder + orderOffset;
    var shape = ps.shape; shape.enabled = false;
    var em = ps.emission; em.rateOverTime = 0f;
    em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)1) });
    var main = ps.main;
    main.loop = false; main.playOnAwake = true; main.startSpeed = 0f; main.maxParticles = 2;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    return ps;
};

// ---------- Họng súng ----------
var muzzlePath = vfxDir + "Cannon Muzzle - Nam Gun.prefab";
var muzzle = UnityEditor.PrefabUtility.LoadPrefabContents(muzzlePath);
var flashRoot = muzzle.transform.Find("AlongBarrel/Flash");
flashRoot.GetComponent<UnityEngine.ParticleSystemRenderer>().enabled = false;
var glowR = flashRoot.Find("Glow").GetComponent<UnityEngine.ParticleSystemRenderer>();
var flash = newPs(muzzle.transform, "FlashSprite", glowR, 2);
{
    var main = flash.main;
    main.duration = 0.3f; main.startLifetime = 0.12f; main.startSize = 1.6f;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    var sol = flash.sizeOverLifetime; sol.enabled = true;
    sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.7f), new UnityEngine.Keyframe(1f, 1.15f)));
    var col = flash.colorOverLifetime; col.enabled = true;
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(1f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.6f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    col.color = g;
    var r = flash.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.alignment = UnityEngine.ParticleSystemRenderSpace.Local;
    r.pivot = new UnityEngine.Vector3(0.35f, 0f, 0f);
    retexture(flash, mFlash, false);
}
var muzzleSmoke = muzzle.transform.Find("AlongBarrel/Smoke");
foreach (var ps in muzzleSmoke.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) retexture(ps, mSmoke, false);
UnityEditor.PrefabUtility.SaveAsPrefabAsset(muzzle, muzzlePath);
UnityEditor.PrefabUtility.UnloadPrefabContents(muzzle);
log.AppendLine("muzzle ok");

// ---------- Nổ ----------
var hitPath = vfxDir + "Cannon Hit - Nam.prefab";
var hit = UnityEditor.PrefabUtility.LoadPrefabContents(hitPath);
retexture(hit.transform.Find("Explosion/Fire").GetComponent<UnityEngine.ParticleSystem>(), mExplo, true);
retexture(hit.transform.Find("Explosion/Smoke").GetComponent<UnityEngine.ParticleSystem>(), mSmoke, false);
foreach (var ps in hit.transform.Find("Smoke").GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) retexture(ps, mSmoke, false);
UnityEditor.PrefabUtility.SaveAsPrefabAsset(hit, hitPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(hit);
log.AppendLine("hit ok");

// ---------- Đạn ----------
var bulletPath = "Assets/_Game/Prefabs/Arrow/Bullet_NamEnemy.prefab";
var bullet = UnityEditor.PrefabUtility.LoadPrefabContents(bulletPath);
var shell = bullet.transform.Find("CannonShell");
var globeR = shell.Find("WhiteGlobe").GetComponent<UnityEngine.ParticleSystemRenderer>();
globeR.enabled = false;
var shellMain = shell.GetComponent<UnityEngine.ParticleSystem>().main;
shellMain.startSizeMultiplier = 0.9f;
var ball = newPs(shell, "Ball", globeR, 2);
{
    var main = ball.main;
    main.duration = 5f; main.startLifetime = 5f; main.startSize = 0.35f;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local;
    var rol = ball.rotationOverLifetime; rol.enabled = true;
    rol.z = new UnityEngine.ParticleSystem.MinMaxCurve(-720f * UnityEngine.Mathf.Deg2Rad);
    ball.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = mBall;
    var ts = ball.textureSheetAnimation; ts.enabled = false;
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(bullet, bulletPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(bullet);
log.AppendLine("bullet ok");

UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
