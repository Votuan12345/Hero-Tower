// Shop Skin: thêm SpinePreview (SkeletonGraphic + HeroSkeletonGraphicLoader) vào mỗi thẻ skin, ảnh tĩnh = Icon;
// Home: thêm loader cạnh SkeletonGraphic của HomeHeroView. Idempotent. Chỉ lưu scene nếu trước đó scene không có thay đổi chưa lưu.
var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
if (scene.name != "Main") return "open Main.unity first";
var wasDirty = scene.isDirty;
var log = new System.Text.StringBuilder();

var home = UnityEngine.Object.FindFirstObjectByType<HeroTower.UI.HomeHeroView>(UnityEngine.FindObjectsInactive.Include);
if (home == null) return "no HomeHeroView";
var homeSo = new UnityEditor.SerializedObject(home);
var homeGraphic = homeSo.FindProperty("graphic").objectReferenceValue as Spine.Unity.SkeletonGraphic;
if (homeGraphic == null) return "HomeHeroView.graphic empty";

var homeLoader = homeGraphic.GetComponent<HeroTower.UI.HeroSkeletonGraphicLoader>();
if (homeLoader == null) homeLoader = homeGraphic.gameObject.AddComponent<HeroTower.UI.HeroSkeletonGraphicLoader>();
var hlSo = new UnityEditor.SerializedObject(homeLoader);
hlSo.FindProperty("graphic").objectReferenceValue = homeGraphic;
hlSo.ApplyModifiedPropertiesWithoutUndo();
homeSo.FindProperty("loader").objectReferenceValue = homeLoader;
homeSo.ApplyModifiedPropertiesWithoutUndo();
log.Append("home loader on " + homeGraphic.name + "; ");

foreach (var card in UnityEngine.Object.FindObjectsByType<HeroTower.UI.ShopSkinCardView>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{
    var icon = card.transform.Find("Icon") as UnityEngine.RectTransform;
    if (icon == null) { log.Append(card.name + ": no Icon; "); continue; }

    var previewTf = card.transform.Find("SpinePreview") as UnityEngine.RectTransform;
    if (previewTf == null)
    {
        var go = new UnityEngine.GameObject("SpinePreview", typeof(UnityEngine.RectTransform));
        previewTf = (UnityEngine.RectTransform)go.transform;
        previewTf.SetParent(card.transform, false);
        previewTf.SetSiblingIndex(icon.GetSiblingIndex() + 1);
        previewTf.anchorMin = icon.anchorMin;
        previewTf.anchorMax = icon.anchorMax;
        previewTf.pivot = new UnityEngine.Vector2(0.5f, 0f);
        previewTf.sizeDelta = icon.rect.size;
        // Gốc skeleton (chân) đặt ở mép dưới vùng Icon.
        previewTf.anchoredPosition = icon.anchoredPosition + new UnityEngine.Vector2(0f, -icon.rect.height * icon.pivot.y);
        previewTf.localScale = homeGraphic.transform.localScale;
    }

    var graphic = previewTf.GetComponent<Spine.Unity.SkeletonGraphic>();
    if (graphic == null) graphic = previewTf.gameObject.AddComponent<Spine.Unity.SkeletonGraphic>();
    graphic.material = homeGraphic.material;
    graphic.raycastTarget = false;
    graphic.skeletonDataAsset = null;

    var loader = previewTf.GetComponent<HeroTower.UI.HeroSkeletonGraphicLoader>();
    if (loader == null) loader = previewTf.gameObject.AddComponent<HeroTower.UI.HeroSkeletonGraphicLoader>();
    var lSo = new UnityEditor.SerializedObject(loader);
    lSo.FindProperty("graphic").objectReferenceValue = graphic;
    lSo.ApplyModifiedPropertiesWithoutUndo();

    var cSo = new UnityEditor.SerializedObject(card);
    cSo.FindProperty("preview").objectReferenceValue = loader;
    cSo.FindProperty("staticArt").objectReferenceValue = icon.gameObject;
    cSo.ApplyModifiedPropertiesWithoutUndo();

    previewTf.gameObject.SetActive(false);
    log.Append(card.name + " -> SpinePreview; ");
}

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
if (!wasDirty)
{
    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
    log.Append("scene saved");
}
else log.Append("scene had unsaved changes -> NOT saved, save manually");
return log.ToString();
