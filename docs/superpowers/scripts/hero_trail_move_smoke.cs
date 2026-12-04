// Chuyển SmokeVFx từ Player.prefab (Model/SlotVFX) sang Hero_Default.prefab giữ nguyên transform world; gán Hero_Fly cho Chrono. Idempotent.
const string PlayerPath = "Assets/_Game/Prefabs/Character/Player.prefab";
const string HeroPath = "Assets/_Game/Prefabs/Character/Heroes/Hero_Defalt/Hero_Default.prefab";
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.isDirty) return "ABORT: " + scene.name + " có thay đổi chưa lưu";
var log = new System.Text.StringBuilder();

var chrono = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Hero_ChronoKnight.asset");
var fly = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>("Assets/_Game/AudioClip/Hero_Fly.ogg");
if (chrono != null && fly != null)
{
    chrono.moveLoopSfx = fly;
    UnityEditor.EditorUtility.SetDirty(chrono);
    UnityEditor.AssetDatabase.SaveAssets();
    log.Append("Chrono moveLoopSfx=Hero_Fly; ");
}
else log.Append("chrono/fly missing; ");

UnityEngine.Transform FindByName(UnityEngine.Transform root, string n)
{
    foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == n) return t;
    return null;
}

var heroContents = UnityEditor.PrefabUtility.LoadPrefabContents(HeroPath);
if (FindByName(heroContents.transform, "SmokeVFx") != null)
{
    UnityEditor.PrefabUtility.UnloadPrefabContents(heroContents);
    return log + "Hero_Default đã có SmokeVFx → bỏ qua";
}

var player = UnityEditor.PrefabUtility.LoadPrefabContents(PlayerPath);
var smoke = FindByName(player.transform, "SmokeVFx");
UnityEngine.Transform heroInstance = null;
foreach (var view in player.GetComponentsInChildren<HeroTower.Hero.HeroModelView>(true))
{
    var src = UnityEditor.PrefabUtility.GetCorrespondingObjectFromOriginalSource(view.gameObject);
    if (src != null && UnityEditor.AssetDatabase.GetAssetPath(src) == HeroPath) heroInstance = view.transform;
}
if (smoke == null || heroInstance == null)
{
    UnityEditor.PrefabUtility.UnloadPrefabContents(player);
    UnityEditor.PrefabUtility.UnloadPrefabContents(heroContents);
    return log + "missing smoke=" + (smoke != null) + " heroInstance=" + (heroInstance != null);
}

var relPos = heroInstance.InverseTransformPoint(smoke.position);
var relRot = UnityEngine.Quaternion.Inverse(heroInstance.rotation) * smoke.rotation;
var hs = heroInstance.lossyScale; var ss = smoke.lossyScale;
var relScale = new UnityEngine.Vector3(ss.x / hs.x, ss.y / hs.y, ss.z / hs.z);

var copy = UnityEngine.Object.Instantiate(smoke.gameObject, heroContents.transform);
copy.name = "SmokeVFx";
copy.transform.localPosition = relPos;
copy.transform.localRotation = relRot;
copy.transform.localScale = relScale;
UnityEditor.PrefabUtility.SaveAsPrefabAsset(heroContents, HeroPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(heroContents);
log.Append("copied to Hero_Default local pos=" + relPos + " scale=" + relScale + " (old world scale " + ss + "); ");

UnityEngine.Object.DestroyImmediate(smoke.gameObject);
UnityEditor.PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(player);
log.Append("removed from Player.prefab; ");

// Kiểm lại trong prefab Player: SmokeVFx chỉ còn dưới model hero gốc, world scale giữ nguyên.
var check = UnityEditor.PrefabUtility.LoadPrefabContents(PlayerPath);
int count = 0; string where = "";
foreach (var t in check.GetComponentsInChildren<UnityEngine.Transform>(true))
    if (t.name == "SmokeVFx") { count++; where = t.parent.name + " worldScale=" + t.lossyScale + " worldPos-rootPos=" + (t.position - check.transform.position); }
UnityEditor.PrefabUtility.UnloadPrefabContents(check);
log.Append("check: count=" + count + " under " + where);
return log.ToString();
