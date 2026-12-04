// Điền field Home cho Hero_Default/Hero_ChronoKnight + thêm HomeHeroView vào Home (Main.unity). Idempotent.
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.isDirty) return "ABORT: " + scene.name + " có thay đổi chưa lưu";
var log = new System.Text.StringBuilder();

void SetHome(string path, string clothes)
{
    var hero = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDataSO>(path);
    if (hero == null) { log.Append("missing " + path + "; "); return; }
    var so = new UnityEditor.SerializedObject(hero);
    var skins = so.FindProperty("homeSkins");
    skins.arraySize = 2;
    skins.GetArrayElementAtIndex(0).stringValue = clothes;
    skins.GetArrayElementAtIndex(1).stringValue = "weapon/unarmed";
    so.FindProperty("homeIdleAnimation").stringValue = "idle";
    so.FindProperty("homeSpecialAnimation").stringValue = "unarmed_attacks_2/unarmed_attacks_2_3";
    so.FindProperty("homeScale").floatValue = 1f;
    so.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.EditorUtility.SetDirty(hero);
    log.Append(hero.name + " ok; ");
}
SetHome("Assets/_Game/Data/Configs/Hero/Hero_Default/Hero_Default.asset", "clothes/armor_1");
SetHome("Assets/_Game/Data/Configs/Hero/ChronoKnight/Hero_ChronoKnight.asset", "clothes/skin_giap");
UnityEditor.AssetDatabase.SaveAssets();

var panel = UnityEngine.Object.FindFirstObjectByType<HeroTower.UI.HomePanel>(UnityEngine.FindObjectsInactive.Include);
if (panel == null) return log + "no HomePanel";
var pso = new UnityEditor.SerializedObject(panel);
var graphic = pso.FindProperty("skeletonAnimation").objectReferenceValue;
var view = panel.GetComponent<HeroTower.UI.HomeHeroView>() ?? panel.gameObject.AddComponent<HeroTower.UI.HomeHeroView>();
var vso = new UnityEditor.SerializedObject(view);
vso.FindProperty("graphic").objectReferenceValue = graphic;
vso.FindProperty("database").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDatabaseSO>("Assets/_Game/Data/Configs/Hero/HeroDatabase.asset");
vso.FindProperty("specialAnimInterval").floatValue = pso.FindProperty("delaySantoAnim").floatValue;
vso.ApplyModifiedPropertiesWithoutUndo();
pso.FindProperty("heroView").objectReferenceValue = view;
pso.ApplyModifiedPropertiesWithoutUndo();

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
log.Append("view on " + panel.name + " graphic=" + (graphic != null ? graphic.name : "NULL") + " santo=" + pso.FindProperty("isSantoAnim").boolValue + " interval=" + vso.FindProperty("specialAnimInterval").floatValue + "; saved " + scene.name);
return log.ToString();
