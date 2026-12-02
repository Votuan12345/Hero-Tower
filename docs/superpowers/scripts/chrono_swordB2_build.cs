// Đòn B kiếm Chrono v3 (user chốt 2026-12-02): dùng lại y VFX hero cũ "Sword Slash B - DarkBlue Variant" cho cả 2 step,
// đổi style Chrono như đòn A: vệt chính = material M_Chop4_Slash (mask + emission Chrono), lớp phụ đổi màu trắng → xanh Chrono.
// Offset/góc/scale/delay + hit lấy nguyên từ Weapon_Sword_1 (anim 2 hero giống hệt). Idempotent.
const string PsDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
const string OutPath = PsDir + "Sword/SwordSlashB_Chrono.prefab";
var defW = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/Weapon_Sword_1.asset");
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset");
var slashMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(PsDir + "Sword/Materials/M_Chop4_Slash.mat");
var src = defW.attackB.steps[0].vfxEvents[0].vfxPrefab;
if (src == null || !src.name.StartsWith("Sword Slash B")) return "unexpected default B vfx: " + (src ? src.name : "null");

System.Func<string, UnityEngine.Color> hex = h => { UnityEngine.ColorUtility.TryParseHtmlString(h, out var c); return c; };
System.Func<(UnityEngine.Color c, float t)[], (float a, float t)[], UnityEngine.Gradient> grad = (cs, aas) =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(cs, k => new UnityEngine.GradientColorKey(k.c, k.t))),
              System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(aas, k => new UnityEngine.GradientAlphaKey(k.a, k.t))));
    return g;
};

var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(src, scene);
UnityEditor.PrefabUtility.UnpackPrefabInstance(inst, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
inst.name = "SwordSlashB_Chrono";
var main = inst.GetComponent<UnityEngine.ParticleSystem>();
inst.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = slashMat;
{
    var m = main.main; m.startColor = hex("#C8F8FF");
    var col = main.colorOverLifetime; col.enabled = true;
    col.color = grad(new[] { (hex("#FFFFFF"), 0f), (hex("#FFFFFF"), 0.16f), (hex("#3D7BFF"), 0.42f), (hex("#14307E"), 1f) }, new[] { (1f, 0f), (1f, 0.6f), (0f, 1f) });
}
System.Action<string, string, string> tint = (n, start, end) =>
{
    var t = inst.transform.Find(n); if (!t) return;
    var ps = t.GetComponent<UnityEngine.ParticleSystem>(); var m = ps.main; m.startColor = hex(start);
    if (end != null)
    {
        var col = ps.colorOverLifetime; var old = col.color.gradient; col.enabled = true;
        col.color = grad(new[] { (hex("#FFFFFF"), 0f), (hex(end), 1f) }, old != null ? System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(old.alphaKeys, k => (k.alpha, k.time))) : new[] { (1f, 0f), (0f, 1f) });
    }
};
tint("Fire", "#3D7BFF", null);
tint("Sparks", "#5FE8FF", null);
tint("SparksCore", "#7FEFFF", "#1C8FE0");
tint("Hit", "#4FD8FF", null);
tint("Flare", "#4FD8FF", null);
foreach (var r in inst.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true)) r.maxParticleSize = 5f;
var pf = UnityEditor.PrefabUtility.SaveAsPrefabAsset(inst, OutPath);
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);

for (int i = 0; i < 2; i++)
{
    var d = defW.attackB.steps[i]; var c = w.attackB.steps[i];
    if (d.animationName != c.animationName) return "step mismatch " + i;
    var de = d.vfxEvents[0]; var ce = c.vfxEvents[0];
    ce.vfxPrefab = pf; ce.offset = de.offset; ce.delay = de.delay; ce.localRotation = de.localRotation; ce.localScale = de.localScale;
    c.hitEvents[0].delay = d.hitEvents[0].delay;
}
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssets();
return "ok " + UnityEditor.AssetDatabase.AssetPathToGUID(OutPath) + " hits " + w.attackB.steps[0].hitEvents[0].delay + "/" + w.attackB.steps[1].hitEvents[0].delay;
