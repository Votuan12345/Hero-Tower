// MiniBoss Nấm 2/3 (spine quai5_lv2_3) = logic quái Nấm thường tương ứng + roar (BossEntity tự roar trước trận).
// - MiniBoss_Nam_Level_2 (skin quai_lvl2, súng): như Nam_Level_2 — SpineAimController RotateBone + GunBone/Muzzle, đạn pháo, VFX họng súng.
// - MiniBoss_Nam_Level_3 (skin quai_lvl3, cầm bom; user đổi model 2026-11-26): như Nam_Bomber — ném lựu đạn vòng cung từ tay. Là boss → KHÔNG có BombHazard.
// - SO: copy attackStyle/rangedAttack/attackVFXs từ Enemy_Nam_2 / Enemy_Nam_Bomber; giữ nguyên chỉ số user đã set (power, stopOffset, radius…).
// - Roar: dời RoarSpine sao cho mép phải vệt gió ở miệng (slot demon_lv2_head_road lúc roar 1.0s).
// Chạy lại được.
var log = new System.Text.StringBuilder();
const string HandBone = "demon_lv2_ arm_fr_3";
System.Func<string, UnityEngine.Object> loadAny = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(p);

System.Func<UnityEngine.Transform, string, UnityEngine.Transform> ensureChild = (parent, name) =>
{
    var t = parent.Find(name);
    if (t == null) { t = new UnityEngine.GameObject(name).transform; t.SetParent(parent, false); }
    return t;
};
System.Func<UnityEngine.Transform, Spine.Unity.SkeletonAnimation, bool, Spine.Unity.BoneFollower> follow = (t, sa, rot) =>
{
    var f = t.GetComponent<Spine.Unity.BoneFollower>();
    if (f == null) f = t.gameObject.AddComponent<Spine.Unity.BoneFollower>();
    f.skeletonRenderer = sa; f.boneName = HandBone; f.followBoneRotation = rot; f.followXYPosition = true;
    f.followZPosition = false; f.followSkeletonFlip = true; f.followLocalScale = false;
    return f;
};

// Roar: mép phải vệt gió → miệng.
System.Action<UnityEngine.GameObject> alignRoar = root =>
{
    var model = root.transform.Find("Model");
    var sa = model.GetComponent<Spine.Unity.SkeletonAnimation>();
    sa.Initialize(true);
    var sk = sa.Skeleton;
    sk.SetToSetupPose(); sk.Data.FindAnimation("roar").Apply(sk, 0, 1.0f, false, null, 1f, Spine.MixBlend.Setup, Spine.MixDirection.In); sk.UpdateWorldTransform(Spine.Skeleton.Physics.Update);
    log.AppendLine("  roar anim ok");
    var slot = sk.FindSlot("demon_lv2_head_road");
    var att = slot.Attachment as Spine.VertexAttachment;
    float minx = 1e9f, maxx = -1e9f, miny = 1e9f, maxy = -1e9f;
    if (att != null)
    {
        var v = new float[att.WorldVerticesLength]; att.ComputeWorldVertices(slot, v);
        for (int i = 0; i < v.Length; i += 2) { minx = System.Math.Min(minx, v[i]); maxx = System.Math.Max(maxx, v[i]); miny = System.Math.Min(miny, v[i + 1]); maxy = System.Math.Max(maxy, v[i + 1]); }
    }
    else
    {
        var ra = slot.Attachment as Spine.RegionAttachment; var v = new float[8]; ra.ComputeWorldVertices(slot, v, 0);
        for (int i = 0; i < 8; i += 2) { minx = System.Math.Min(minx, v[i]); maxx = System.Math.Max(maxx, v[i]); miny = System.Math.Min(miny, v[i + 1]); maxy = System.Math.Max(maxy, v[i + 1]); }
    }
    // Quái quay -X: miệng nằm phía trái-dưới của đầu đang gầm.
    var mouth = new UnityEngine.Vector3(minx + (maxx - minx) * 0.18f, miny + (maxy - miny) * 0.38f, 0f);
    var wind = model.Find("RoarSpine");
    var wsa = wind.GetComponent<Spine.Unity.SkeletonAnimation>();
    var was = wind.gameObject.activeSelf; wind.gameObject.SetActive(true);
    wsa.Initialize(true); wsa.Update(0.3f); wsa.LateUpdate();
    var b = wind.GetComponent<UnityEngine.MeshRenderer>().bounds;
    var right = model.InverseTransformPoint(new UnityEngine.Vector3(b.max.x, b.center.y, 0f));
    var d = mouth - right + new UnityEngine.Vector3(0.25f, 0f, 0f);
    log.AppendLine("  head bbox x[" + minx.ToString("0.00") + "," + maxx.ToString("0.00") + "] y[" + miny.ToString("0.00") + "," + maxy.ToString("0.00") + "] mouth=" + mouth + " windRight=" + right + " oldLP=" + wind.localPosition);
    wind.localPosition += new UnityEngine.Vector3(d.x, d.y, 0f);
    wind.gameObject.SetActive(was);
    log.AppendLine("  roar newLP=" + wind.localPosition);
};

var dataNam2 = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Nam_2.asset");
var dataBomber = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Nam_Bomber.asset");

var step = "";
try {
foreach (var lv in new[] { 2, 3 })
{
    var path = "Assets/_Game/Prefabs/Boss/MiniBoss_Nam_Level_" + lv + ".prefab";
    log.AppendLine("== " + path);
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    var model = root.transform.Find("Model");
    var sa = model.GetComponent<Spine.Unity.SkeletonAnimation>();
    step = "var anim = model";
    var anim = model.GetComponent<HeroTower.Entities.EnemySpineAnimator>();
    var animSo = new UnityEditor.SerializedObject(anim);
    animSo.FindProperty("fightAnimation").stringValue = "fight";
    animSo.ApplyModifiedPropertiesWithoutUndo();

    step = "var ra = root";
    var ra = root.GetComponent<HeroTower.Entities.EnemyRangedAttack>();
    if (ra == null) ra = root.AddComponent<HeroTower.Entities.EnemyRangedAttack>();
    var raSo = new UnityEditor.SerializedObject(ra);
    var enSo = new UnityEditor.SerializedObject(root.GetComponent<HeroTower.Entities.EnemyEntity>());
    var oldFly = model.Find("ArrowFlySpawn"); if (oldFly != null) UnityEngine.Object.DestroyImmediate(oldFly.gameObject);

    step = "if (lv == 2)";
    if (lv == 2)
    {
        var aim = model.GetComponent<Game.Core.SpineAimController>();
        if (aim == null) aim = model.gameObject.AddComponent<Game.Core.SpineAimController>();
        var aimSo = new UnityEditor.SerializedObject(aim);
        aimSo.FindProperty("skeletonAnimation").objectReferenceValue = sa;
        aimSo.FindProperty("aimMode").enumValueIndex = (int)Game.Core.SpineAimController.AimMode.RotateBone;
        aimSo.FindProperty("rotateBoneName").stringValue = HandBone;
        aimSo.FindProperty("setupFacesRight").boolValue = false;
        aimSo.FindProperty("muzzleAngleOffset").floatValue = 0f;
        aimSo.FindProperty("maxUpAngle").floatValue = 40f;
        aimSo.FindProperty("maxDownAngle").floatValue = 35f;
        aimSo.ApplyModifiedPropertiesWithoutUndo();
        var gun = ensureChild(model, "GunBone"); follow(gun, sa, true);
        var muzzle = ensureChild(gun, "Muzzle"); muzzle.localPosition = new UnityEngine.Vector3(1.7f, -0.85f, 0f); muzzle.localRotation = UnityEngine.Quaternion.identity;
        raSo.FindProperty("moveArrow").objectReferenceValue = muzzle;
        raSo.FindProperty("aimController").objectReferenceValue = aim;
        enSo.FindProperty("bowVfxAnchor").objectReferenceValue = gun;
    }
    else
    {
        var gb = ensureChild(model, "GrenadeBone"); follow(gb, sa, true);
        var spawn = ensureChild(gb, "GrenadeSpawn"); spawn.localPosition = new UnityEngine.Vector3(0.13f, -0.74f, 0f);
        raSo.FindProperty("moveArrow").objectReferenceValue = spawn;
        raSo.FindProperty("aimController").objectReferenceValue = null;
    }
    raSo.FindProperty("idleArrow").objectReferenceValue = null;
    raSo.FindProperty("flyArrowPos").vector3Value = UnityEngine.Vector3.zero;
    raSo.ApplyModifiedPropertiesWithoutUndo();
    enSo.ApplyModifiedPropertiesWithoutUndo();

    step = "alignRoar(root);";
    alignRoar(root);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);

    // SO: copy đòn đánh xa từ quái thường, giữ chỉ số.
    step = "var soPath";
    var soPath = lv == 2 ? "Assets/_Game/Data/Configs/Boss/MiniBoss_Nam_2.asset" : "Assets/_Game/Data/Configs/Boss/MiniBoss_Nam_Bom.asset";
    var dst = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>(soPath);
    var src = lv == 2 ? dataNam2 : dataBomber;
    dst.attackStyle = src.attackStyle;
    var srcSo = new UnityEditor.SerializedObject(src); var dstSo = new UnityEditor.SerializedObject(dst);
    dstSo.CopyFromSerializedProperty(srcSo.FindProperty("rangedAttack"));
    dstSo.CopyFromSerializedProperty(srcSo.FindProperty("attackVFXs"));
    dstSo.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.EditorUtility.SetDirty(dst);
    log.AppendLine("  SO " + soPath + " style=" + dst.attackStyle + " proj=" + (dst.rangedAttack.projectilePrefab ? dst.rangedAttack.projectilePrefab.name : "-") + " vfx=" + dst.attackVFXs.Count + " power=" + dst.power + " stopOffset=" + dst.stopOffset);
}
UnityEditor.AssetDatabase.SaveAssets();
} catch (System.Exception ex) { log.AppendLine("FAIL at " + step + ": " + ex); }
return log.ToString();
