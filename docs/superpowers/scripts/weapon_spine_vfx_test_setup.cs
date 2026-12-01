// Scene test VFX Spine cho cung/kiếm — KHÔNG đụng asset game gốc.
// Tạo: prefab Prefabs/Test/SpineVfx/*, bản copy Weapon_Bow_1/Sword_1 (Data/Configs/Test/SpineVfx), scene Scenes/Test/WeaponSpineVfxTest.unity.
// Chạy lại được (ghi đè các file test).
var log = new System.Text.StringBuilder();
var outFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "weapon_spine_vfx_setup.txt");
var mainScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEngine.SceneManagement.Scene scene = default;
try {
const string SpineDir = "Assets/_Game/Model_Spine/VFX/";
const string PrefabDir = "Assets/_Game/Prefabs/Test/SpineVfx";
const string DataDir = "Assets/_Game/Data/Configs/Test/SpineVfx";
const string SceneDir = "Assets/_Game/Scenes/Test";
foreach (var dir in new[] { PrefabDir, DataDir, SceneDir })
    if (!UnityEditor.AssetDatabase.IsValidFolder(dir)) {
        var parent = System.IO.Path.GetDirectoryName(dir).Replace('\\', '/');
        if (!UnityEditor.AssetDatabase.IsValidFolder(parent)) UnityEditor.AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(parent).Replace('\\', '/'), System.IO.Path.GetFileName(parent));
        UnityEditor.AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(dir));
    }

scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

var prefabs = new System.Collections.Generic.Dictionary<string, UnityEngine.GameObject>();
foreach (var n in new[] { "cung1", "cung_3", "cung_4", "ban_3_mui_ten", "vet_chem2", "vet_chem3" }) {
    var data = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>(SpineDir + n + "_SkeletonData.asset");
    if (data == null) { log.AppendLine("missing spine " + n); continue; }
    var go = new UnityEngine.GameObject("SpineVfx_" + n);
    var sa = Spine.Unity.SkeletonAnimation.AddToGameObject(go, data, true);
    sa.loop = false;
    sa.Initialize(true);
    go.GetComponent<UnityEngine.MeshRenderer>().sortingLayerName = "VFX";
    go.AddComponent<HeroTower.Player.SpineVfxPlayback>().SetupEditor(sa, "animation");
    var path = PrefabDir + "/SpineVfx_" + n + ".prefab";
    prefabs[n] = UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, path);
    UnityEngine.Object.DestroyImmediate(go);
    log.AppendLine("prefab " + path);
}

System.Func<string, string, HeroTower.Entities.WeaponDataSO> copy = (src, dst) => {
    var dstPath = DataDir + "/" + dst + ".asset";
    UnityEditor.AssetDatabase.DeleteAsset(dstPath);
    UnityEditor.AssetDatabase.CopyAsset("Assets/_Game/Data/Configs/Items/Weapon_Data/" + src + ".asset", dstPath);
    return UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(dstPath);
};
System.Action<HeroTower.Entities.WeaponAttackVFXEvent, string, UnityEngine.Vector3> swap = (e, n, scale) => {
    e.vfxPrefab = prefabs[n];
    e.localRotation = UnityEngine.Vector3.zero;
    e.localScale = scale;
    e.autoDisableAfter = 0f;
    e.disableOnStepEnd = false;
};
int count = 0;

var bow = copy("Weapon_Bow_1", "Weapon_Bow_1_SpineVfx");
foreach (var seq in new[] { bow.attackA, bow.attackB, bow.attackC, bow.attackChest })
    foreach (var step in seq.steps) {
        if (step == null) continue;
        foreach (var e in step.vfxEvents)
            if (e.vfxPrefab != null && e.vfxPrefab.name == "IceAArrowFlash") { swap(e, "cung_4", UnityEngine.Vector3.one * 0.4f * e.localScale.x); count++; }
        bool hadRelease = false;
        foreach (var e in step.releaseVfxEvents)
            if (e.vfxPrefab != null && e.vfxPrefab.name == "LightShockWave") { swap(e, "cung1", new UnityEngine.Vector3(-1f, 1f, 1f)); hadRelease = true; count++; }
        if (hadRelease)
            step.releaseVfxEvents.Add(new HeroTower.Entities.WeaponAttackVFXEvent { vfxPrefab = prefabs["cung_3"], attachToBowAnchor = true, localScale = new UnityEngine.Vector3(-1.2f, 1.2f, 1f) });
        foreach (var e in step.finalReleaseVfxEvents)
            if (e.vfxPrefab != null && e.vfxPrefab.name == "LightShockWave") { swap(e, "ban_3_mui_ten", UnityEngine.Vector3.one); count++; }
    }
UnityEditor.EditorUtility.SetDirty(bow);

var sword = copy("Weapon_Sword_1", "Weapon_Sword_1_SpineVfx");
foreach (var seq in new[] { sword.attackA, sword.attackB, sword.attackC, sword.attackChest })
    foreach (var step in seq.steps) {
        if (step == null) continue;
        foreach (var list in new[] { step.vfxEvents, step.motion?.vfxEvents })
            if (list != null)
                foreach (var e in list) {
                    if (e.vfxPrefab == null) continue;
                    if (e.vfxPrefab.name.StartsWith("Sword Slash A")) { swap(e, "vet_chem2", new UnityEngine.Vector3(0.3f, 0.3f, 1f)); count++; }
                    else if (e.vfxPrefab.name.StartsWith("Sword Slash B")) { swap(e, "vet_chem3", new UnityEngine.Vector3(0.2f, 0.2f, 1f)); count++; }
                }
    }
UnityEditor.EditorUtility.SetDirty(sword);
UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("swapped events: " + count);

var cam = new UnityEngine.GameObject("Main Camera").AddComponent<UnityEngine.Camera>();
cam.tag = "MainCamera";
cam.orthographic = true;
cam.orthographicSize = 6f;
cam.transform.position = new UnityEngine.Vector3(0f, 2f, -10f);
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
cam.backgroundColor = new UnityEngine.Color(0.18f, 0.2f, 0.24f);

var benchGo = new UnityEngine.GameObject("WeaponSpineVfxBench");
var bench = benchGo.AddComponent<HeroTower.ToolEditor.WeaponSpineVfxBench>();
var so = new UnityEditor.SerializedObject(bench);
so.FindProperty("heroSkeleton").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>("Assets/_Game/Model_Spine/Character/Default/hero_SkeletonData.asset");
var weapons = so.FindProperty("weapons");
var list2 = new UnityEngine.Object[] { bow, UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Items/Weapon_Data/Weapon_Bow_1.asset"), sword, UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Items/Weapon_Data/Weapon_Sword_1.asset") };
weapons.arraySize = list2.Length;
for (int i = 0; i < list2.Length; i++) weapons.GetArrayElementAtIndex(i).objectReferenceValue = list2[i];
var single = so.FindProperty("singleVfx");
var names = new[] { "cung1", "cung_3", "cung_4", "ban_3_mui_ten", "vet_chem2", "vet_chem3" };
single.arraySize = names.Length;
for (int i = 0; i < names.Length; i++) single.GetArrayElementAtIndex(i).objectReferenceValue = prefabs.ContainsKey(names[i]) ? prefabs[names[i]] : null;
so.ApplyModifiedPropertiesWithoutUndo();

var scenePath = SceneDir + "/WeaponSpineVfxTest.unity";
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
log.AppendLine("scene " + scenePath);
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
finally {
    if (mainScene.IsValid()) UnityEngine.SceneManagement.SceneManager.SetActiveScene(mainScene);
    if (scene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
    log.AppendLine("main dirty: " + mainScene.isDirty);
    System.IO.File.WriteAllText(outFile, log.ToString());
}
return log.ToString();
