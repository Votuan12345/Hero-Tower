// Bounds rễ cây (slot re_cay2) + vfxSlot/model của Boss_Nam trong anim fight — chỉ đọc.
var log = new System.Text.StringBuilder();
var e = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/_Game/Prefabs/Boss/Boss_Nam.prefab");
var sa = e.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(true);
sa.Initialize(true);
log.AppendLine("skelGO=" + sa.name + " scale=" + sa.transform.lossyScale + " pos=" + sa.transform.position);
foreach (var t in e.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name.ToLower().Contains("vfx") || t.name == "Model") log.AppendLine(" t " + t.name + " lp=" + t.localPosition + " ls=" + t.localScale + " parent=" + t.parent?.name);
var anim = e.GetComponentInChildren<HeroTower.Entities.EnemySpineAnimator>(true);
log.AppendLine("animator=" + anim.GetType().Name + " on " + anim.name);
var sk = sa.Skeleton; var fight = sk.Data.FindAnimation("fight");
var slot = sk.FindSlot("re_cay2");
foreach (var t in new[] { 1.6f, 1.633f, 1.7f, 1.8f, 1.85f })
{
    sk.SetToSetupPose(); fight.Apply(sk, 0, t, false, null, 1f, Spine.MixBlend.Setup, Spine.MixDirection.In); sk.UpdateWorldTransform(Spine.Skeleton.Physics.Update);
    var ra = slot.Attachment as Spine.RegionAttachment;
    if (ra == null) { log.AppendLine(t + " none"); continue; }
    var v = new float[8]; ra.ComputeWorldVertices(slot, v, 0);
    float minx = 1e9f, maxx = -1e9f, miny = 1e9f, maxy = -1e9f;
    for (int i = 0; i < 8; i += 2) { minx = System.Math.Min(minx, v[i]); maxx = System.Math.Max(maxx, v[i]); miny = System.Math.Min(miny, v[i + 1]); maxy = System.Math.Max(maxy, v[i + 1]); }
    var a = e.transform.InverseTransformPoint(sa.transform.TransformPoint(new UnityEngine.Vector3(minx, miny)));
    var b = e.transform.InverseTransformPoint(sa.transform.TransformPoint(new UnityEngine.Vector3(maxx, maxy)));
    log.AppendLine(t + " root rootLocal min=" + a + " max=" + b);
}
UnityEditor.PrefabUtility.UnloadPrefabContents(e);
return log.ToString();
