// Đặt GunMuzzle theo bone2 (gốc nòng) + con "Tip" ở đầu nòng (tính từ đỉnh xa nhất của attachment gun_0). Idempotent.
const string PrefabPath = "Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(PrefabPath);
var sa = root.GetComponent<Spine.Unity.SkeletonAnimation>();
sa.Initialize(true);
var data = sa.Skeleton.Data;
var skin = new Spine.Skin("combo");
skin.AddSkin(data.FindSkin("default")); skin.AddSkin(data.FindSkin("clothes/skin_giap")); skin.AddSkin(data.FindSkin("weapon/gun"));
sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
var te = sa.AnimationState.SetAnimation(0, "anim_vk_moi/ban_sung1", false); te.MixDuration = 0f; te.TrackTime = 0.6f; te.TimeScale = 0f;
sa.Update(0f); sa.LateUpdate();

var slot = sa.Skeleton.FindSlot("gun0");
var bone = sa.Skeleton.FindBone("bone2");
float[] v;
if (slot.Attachment is Spine.RegionAttachment ra) { v = new float[8]; ra.ComputeWorldVertices(slot, v, 0); }
else { var va = (Spine.VertexAttachment)slot.Attachment; v = new float[va.WorldVerticesLength]; va.ComputeWorldVertices(slot, v); }
int n = v.Length / 2;
var idx = new System.Collections.Generic.List<int>(); for (int i = 0; i < n; i++) idx.Add(i);
System.Func<int, float> dist = i => (v[i * 2] - bone.WorldX) * (v[i * 2] - bone.WorldX) + (v[i * 2 + 1] - bone.WorldY) * (v[i * 2 + 1] - bone.WorldY);
idx.Sort((a, b) => dist(b).CompareTo(dist(a)));
float tx = (v[idx[0] * 2] + v[idx[1] * 2]) * 0.5f, ty = (v[idx[0] * 2 + 1] + v[idx[1] * 2 + 1]) * 0.5f;
float dx = tx - bone.WorldX, dy = ty - bone.WorldY;
float r = -bone.WorldRotationX * UnityEngine.Mathf.Deg2Rad;
var local = new UnityEngine.Vector3(dx * UnityEngine.Mathf.Cos(r) - dy * UnityEngine.Mathf.Sin(r), dx * UnityEngine.Mathf.Sin(r) + dy * UnityEngine.Mathf.Cos(r), 0f);

var muzzle = root.transform.Find("GunMuzzle");
var bf = muzzle.GetComponent<Spine.Unity.BoneFollower>();
bf.boneName = "bone2";
bf.followBoneRotation = true;
bf.Initialize();
var tip = muzzle.Find("Tip");
if (tip == null) { tip = new UnityEngine.GameObject("Tip").transform; tip.SetParent(muzzle, false); }
tip.localPosition = local;
tip.localRotation = UnityEngine.Quaternion.identity;
var anim = root.GetComponent<HeroTower.Player.PlayerSpineAnimator>();
var so = new UnityEditor.SerializedObject(anim);
so.FindProperty("arrowLaunchPoint").objectReferenceValue = tip;
so.ApplyModifiedPropertiesWithoutUndo();
sa.AnimationState.ClearTracks(); sa.Skeleton.SetToSetupPose();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
return "attachment=" + slot.Attachment?.Name + " verts=" + n + " tipLocal=" + local + " boneRot=" + bone.WorldRotationX;
