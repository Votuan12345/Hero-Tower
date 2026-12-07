// Đo (chỉ đọc) khung VFX trong hero_co_VFX (demo 2D) tại thời điểm hiện, quy ra offset/localScale cho VFX event (cha = Player/Model/SlotVFX).
// Hero root nằm ở gốc Model, scale 1; SlotVFX scale 2.86; skeleton scale 0.01.
var log = new System.Text.StringBuilder();
const string Root = "Assets/_Game/Model_Spine/Character/Divine Simian/";
var skelAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>(Root + "hero_co_VFX_SkeletonData.asset");
var data = skelAsset.GetSkeletonData(false);
var skeleton = new Spine.Skeleton(data);
var combo = new Spine.Skin("combo");
foreach (var n in new[] { "default", "clothes/co_giap", "weapon/gay_nhu_y" }) { var s = data.FindSkin(n); if (s != null) combo.AddSkin(s); }
skeleton.SetSkin(combo);
float slotScale = 2.86f;
var player = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Player.prefab");
slotScale = player.transform.Find("Model/SlotVFX").localScale.x;
float unit = 1f; // GetSkeletonData đã nhân skelAsset.scale

// (anim, slot, time, prefab)
var probes = new (string anim, string slot, float t, string prefab)[]
{
    ("anim_skin_new/attack1", "002", 0.8334f, "vfx_attack1"),
    ("anim_skin_new/attack1", "002", 0.9f, "vfx_attack1"),
    ("anim_skin_new/attack2", "003", 0.4668f, "vfx_attack2.1"),
    ("anim_skin_new/attack2", "002", 1.1668f, "vfx_attack1"),
    ("anim_skin_new/attack2", "002", 1.2334f, "vfx_attack1"),
    ("anim_skin_new/attack2", "004", 1.9001f, "vfx_attack2.3"),
    ("anim_skin_new/attack4", "000", 0.1668f, "vfx_attack4.0"),
    ("anim_skin_new/attack4", "001", 0.6668f, "vfx_attack4.1"),
    ("anim_skin_new/attack4", "001", 0.8f, "vfx_attack4.1"),
};
foreach (var p in probes)
{
    var anim = data.FindAnimation(p.anim);
    skeleton.SetToSetupPose();
    anim.Apply(skeleton, 0, p.t, false, null, 1f, Spine.MixBlend.Setup, Spine.MixDirection.In);
    skeleton.UpdateWorldTransform(Spine.Skeleton.Physics.None);
    var slot = skeleton.FindSlot(p.slot);
    var att = slot.Attachment as Spine.RegionAttachment;
    if (att == null) { log.AppendLine(p.anim + " " + p.slot + " t=" + p.t + " : no region attachment (" + (slot.Attachment == null ? "null" : slot.Attachment.GetType().Name) + ")"); continue; }
    var bone = slot.Bone;
    // tâm khung attachment trong không gian skeleton
    float wx, wy;
    bone.LocalToWorld(att.X, att.Y, out wx, out wy);
    float bsx = UnityEngine.Mathf.Sqrt(bone.A * bone.A + bone.C * bone.C);
    float bsy = UnityEngine.Mathf.Sqrt(bone.B * bone.B + bone.D * bone.D);
    float det = bone.A * bone.D - bone.B * bone.C;
    float rot = (det < 0 ? UnityEngine.Mathf.Atan2(-bone.C, -bone.A) : UnityEngine.Mathf.Atan2(bone.C, bone.A)) * UnityEngine.Mathf.Rad2Deg + att.Rotation;
    float attW = att.Width * UnityEngine.Mathf.Abs(att.ScaleX) * bsx;
    float attH = att.Height * UnityEngine.Mathf.Abs(att.ScaleY) * bsy;
    bool mirrored = (det < 0) ^ (att.ScaleX * att.ScaleY < 0);

    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Root + "Particle Systems/" + p.prefab + ".prefab");
    var ps = go.GetComponent<UnityEngine.ParticleSystem>();
    var mat = ps.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial;
    var ts = ps.textureSheetAnimation;
    float cellW = (float)mat.mainTexture.width / ts.numTilesX, cellH = (float)mat.mainTexture.height / ts.numTilesY;
    float sx = ps.main.startSizeX.constant, sy = ps.main.startSizeY.constant;
    // particle phủ đúng 1 ô; ô = att (+ đệm). Kích thước world mong muốn của ô:
    float pxW = att.Width / skelAsset.scale, pxH = att.Height / skelAsset.scale;
    float wantW = attW * (cellW / pxW), wantH = attH * (cellH / pxH);
    float lsx = wantW / (sx * slotScale), lsy = wantH / (sy * slotScale);
    float ox = wx * unit / slotScale, oy = wy * unit / slotScale;
    log.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
        "{0} slot{1} t={2:F3} {3}: center=({4:F2},{5:F2}) boneScale=({6:F2},{7:F2}) rot={8:F1} mirrored={9} att={10}x{11} cell={12:F0}x{13:F0} seq={14} -> offset=({15:F3},{16:F3}) localScale=({17}{18:F3},{19:F3}) [x/y ratio {20:F3}]",
        p.anim, p.slot, p.t, p.prefab, wx, wy, bsx, bsy, rot, mirrored, att.Width, att.Height, cellW, cellH, slot.SequenceIndex,
        ox, oy, mirrored ? "-" : "", lsx, lsy, lsx / lsy));
}
// tham chiếu: tư thế thân ở các mốc để so (bone body_original)
foreach (var (a, t) in new[] { ("anim_skin_new/attack1", 0.9f), ("anim_skin_new/attack2", 1.2f), ("anim_skin_new/idle", 0f) })
{
    skeleton.SetToSetupPose();
    data.FindAnimation(a).Apply(skeleton, 0, t, false, null, 1f, Spine.MixBlend.Setup, Spine.MixDirection.In);
    skeleton.UpdateWorldTransform(Spine.Skeleton.Physics.None);
    var b = skeleton.FindBone("body_original"); var g = skeleton.FindBone("gay_nhu_y");
    log.AppendLine(a + " t=" + t + " body=(" + b.WorldX.ToString("F2") + "," + b.WorldY.ToString("F2") + ") staff=(" + g.WorldX.ToString("F2") + "," + g.WorldY.ToString("F2") + ")");
}
log.AppendLine("slotScale=" + slotScale + " unit=" + unit);
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\276879827534\scratchpad\simian_vfx_measure.txt", log.ToString());
return "ok";
