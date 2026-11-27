// Nấm súng (Enemy_Nam_2): bộ VFX đạn pháo từ Epic Toon FX — lửa + khói họng súng, đạn pháo lửa có khói, nổ khi trúng.
// Chạy: unity command eval_file <file>. GHI ĐÈ 2 prefab Cannon* và phần hình của Bullet_NamEnemy.
var log = new System.Text.StringBuilder();
var etfx = "Assets/Epic Toon FX/Prefabs/";
var vfxDir = "Assets/_Game/Prefabs/Particle/Combat/Nam/";
var bulletPath = "Assets/_Game/Prefabs/Arrow/Bullet_NamEnemy.prefab";
System.Func<string, UnityEngine.GameObject> load = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);

System.Func<string, UnityEngine.Transform, string, UnityEngine.GameObject> addChild = (src, parent, name) =>
{
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(load(src), parent.gameObject.scene);
    UnityEditor.PrefabUtility.UnpackPrefabInstance(go, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    go.name = name;
    go.transform.SetParent(parent, false);
    foreach (var a in go.GetComponentsInChildren<UnityEngine.AudioSource>(true)) UnityEngine.Object.DestroyImmediate(a);
    return go;
};
System.Action<UnityEngine.GameObject> worldSpace = root =>
{
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var main = ps.main;
        main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    }
};
System.Action<string, System.Action<UnityEngine.Transform>> buildPrefab = (path, fill) =>
{
    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var root = new UnityEngine.GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
    fill(root.transform);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    log.AppendLine("built " + path);
};

// Họng súng: prefab ETFX phun theo +Y → xoay -90 quanh Z để phun theo +X (trục nòng của GunBone).
buildPrefab(vfxDir + "Cannon Muzzle - Nam Gun.prefab", root =>
{
    var pivot = new UnityEngine.GameObject("AlongBarrel").transform;
    pivot.SetParent(root, false);
    pivot.localEulerAngles = new UnityEngine.Vector3(0f, 0f, -90f);
    addChild(etfx + "Combat/Muzzleflash/GrenadeMuzzle/GrenadeMuzzleFire.prefab", pivot, "Flash");
    var smoke = addChild(etfx + "Environment/Smoke/White/SmokeBurstWhite.prefab", pivot, "Smoke");
    smoke.transform.localScale = UnityEngine.Vector3.one * 0.8f;
    worldSpace(root.gameObject);
});

buildPrefab(vfxDir + "Cannon Hit - Nam.prefab", root =>
{
    addChild(etfx + "Combat/Explosions/GrenadeExplosion/GrenadeExplosionFire.prefab", root, "Explosion");
    var smoke = addChild(etfx + "Environment/Smoke/Dark/SmokeBurstDark.prefab", root, "Smoke");
    smoke.transform.localScale = UnityEngine.Vector3.one * 0.8f;
});

var bullet = UnityEditor.PrefabUtility.LoadPrefabContents(bulletPath);
for (int i = bullet.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(bullet.transform.GetChild(i).gameObject);
var shell = addChild(etfx + "Combat/Missiles/Grenade/GrenadeMissileFire.prefab", bullet.transform, "CannonShell");
shell.transform.localScale = UnityEngine.Vector3.one * 1.2f;
UnityEditor.PrefabUtility.SaveAsPrefabAsset(bullet, bulletPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(bullet);
log.AppendLine("bullet visual replaced");

var data = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Nam_2.asset");
var v = data.attackVFXs[0];
v.vfxPrefab = load(vfxDir + "Cannon Muzzle - Nam Gun.prefab");
v.localScale = UnityEngine.Vector3.one;
v.rotation = UnityEngine.Vector3.zero;
v.autoStopDelay = 0f;
data.rangedAttack.worldTargetVfx.vfxPrefab = load(vfxDir + "Cannon Hit - Nam.prefab");
data.rangedAttack.worldTargetVfx.localScale = UnityEngine.Vector3.one;
data.rangedAttack.worldTargetVfx.localRotation = UnityEngine.Vector3.zero;
UnityEditor.EditorUtility.SetDirty(data);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
