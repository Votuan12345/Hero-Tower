// Nam_Bomber (spine quai5_lv2_3 skin quai_lvl3): đổi từ cận chiến sang NÉM LỰU ĐẠN (bay vòng cung, nổ tại hero).
// - Đạn Grenade_NamEnemy: copy khung Bullet_NamEnemy, lõi = sprite "boom" (bom đầu lâu có ngòi) cắt từ atlas, tự xoay; bỏ quầng lửa pháo; giữ vệt khói.
// - Nổ Grenade Hit - Nam: copy nổ trap Boom (CFXR Explosion 2 Variant) — cùng họ với bom.
// - Prefab: EnemyRangedAttack, Model/GrenadeBone (BoneFollower tay demon_lv2_ arm_fr_3) → GrenadeSpawn (0.13,-0.74) = moveArrow;
//   BomberEntity.hideBombUntilDeath = true (Bom_enemy chỉ hiện khi chết).
// - SO: attackStyle Ranged, Projectile, Arc, fallbackReleaseDelay 0.92 (lựu đạn biến khỏi tay ở 0.933), bỏ VFX chém cận chiến.
// ⚠ Chạy lại sẽ ghi đè chỉnh tay trên Grenade_NamEnemy / Grenade Hit - Nam.
var log = new System.Text.StringBuilder();
System.Func<string, UnityEngine.GameObject> load = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
var texDir = "Assets/_Game/Texture/VFX/Enemy/Nam/";
var arrowPath = "Assets/_Game/Prefabs/Arrow/Grenade_NamEnemy.prefab";
var hitPath = "Assets/_Game/Prefabs/Particle/Combat/Nam/Grenade Hit - Nam.prefab";

// ---------- texture + material ----------
var texPath = texDir + "nam_grenade.png";
UnityEditor.AssetDatabase.ImportAsset(texPath);
var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texPath);
imp.textureType = UnityEditor.TextureImporterType.Default; imp.alphaIsTransparency = true; imp.mipmapEnabled = false;
imp.wrapMode = UnityEngine.TextureWrapMode.Clamp; imp.maxTextureSize = 256;
imp.SaveAndReimport();
var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath);

// ---------- đạn ----------
UnityEditor.AssetDatabase.DeleteAsset(arrowPath);
UnityEditor.AssetDatabase.CopyAsset("Assets/_Game/Prefabs/Arrow/Bullet_NamEnemy.prefab", arrowPath);
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(arrowPath);
    root.name = "Grenade_NamEnemy";
    var shell = root.transform.Find("CannonShell"); shell.name = "Grenade";
    var shellPs = shell.GetComponent<UnityEngine.ParticleSystem>();
    var se = shellPs.emission; se.enabled = false;
    var globe = shell.Find("WhiteGlobe"); if (globe != null) UnityEngine.Object.DestroyImmediate(globe.gameObject);
    var oldSmoke = shell.Find("SmokeTrail"); if (oldSmoke != null) UnityEngine.Object.DestroyImmediate(oldSmoke.gameObject);

    var ball = shell.Find("Ball");
    var br = ball.GetComponent<UnityEngine.ParticleSystemRenderer>();
    var matPath = texDir + "M_nam_grenade.mat";
    UnityEditor.AssetDatabase.DeleteAsset(matPath);
    var mat = new UnityEngine.Material(br.sharedMaterial);
    foreach (var prop in new[] { "_BaseMap", "_MainTex" }) if (mat.HasProperty(prop)) mat.SetTexture(prop, tex);
    UnityEditor.AssetDatabase.CreateAsset(mat, matPath);
    br.sharedMaterial = mat;
    var bps = ball.GetComponent<UnityEngine.ParticleSystem>();
    var bm = bps.main; bm.startColor = UnityEngine.Color.white; bm.startSize = 0.45f;
    var rot = bps.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-600f * UnityEngine.Mathf.Deg2Rad);

    var trail = shell.Find("Trail").GetComponent<UnityEngine.ParticleSystem>();
    var tm = trail.main; tm.startColor = new UnityEngine.Color(0.75f, 0.72f, 0.7f, 0.75f);

    var ap = root.GetComponent<HeroTower.Player.ArrowProjectile>();
    var apSo = new UnityEditor.SerializedObject(ap);
    apSo.FindProperty("flySpeed").floatValue = 16f;
    apSo.FindProperty("arcHeight").floatValue = 4f;
    apSo.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, arrowPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine("built " + arrowPath);
}

// ---------- nổ ----------
{
    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var root = new UnityEngine.GameObject("Grenade Hit - Nam");
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
    var boom = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(load("Assets/_Game/Prefabs/Particle/CFXR Explosion 2 Variant.prefab"), scene);
    UnityEditor.PrefabUtility.UnpackPrefabInstance(boom, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    boom.transform.SetParent(root.transform, false);
    boom.name = "Explosion"; boom.SetActive(true);
    boom.transform.localRotation = load("Assets/_Game/Prefabs/Particle/CFXR Explosion 2 Variant.prefab").transform.localRotation;
    boom.transform.localScale = UnityEngine.Vector3.one * 1.1f;
    foreach (var c in boom.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(c);
    foreach (var l in boom.GetComponentsInChildren<UnityEngine.Light>(true)) UnityEngine.Object.DestroyImmediate(l.gameObject);
    foreach (var a in boom.GetComponentsInChildren<UnityEngine.AudioSource>(true)) UnityEngine.Object.DestroyImmediate(a);
    foreach (var ps in boom.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var m = ps.main; m.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
        m.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy; m.playOnAwake = true; m.loop = false;
    }
    foreach (var r in boom.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.sortingLayerName = "VFX";
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, hitPath);
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    log.AppendLine("built " + hitPath + " (src rot " + load("Assets/_Game/Prefabs/Particle/CFXR Explosion 2 Variant.prefab").transform.localEulerAngles + ")");
}

// ---------- prefab quái ----------
var enemyPath = "Assets/_Game/Prefabs/Enemies/Nam_Bomber.prefab";
{
    var e = UnityEditor.PrefabUtility.LoadPrefabContents(enemyPath);
    var model = e.transform.Find("Model");
    var gb = model.Find("GrenadeBone");
    if (gb == null) { gb = new UnityEngine.GameObject("GrenadeBone").transform; gb.SetParent(model, false); }
    var f = gb.GetComponent<Spine.Unity.BoneFollower>();
    if (f == null) f = gb.gameObject.AddComponent<Spine.Unity.BoneFollower>();
    f.skeletonRenderer = model.GetComponent<Spine.Unity.SkeletonAnimation>();
    f.boneName = "demon_lv2_ arm_fr_3";
    f.followBoneRotation = true; f.followXYPosition = true; f.followZPosition = false; f.followSkeletonFlip = true; f.followLocalScale = false;
    var spawn = gb.Find("GrenadeSpawn");
    if (spawn == null) { spawn = new UnityEngine.GameObject("GrenadeSpawn").transform; spawn.SetParent(gb, false); }
    spawn.localPosition = new UnityEngine.Vector3(0.13f, -0.74f, 0f);

    var ra = e.GetComponent<HeroTower.Entities.EnemyRangedAttack>();
    if (ra == null) ra = e.AddComponent<HeroTower.Entities.EnemyRangedAttack>();
    var raSo = new UnityEditor.SerializedObject(ra);
    raSo.FindProperty("moveArrow").objectReferenceValue = spawn;
    raSo.ApplyModifiedPropertiesWithoutUndo();

    var bomber = e.GetComponent<HeroTower.Entities.BomberEntity>();
    var bSo = new UnityEditor.SerializedObject(bomber);
    bSo.FindProperty("hideBombUntilDeath").boolValue = true;
    bSo.ApplyModifiedPropertiesWithoutUndo();

    UnityEditor.PrefabUtility.SaveAsPrefabAsset(e, enemyPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(e);
    log.AppendLine("prefab Nam_Bomber updated");
}

// ---------- SO ----------
var data = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Nam_Bomber.asset");
log.AppendLine("old attackVFXs: " + data.attackVFXs.Count + (data.attackVFXs.Count > 0 && data.attackVFXs[0].vfxPrefab ? " " + data.attackVFXs[0].vfxPrefab.name : ""));
data.attackVFXs.Clear();
data.attackStyle = HeroTower.Entities.EnemyAttackStyle.Ranged;
var rc = data.rangedAttack;
rc.attackMode = HeroTower.Entities.RangeAttackMode.Projectile;
rc.projectilePrefab = load(arrowPath).GetComponent<HeroTower.Player.ArrowProjectile>();
rc.trajectoryType = HeroTower.Shared.ProjectileTrajectoryType.Arc;
rc.flightDurationOverride = 0f;
rc.fallbackReleaseDelay = 0.92f;
rc.worldTargetVfx.vfxPrefab = load(hitPath);
rc.worldTargetVfx.localScale = UnityEngine.Vector3.one;
UnityEditor.EditorUtility.SetDirty(data);
UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("SO updated");
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/faa43cde-d71d-4333-bee3-09f4760d54e6/scratchpad/bomber.txt", log.ToString());
return log.ToString();
