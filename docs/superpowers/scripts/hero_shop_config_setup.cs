// Tạo HeroShopConfig (Chrono IAP, productId trống cho user điền) + gán vào IAPManager trong Loading.unity. Idempotent.
const string ConfigPath = "Assets/_Game/Data/Configs/Shop/HeroShopConfig.asset";
const string ScenePath = "Assets/_Game/Scenes/Loading.unity";
var log = new System.Text.StringBuilder();

var config = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Shop.HeroShopConfigSO>(ConfigPath);
if (config == null)
{
    config = UnityEngine.ScriptableObject.CreateInstance<HeroTower.Shop.HeroShopConfigSO>();
    config.entries.Add(new HeroTower.Shop.HeroShopEntry
    {
        heroId = "Chrono_knight", kind = HeroTower.Shop.PetPriceKind.Iap, productId = "", fallbackPrice = "$1.99"
    });
    UnityEditor.AssetDatabase.CreateAsset(config, ConfigPath);
    UnityEditor.AssetDatabase.SaveAssets();
    log.Append("config created; ");
}
else log.Append("config exists; ");

var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
bool wasOpen = scene.IsValid() && scene.isLoaded;
if (wasOpen && scene.isDirty) return "ABORT: Loading.unity đang mở và có thay đổi chưa lưu. " + log;
if (!wasOpen) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);

IAPManager iap = null;
foreach (var root in scene.GetRootGameObjects())
{
    iap = root.GetComponentInChildren<IAPManager>(true);
    if (iap != null) break;
}

if (iap == null) log.Append("IAPManager NOT FOUND; ");
else
{
    var so = new UnityEditor.SerializedObject(iap);
    so.FindProperty("heroShopConfig").objectReferenceValue = config;
    so.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
    log.Append("assigned on " + iap.name + "; ");
}

if (!wasOpen) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
return log.ToString();
