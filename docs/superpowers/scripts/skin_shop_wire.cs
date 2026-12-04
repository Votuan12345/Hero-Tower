// Nối tab Skin trong ShopPopup (Main.unity): ShopSkinTab trên PopupSkin, ShopSkinCardView trên Skin_ChronoKnight. Idempotent.
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.isDirty) return "ABORT: " + scene.name + " có thay đổi chưa lưu";

var popup = UnityEngine.Object.FindFirstObjectByType<HeroTower.UI.ShopPopup>(UnityEngine.FindObjectsInactive.Include);
if (popup == null) return "no ShopPopup";
var log = new System.Text.StringBuilder();
if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(popup)) log.Append("(ShopPopup là prefab instance → lưu thành override) ");

UnityEngine.Transform Find(UnityEngine.Transform root, string n)
{
    foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == n) return t;
    return null;
}

var skinPanel = Find(popup.transform, "PopupSkin");
var cardT = Find(skinPanel, "Skin_ChronoKnight");
var buy = Find(cardT, "BuyButton");
var price = Find(buy, "PriceTxt");
if (skinPanel == null || cardT == null || buy == null || price == null) return "missing object";

var petCard = UnityEngine.Object.FindFirstObjectByType<HeroTower.UI.ShopPetCardView>(UnityEngine.FindObjectsInactive.Include);
var petSo = new UnityEditor.SerializedObject(petCard);

var card = cardT.GetComponent<HeroTower.UI.ShopSkinCardView>() ?? cardT.gameObject.AddComponent<HeroTower.UI.ShopSkinCardView>();
var cso = new UnityEditor.SerializedObject(card);
cso.FindProperty("hero").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Hero_ChronoKnight.asset");
cso.FindProperty("actionButton").objectReferenceValue = buy.GetComponent<UnityEngine.UI.Button>();
cso.FindProperty("actionImage").objectReferenceValue = buy.GetComponent<UnityEngine.UI.Image>();
cso.FindProperty("actionText").objectReferenceValue = price.GetComponent<TMPro.TextMeshProUGUI>();
foreach (var n in new[] { "buySprite", "equipSprite", "equippedSprite" })
    cso.FindProperty(n).objectReferenceValue = petSo.FindProperty(n).objectReferenceValue;
foreach (var n in new[] { "equipText", "equippedText" })
    cso.FindProperty(n).stringValue = petSo.FindProperty(n).stringValue;
cso.ApplyModifiedPropertiesWithoutUndo();

var tab = skinPanel.GetComponent<HeroTower.UI.ShopSkinTab>() ?? skinPanel.gameObject.AddComponent<HeroTower.UI.ShopSkinTab>();
var tso = new UnityEditor.SerializedObject(tab);
var cards = tso.FindProperty("cards");
cards.arraySize = 1;
cards.GetArrayElementAtIndex(0).objectReferenceValue = card;
tso.ApplyModifiedPropertiesWithoutUndo();

var pso = new UnityEditor.SerializedObject(popup);
pso.FindProperty("skinTab").objectReferenceValue = tab;
pso.ApplyModifiedPropertiesWithoutUndo();

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
log.Append("wired card+tab+popup, saved " + scene.name);
return log.ToString();
