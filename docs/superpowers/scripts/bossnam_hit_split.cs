// Boss Nấm: tách chớp trúng (HeroHit + HeroHitSpikes) khỏi Boss Root Lash - Nam → prefab riêng Boss Root Hit - Nam,
// gắn vào attackHitEvents[0].hitVfxPrefab của Boss_Nam + Weakened (game hiện tại tâm người hero lúc hit, không còn cố định).
// Chỉ đụng 2 con này trong Root Lash; phần còn lại giữ nguyên chỉnh tay.
var dir = "Assets/_Game/Prefabs/Particle/Combat/Nam/";
var lashPath = dir + "Boss Root Lash - Nam.prefab";
var hitPath = dir + "Boss Root Hit - Nam.prefab";
var log = new System.Text.StringBuilder();

var lash = UnityEditor.PrefabUtility.LoadPrefabContents(lashPath);
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var hitRoot = new UnityEngine.GameObject("Boss Root Hit - Nam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(hitRoot, scene);
foreach (var n in new[] { "HeroHit", "HeroHitSpikes" })
{
    var t = lash.transform.Find(n);
    if (t == null) { log.AppendLine("missing " + n); continue; }
    var copy = UnityEngine.Object.Instantiate(t.gameObject, hitRoot.transform);
    copy.name = n == "HeroHit" ? "Flash" : "Spikes";
    copy.transform.localPosition = UnityEngine.Vector3.zero;
    foreach (var ps in copy.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) { var m = ps.main; m.startDelay = 0f; }
    UnityEngine.Object.DestroyImmediate(t.gameObject);
    log.AppendLine("moved " + n);
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(hitRoot, hitPath);
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
UnityEditor.PrefabUtility.SaveAsPrefabAsset(lash, lashPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(lash);

var hitPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(hitPath);
foreach (var soPath in new[] { "Assets/_Game/Data/Configs/Boss/Boss_Nam.asset", "Assets/_Game/Data/Configs/Enemies/Enemy_Nam_Weakened Boss.asset" })
{
    var data = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>(soPath);
    data.attackHitEvents[0].hitVfxPrefab = hitPrefab;
    UnityEditor.EditorUtility.SetDirty(data);
    log.AppendLine("hitVfx → " + soPath + " (delay " + data.attackHitEvents[0].delay + ")");
}
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
