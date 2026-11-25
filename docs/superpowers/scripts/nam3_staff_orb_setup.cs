// Nam_Level_3: điểm bắn + chớp cast bám quả cầu trượng (bone qua_cau) vì trượng vung qua lại khi đọc phép.
// Model/StaffOrb (BoneFollower) = moveArrow của EnemyRangedAttack + bowVfxAnchor; cast VFX attachToBowAnchor.
var log = new System.Text.StringBuilder();
var enemyPath = "Assets/_Game/Prefabs/Enemies/Nam_Level_3.prefab";
var e = UnityEditor.PrefabUtility.LoadPrefabContents(enemyPath);
var model = e.transform.Find("Model");
var sa = model.GetComponent<Spine.Unity.SkeletonAnimation>();
var orb = model.Find("StaffOrb");
if (orb == null) { orb = new UnityEngine.GameObject("StaffOrb").transform; orb.SetParent(model, false); }
var follower = orb.GetComponent<Spine.Unity.BoneFollower>();
if (follower == null) follower = orb.gameObject.AddComponent<Spine.Unity.BoneFollower>();
follower.skeletonRenderer = sa;
follower.boneName = "qua_cau";
follower.followBoneRotation = false;
follower.followXYPosition = true;
follower.followZPosition = false;
follower.followSkeletonFlip = true;
follower.followLocalScale = false;

var ra = e.GetComponent<HeroTower.Entities.EnemyRangedAttack>();
var raSo = new UnityEditor.SerializedObject(ra);
var mv = raSo.FindProperty("moveArrow");
log.AppendLine("old moveArrow = " + (mv.objectReferenceValue != null ? mv.objectReferenceValue.name : "null"));
mv.objectReferenceValue = orb;
raSo.ApplyModifiedPropertiesWithoutUndo();

var en = e.GetComponent<HeroTower.Entities.EnemyEntity>();
var enSo = new UnityEditor.SerializedObject(en);
enSo.FindProperty("bowVfxAnchor").objectReferenceValue = orb;
enSo.ApplyModifiedPropertiesWithoutUndo();

UnityEditor.PrefabUtility.SaveAsPrefabAsset(e, enemyPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(e);

var data = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Nam_3.asset");
data.attackVFXs[0].attachToBowAnchor = true;
data.attackVFXs[0].offset = UnityEngine.Vector3.zero;
UnityEditor.EditorUtility.SetDirty(data);
UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("StaffOrb setup done");
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/f094bd06-0b03-4a28-9f75-0ca4b1e28658/scratchpad/staff_orb.txt", log.ToString());
return log.ToString();
