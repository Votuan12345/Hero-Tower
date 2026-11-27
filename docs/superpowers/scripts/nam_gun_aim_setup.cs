// Nấm súng (Nam_Level_2): aim bằng cách xoay bone súng (demon_lv2_ arm_fr_3), đầu nòng theo bone.
// Chạy: unity command eval_file <file>. Chạy lại an toàn.
var path = "Assets/_Game/Prefabs/Enemies/Nam_Level_2.prefab";
const string GunBone = "demon_lv2_ arm_fr_3";
var muzzleLocal = new UnityEngine.Vector3(1.7f, -0.85f, 0f);
var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
var model = root.transform.Find("Model");
var sa = model.GetComponent<Spine.Unity.SkeletonAnimation>();

var aim = model.GetComponent<Game.Core.SpineAimController>() ?? model.gameObject.AddComponent<Game.Core.SpineAimController>();
var aimSo = new UnityEditor.SerializedObject(aim);
aimSo.FindProperty("skeletonAnimation").objectReferenceValue = sa;
aimSo.FindProperty("aimMode").enumValueIndex = (int)Game.Core.SpineAimController.AimMode.RotateBone;
aimSo.FindProperty("rotateBoneName").stringValue = GunBone;
aimSo.FindProperty("setupFacesRight").boolValue = false;
aimSo.FindProperty("muzzleAngleOffset").floatValue = 0f;
aimSo.FindProperty("maxUpAngle").floatValue = 40f;
aimSo.FindProperty("maxDownAngle").floatValue = 35f;
aimSo.ApplyModifiedPropertiesWithoutUndo();

var gun = model.Find("GunBone");
if (gun == null) { gun = new UnityEngine.GameObject("GunBone").transform; gun.SetParent(model, false); }
var follower = gun.GetComponent<Spine.Unity.BoneFollower>() ?? gun.gameObject.AddComponent<Spine.Unity.BoneFollower>();
follower.skeletonRenderer = sa;
follower.boneName = GunBone;
follower.followBoneRotation = true;
follower.followXYPosition = true;
follower.followZPosition = false;
follower.followSkeletonFlip = true;
follower.followLocalScale = false;

var muzzle = gun.Find("Muzzle");
if (muzzle == null) { muzzle = new UnityEngine.GameObject("Muzzle").transform; muzzle.SetParent(gun, false); }
muzzle.localPosition = muzzleLocal;
muzzle.localRotation = UnityEngine.Quaternion.identity;

var oldFly = model.Find("ArrowFlySpawn");
if (oldFly != null) UnityEngine.Object.DestroyImmediate(oldFly.gameObject);

var ra = root.GetComponent<HeroTower.Entities.EnemyRangedAttack>();
var raSo = new UnityEditor.SerializedObject(ra);
raSo.FindProperty("moveArrow").objectReferenceValue = muzzle;
raSo.FindProperty("flyArrowPos").vector3Value = UnityEngine.Vector3.zero;
raSo.FindProperty("aimController").objectReferenceValue = aim;
raSo.ApplyModifiedPropertiesWithoutUndo();

var entity = root.GetComponent<HeroTower.Entities.EnemyEntity>();
var enSo = new UnityEditor.SerializedObject(entity);
enSo.FindProperty("bowVfxAnchor").objectReferenceValue = gun;
enSo.ApplyModifiedPropertiesWithoutUndo();

UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);

var data = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Nam_2.asset");
var v = data.attackVFXs[0];
v.attachToBowAnchor = true;
v.offset = muzzleLocal;
v.rotation = UnityEngine.Vector3.zero;
UnityEditor.EditorUtility.SetDirty(data);
UnityEditor.AssetDatabase.SaveAssets();
return "ok";
