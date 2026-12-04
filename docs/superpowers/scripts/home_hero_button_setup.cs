// Thêm Button (transition None) lên SkeletonGraphic hero ở Home và gán HomePanel.heroButton. Idempotent.
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.isDirty) return "ABORT: " + scene.name + " có thay đổi chưa lưu";

var view = UnityEngine.Object.FindFirstObjectByType<HeroTower.UI.HomeHeroView>(UnityEngine.FindObjectsInactive.Include);
if (view == null) return "no HomeHeroView";
var graphic = new UnityEditor.SerializedObject(view).FindProperty("graphic").objectReferenceValue as Spine.Unity.SkeletonGraphic;
if (graphic == null) return "HomeHeroView.graphic chưa gán";

graphic.raycastTarget = true;
var button = graphic.GetComponent<UnityEngine.UI.Button>() ?? graphic.gameObject.AddComponent<UnityEngine.UI.Button>();
button.transition = UnityEngine.UI.Selectable.Transition.None;
button.targetGraphic = graphic;
UnityEditor.EditorUtility.SetDirty(graphic);

var panel = UnityEngine.Object.FindFirstObjectByType<HeroTower.UI.HomePanel>(UnityEngine.FindObjectsInactive.Include);
var pso = new UnityEditor.SerializedObject(panel);
pso.FindProperty("heroButton").objectReferenceValue = button;
pso.ApplyModifiedPropertiesWithoutUndo();

var rect = graphic.rectTransform;
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "button on " + graphic.name + " rect=" + rect.rect.size + " persistentClicks=" + button.onClick.GetPersistentEventCount() + "; saved " + scene.name;
