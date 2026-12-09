// Đòn A lưỡi hái Shadow Prince (bản tạm): copy flipbook chém bổ của Chrono (eff_sword_attacks_1, 12 frame), đổi hue sang tím,
// đặt theo cung lưỡi hái (sau lưng → qua đầu → cắm đất trước chân ≈1.12s). Gắn vào A + bước 1 Boss, hit 1.12 HeavySlam. Idempotent.
// Thay frame ChatGPT sau: ghi đè shadow_scythe_slash.png (cùng lưới 4x3) rồi chạy lại.
const float Hue = 0.77f;
const float Delay = 1.02f, Impact = 1.12f;
var Offset = new UnityEngine.Vector3(-0.9f, 3.0f, 0f);
var Scale = new UnityEngine.Vector3(-1.8f, 1.8f, 1.8f);
const string ChronoDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/";
const string Out = "Assets/_Game/Model_Spine/Character/Shadow Prince/Particle Systems/Scythe/";
const string TexPath = Out + "shadow_scythe_slash.png";
var log = new System.Text.StringBuilder();
if (!UnityEditor.AssetDatabase.IsValidFolder(Out.TrimEnd('/')))
    UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Model_Spine/Character/Shadow Prince/Particle Systems", "Scythe");

System.Func<UnityEngine.Color, UnityEngine.Color> shift = c =>
{
    UnityEngine.Color.RGBToHSV(c, out var h, out var s, out var v);
    if (s < 0.08f) return c;
    var o = UnityEngine.Color.HSVToRGB(Hue, s, v, true); o.a = c.a; return o;
};

// Texture: chỉ tạo khi chưa có (để frame ChatGPT ghi đè không bị mất khi chạy lại).
if (!System.IO.File.Exists(TexPath))
{
    var src = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false);
    UnityEngine.ImageConversion.LoadImage(src, System.IO.File.ReadAllBytes(ChronoDir + "eff_sword_attacks_1.png"));
    var px = src.GetPixels();
    for (int i = 0; i < px.Length; i++) px[i] = shift(px[i]);
    src.SetPixels(px); src.Apply();
    System.IO.File.WriteAllBytes(TexPath, UnityEngine.ImageConversion.EncodeToPNG(src));
    UnityEditor.AssetDatabase.ImportAsset(TexPath);
    var srcImp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(ChronoDir + "eff_sword_attacks_1.png");
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(TexPath);
    var ts = new UnityEditor.TextureImporterSettings(); srcImp.ReadTextureSettings(ts); imp.SetTextureSettings(ts);
    imp.maxTextureSize = srcImp.maxTextureSize; imp.textureCompression = srcImp.textureCompression;
    imp.SaveAndReimport();
    log.AppendLine("texture created");
}
var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(TexPath);

var flipDir = ChronoDir + "Particle System/Sword/AttackFlipbooks/";
var matPath = Out + "shadow_scythe_slash.mat";
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath) == null) UnityEditor.AssetDatabase.CopyAsset(flipDir + "eff_sword_attacks_1.mat", matPath);
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
mat.mainTexture = tex;
UnityEditor.EditorUtility.SetDirty(mat);

var pfPath = Out + "Shadow_ScytheSlashA.prefab";
UnityEditor.AssetDatabase.CopyAsset(flipDir + "eff_sword_attacks_1.prefab", pfPath);
var root = UnityEditor.PrefabUtility.LoadPrefabContents(pfPath);
root.name = "Shadow_ScytheSlashA";
foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
{
    var m = ps.main; var sc = m.startColor;
    if (sc.mode == UnityEngine.ParticleSystemGradientMode.Color) m.startColor = shift(sc.color);
    ps.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = mat;
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, pfPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(pfPath);

var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ShadowPrince/Weapon_Scythe_Shadow.asset");
foreach (var step in new[] { w.attackA.steps[0], w.attackC.steps[0] })
{
    if (step.animationName != "anim_tam_gan/attacks_1") { log.AppendLine("WARN unexpected step " + step.animationName); continue; }
    step.vfxEvents.RemoveAll(e => e.vfxPrefab == null || e.vfxPrefab.name == "Shadow_ScytheSlashA");
    step.vfxEvents.Add(new HeroTower.Entities.WeaponAttackVFXEvent { vfxPrefab = pf, delay = Delay, offset = Offset, localScale = Scale });
    foreach (var h in step.hitEvents) { h.delay = Impact; if (step == w.attackA.steps[0]) h.feelType = HeroTower.Core.CombatFeelSequenceType.HeavySlam; }
    log.AppendLine(step.animationName + " vfx=" + step.vfxEvents.Count + " hit=" + step.hitEvents[0].delay + " " + step.hitEvents[0].feelType);
}
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
