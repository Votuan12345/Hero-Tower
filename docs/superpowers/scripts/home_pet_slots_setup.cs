// Tạo 2 slot pet đặt sẵn (SkeletonGraphic + Button, tắt) cạnh hero Home và gán vào HomePetView. Idempotent.
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.isDirty) return "ABORT: " + scene.name + " có thay đổi chưa lưu";

var view = UnityEngine.Object.FindFirstObjectByType<HeroTower.UI.HomePetView>(UnityEngine.FindObjectsInactive.Include);
if (view == null) return "no HomePetView";
var so = new UnityEditor.SerializedObject(view);
var hero = so.FindProperty("hero").objectReferenceValue as Spine.Unity.SkeletonGraphic;
if (hero == null) return "HomePetView.hero chưa gán";
var parent = hero.transform.parent;

Spine.Unity.SkeletonGraphic Slot(string name)
{
    var existing = parent.Find(name);
    var go = existing != null ? existing.gameObject : new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform));
    if (existing == null) go.transform.SetParent(parent, false);
    go.layer = hero.gameObject.layer;
    var graphic = go.GetComponent<Spine.Unity.SkeletonGraphic>() ?? go.AddComponent<Spine.Unity.SkeletonGraphic>();
    graphic.material = hero.material;
    graphic.raycastTarget = true;
    var button = go.GetComponent<UnityEngine.UI.Button>() ?? go.AddComponent<UnityEngine.UI.Button>();
    button.transition = UnityEngine.UI.Selectable.Transition.None;
    button.targetGraphic = null;
    go.transform.SetSiblingIndex(hero.transform.GetSiblingIndex() + 1);
    go.SetActive(false);
    return graphic;
}

var win = Slot("HomePet_WinSlot");
var main = Slot("HomePet_MainSlot");
so.FindProperty("mainSlot").objectReferenceValue = main;
so.FindProperty("winSlot").objectReferenceValue = win;
so.ApplyModifiedPropertiesWithoutUndo();

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "slots under " + parent.name + " after " + hero.name + " (hero idx " + hero.transform.GetSiblingIndex() + ", main " + main.transform.GetSiblingIndex() + ", win " + win.transform.GetSiblingIndex() + "); saved " + scene.name;
