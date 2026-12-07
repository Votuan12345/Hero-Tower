// Đọc-only: liệt kê scalingMode/scale các prefab VFX súng Chrono + bounds hero để tính cỡ khiên.
var sb = new System.Text.StringBuilder();
const string D = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
foreach (var n in new[] { "Chrono_Bullet", "Chrono_Bullet_Bolt", "Chrono_Bullet_Final", "vet_no", "Gun/Gun_Hit_Chrono", "Gun/Gun_HitBoss_Chrono", "Gun/Gun_GroundBurst_Chrono", "Gun/Gun_MuzzleShot_Chrono", "Gun/Gun_Muzzle_Chrono", "Gun/Gun_Charge_Chrono", "Gun/Gun_Shield_Chrono" })
{
    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(D + n + ".prefab");
    if (go == null) { sb.AppendLine("MISSING " + n); continue; }
    sb.AppendLine("## " + n + " rootScale=" + go.transform.localScale);
    foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
    {
        var m = ps.main; var sh = ps.shape;
        var r = ps.GetComponent<ParticleSystemRenderer>();
        sb.AppendLine("  " + UnityEditor.AnimationUtility.CalculateTransformPath(ps.transform, go.transform) + " mode=" + m.scalingMode + " lpos=" + ps.transform.localPosition + " lscale=" + ps.transform.localScale
            + " size=" + m.startSize.constant + "/" + m.startSize.constantMax + " 3D=" + m.startSize3D + " sim=" + m.simulationSpace + " shape=" + (sh.enabled ? sh.shapeType + " r=" + sh.radius + " s=" + sh.scale : "off")
            + " rmode=" + (r ? r.renderMode.ToString() : "-") + " vel=" + m.startSpeed.constant);
    }
}
var hero = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Character/Heroes/ChronoKnight/Hero_ChronoKnight.prefab");
foreach (var mr in hero.GetComponentsInChildren<MeshRenderer>(true)) sb.AppendLine("hero MR " + mr.name + " lossy=" + mr.transform.lossyScale + " pos=" + mr.transform.position);
foreach (var t in hero.GetComponentsInChildren<Transform>(true)) if (t.name.Contains("Muzzle") || t.name == "Tip" || t.name == "Model") sb.AppendLine("hero T " + UnityEditor.AnimationUtility.CalculateTransformPath(t, hero.transform) + " pos=" + t.position + " lossy=" + t.lossyScale);
var sd = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>("Assets/_Game/Model_Spine/Character/Chrono Knight/hero_Chrono_knight_SkeletonData.asset");
var skd = sd.GetSkeletonData(true);
sb.AppendLine("spine scale=" + sd.scale + " w=" + skd.Width + " h=" + skd.Height + " x=" + skd.X + " y=" + skd.Y);
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Gun_Chrono.asset");
var so = new UnityEditor.SerializedObject(w);
sb.AppendLine("weapon flyArrowTransform.scale=" + so.FindProperty("flyArrowTransform.localScale").vector3Value + " pos=" + so.FindProperty("flyArrowTransform.localPosition").vector3Value);
var stC = so.FindProperty("attackC.steps").GetArrayElementAtIndex(0);
sb.AppendLine("C overrideArrowTransform=" + stC.FindPropertyRelative("overrideArrowTransform").boolValue);
foreach (var ln in new[] { "vfxEvents", "releaseVfxEvents", "finalReleaseVfxEvents" })
{ var l = stC.FindPropertyRelative(ln); for (int i = 0; i < l.arraySize; i++) { var e = l.GetArrayElementAtIndex(i); var p = e.FindPropertyRelative("vfxPrefab").objectReferenceValue; sb.AppendLine("C " + ln + "[" + i + "] " + (p ? p.name : "null") + " off=" + e.FindPropertyRelative("offset").vector3Value + " sc=" + e.FindPropertyRelative("localScale").vector3Value); } }
foreach (var a in new[] { "attackA", "attackB", "attackTrap" }) { var l = so.FindProperty(a + ".steps").GetArrayElementAtIndex(0).FindPropertyRelative("releaseVfxEvents"); for (int i = 0; i < l.arraySize; i++) { var e = l.GetArrayElementAtIndex(i); sb.AppendLine(a + " release " + e.FindPropertyRelative("vfxPrefab").objectReferenceValue?.name + " off=" + e.FindPropertyRelative("offset").vector3Value + " sc=" + e.FindPropertyRelative("localScale").vector3Value); } }
return sb.ToString();
