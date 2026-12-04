// Spine Chrono export lại (2026-12-03): event bắn súng đổi stard_gun → stard_attack. Cập nhật releaseEventName trên prefab hero. Idempotent.
const string P = "Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(P);
var psa = root.GetComponentInChildren<HeroTower.Player.PlayerSpineAnimator>(true);
var so = new UnityEditor.SerializedObject(psa);
var p = so.FindProperty("releaseEventName");
var before = p.stringValue;
p.stringValue = "stard_attack"; so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, P); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
var sd = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>("Assets/_Game/Model_Spine/Character/Chrono Knight/hero_Chrono_knight_SkeletonData.asset").GetSkeletonData(true);
int n = 0; foreach (var a in new[] { "anim_vk_moi/ban_sung1", "anim_vk_moi/ban_sung2", "anim_vk_moi/ban_sung3" })
    foreach (var tl in sd.FindAnimation(a).Timelines) if (tl is Spine.EventTimeline et) foreach (var e in et.Events) if (e.Data.Name == "stard_attack") n++;
return "releaseEventName " + before + " -> stard_attack; stard_attack events in ban_sung1-3 = " + n;
