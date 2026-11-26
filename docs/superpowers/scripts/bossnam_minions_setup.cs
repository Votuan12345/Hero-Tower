// Boss_Nam giai đoạn 2: 3 nấm lùn trang trí (cùng hướng boss, ẩn tới khi có event quai_nho) (spine anim_quai_nho) dưới Model + BossMinionCrowd; căn roar (wind) vào miệng boss.
// - Minion là con của Model (flip theo hướng boss, scale Model 1.3) → toạ độ dưới đây là local của Model.
// - Renderer minion thêm vào BaseEntity.renderers để tự xếp trước/sau boss theo y; rendererSortingMaxBackOffset 3 (4 nhóm).
// - Roar: dời "Spine GameObject (wind)" sao cho mép phải vệt gió nằm ở miệng (bone mieng) lúc roar 0.9s.
// Chạy lại được (xoá Minions cũ rồi dựng lại).
var log = new System.Text.StringBuilder();
var path = "Assets/_Game/Prefabs/Boss/Boss_Nam.prefab";
var data = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>("Assets/_Game/Model_Spine/Boss/boss_nam/anim_quai_nho_SkeletonData.asset");
var e = UnityEditor.PrefabUtility.LoadPrefabContents(path);
var model = e.transform.Find("Model");
var bossShadow = model.Find("Shadow").GetComponent<UnityEngine.SpriteRenderer>();

var old = model.Find("Minions"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
var group = new UnityEngine.GameObject("Minions").transform; group.SetParent(model, false);
var crowd = group.gameObject.AddComponent<HeroTower.Entities.BossMinionCrowd>();

var layout = new[] {
    ("Minion_HeroSide", new UnityEngine.Vector3(-3.1f, 2.0f, 0f)),
    ("Minion_FrontRight", new UnityEngine.Vector3(4.3f, -0.6f, 0f)),
    ("Minion_Back", new UnityEngine.Vector3(5.4f, 1.5f, 0f)),
};
var minionList = new System.Collections.Generic.List<Spine.Unity.SkeletonAnimation>();
foreach (var (name, pos) in layout)
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(group, false);
    go.transform.localPosition = pos;
    go.transform.localScale = new UnityEngine.Vector3(1.4f, 1.4f, 1f);
    var sa = Spine.Unity.SkeletonAnimation.AddToGameObject(go, data);
    sa.AnimationName = "idle"; sa.loop = true;
    sa.Initialize(true);
    var mr = go.GetComponent<UnityEngine.MeshRenderer>(); mr.sortingLayerName = "Entity";

    var sh = new UnityEngine.GameObject("Shadow").AddComponent<UnityEngine.SpriteRenderer>();
    sh.transform.SetParent(go.transform, false);
    sh.transform.localPosition = new UnityEngine.Vector3(0.25f, 0.05f, 0f);
    sh.transform.localScale = UnityEngine.Vector3.one * 4.2f;
    sh.sprite = bossShadow.sprite; sh.color = bossShadow.color; sh.sharedMaterial = bossShadow.sharedMaterial;
    sh.sortingLayerName = bossShadow.sortingLayerName; sh.sortingOrder = bossShadow.sortingOrder;
    go.SetActive(false);
    minionList.Add(sa);
}
var cSo = new UnityEditor.SerializedObject(crowd);
var listProp = cSo.FindProperty("minions"); listProp.arraySize = minionList.Count;
for (int i = 0; i < minionList.Count; i++) listProp.GetArrayElementAtIndex(i).objectReferenceValue = minionList[i];
cSo.ApplyModifiedPropertiesWithoutUndo();

var anim = model.GetComponent<HeroTower.Entities.BossSpineAnimator>();
var aSo = new UnityEditor.SerializedObject(anim);
aSo.FindProperty("minionCrowd").objectReferenceValue = crowd;
aSo.ApplyModifiedPropertiesWithoutUndo();

var ent = e.GetComponent<HeroTower.Entities.BossEntity>();
var eSo = new UnityEditor.SerializedObject(ent);
var rends = eSo.FindProperty("renderers");
var keep = new System.Collections.Generic.List<UnityEngine.Object>();
for (int i = 0; i < rends.arraySize; i++) { var r = rends.GetArrayElementAtIndex(i).objectReferenceValue; if (r != null && !r.name.StartsWith("Minion_")) keep.Add(r); }
foreach (var m in minionList) keep.Add(m.GetComponent<UnityEngine.MeshRenderer>());
rends.arraySize = keep.Count;
for (int i = 0; i < keep.Count; i++) rends.GetArrayElementAtIndex(i).objectReferenceValue = keep[i];
eSo.FindProperty("rendererSortingMaxBackOffset").intValue = 3;
eSo.ApplyModifiedPropertiesWithoutUndo();
log.AppendLine("renderers=" + keep.Count);

// ---- Roar: mép phải vệt gió → miệng boss ----
var bossSa = model.GetComponent<Spine.Unity.SkeletonAnimation>();
bossSa.Initialize(true);
var sk = bossSa.Skeleton;
sk.SetToSetupPose(); sk.Data.FindAnimation("roar").Apply(sk, 0, 0.9f, false, null, 1f, Spine.MixBlend.Setup, Spine.MixDirection.In); sk.UpdateWorldTransform(Spine.Skeleton.Physics.Update);
var mouthBone = sk.FindBone("mieng");
var mouthModel = new UnityEngine.Vector3(mouthBone.WorldX, mouthBone.WorldY, 0f);
var wind = model.Find("Spine GameObject (wind)");
var windSa = wind.GetComponent<Spine.Unity.SkeletonAnimation>();
var wasActive = wind.gameObject.activeSelf; wind.gameObject.SetActive(true);
windSa.Initialize(true); windSa.Update(0.3f); windSa.LateUpdate();
var b = wind.GetComponent<UnityEngine.MeshRenderer>().bounds;
var rightEdgeModel = model.InverseTransformPoint(new UnityEngine.Vector3(b.max.x, b.center.y, 0f));
var delta = mouthModel - rightEdgeModel + new UnityEngine.Vector3(0.35f, 0f, 0f);
log.AppendLine("mouth=" + mouthModel + " windRight=" + rightEdgeModel + " oldLP=" + wind.localPosition + " delta=" + delta + " windAnim=" + windSa.AnimationName);
if (delta.sqrMagnitude > 0.01f) wind.localPosition += new UnityEngine.Vector3(delta.x, delta.y, 0f);
wind.gameObject.SetActive(wasActive);
log.AppendLine("newLP=" + wind.localPosition);

UnityEditor.PrefabUtility.SaveAsPrefabAsset(e, path);
UnityEditor.PrefabUtility.UnloadPrefabContents(e);
return log.ToString();
