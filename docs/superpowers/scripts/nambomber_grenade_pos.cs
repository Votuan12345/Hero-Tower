// Vị trí tâm lựu đạn (slot demon_lv2_ arm_fr_3, skin quai_lvl3) trong anim fight của Nam_Bomber — chỉ đọc.
var log = new System.Text.StringBuilder();
var e = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/_Game/Prefabs/Enemies/Nam_Bomber.prefab");
var sa = e.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(true);
sa.Initialize(true);
log.AppendLine("skin=" + sa.Skeleton.Skin?.Name + " initialSkin=" + sa.initialSkinName);
var sk = sa.Skeleton; var fight = sk.Data.FindAnimation("fight");
var slot = sk.FindSlot("demon_lv2_ arm_fr_3"); var bone = slot.Bone;
foreach (var t in new[] { 0f, 0.5f, 0.83f, 0.9f, 0.93f })
{
    sk.SetToSetupPose(); fight.Apply(sk, 0, t, false, null, 1f, Spine.MixBlend.Setup, Spine.MixDirection.In); sk.UpdateWorldTransform(Spine.Skeleton.Physics.Update);
    var att = slot.Attachment as Spine.VertexAttachment;
    if (att == null) { log.AppendLine(t + " no attachment"); continue; }
    var v = new float[att.WorldVerticesLength]; att.ComputeWorldVertices(slot, v);
    float minx = 1e9f, maxx = -1e9f, miny = 1e9f, maxy = -1e9f;
    for (int i = 0; i < v.Length; i += 2) { minx = System.Math.Min(minx, v[i]); maxx = System.Math.Max(maxx, v[i]); miny = System.Math.Min(miny, v[i + 1]); maxy = System.Math.Max(maxy, v[i + 1]); }
    var cx = (minx + maxx) / 2; var cy = (miny + maxy) / 2;
    float lx, ly; bone.WorldToLocal(cx, cy, out lx, out ly);
    log.AppendLine(t + " att=" + slot.Attachment.Name + " center=(" + cx + "," + cy + ") size=(" + (maxx - minx) + "," + (maxy - miny) + ") boneLocal=(" + lx + "," + ly + ") boneWorld=(" + bone.WorldX + "," + bone.WorldY + ") rot=" + bone.WorldRotationX);
}
UnityEditor.PrefabUtility.UnloadPrefabContents(e);
return log.ToString();
