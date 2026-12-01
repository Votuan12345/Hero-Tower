// Tạo 3 MapBlock mây Spine (skin suongmu_1/2/3) ở Block/Decor Shared, đo offset nội dung, thêm vào decoBlocks của ThemePalette_1..4.
// Chạy lại được (đã có thì cập nhật, không thêm trùng).
var log = new System.Text.StringBuilder();
try {
const string P = "Assets/_Game/Data/Configs/Create Map/";
var data = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>("Assets/_Game/Model_Spine/Fog_Decor/suong _mu_SkeletonData.asset");
if (data == null) return "missing SkeletonData";

var sd = data.GetSkeletonData(true);
var sk = new Spine.Skeleton(sd);
sk.SetSkin("suongmu_3"); sk.SetSlotsToSetupPose();
sd.FindAnimation("max").Apply(sk, 0, 1f, false, null, 1f, Spine.MixBlend.Setup, Spine.MixDirection.In);
sk.UpdateWorldTransform(Spine.Skeleton.Physics.None);
float bx, by, bw, bh; float[] buf = null;
sk.GetBounds(out bx, out by, out bw, out bh, ref buf);
var offset = new UnityEngine.Vector2(-(float)System.Math.Round(bx + bw * 0.5f, 2), -(float)System.Math.Round(by + bh * 0.5f, 2));
log.AppendLine($"bounds x={bx} y={by} w={bw} h={bh} -> contentOffset={offset}");

var blocks = new System.Collections.Generic.List<MapBlockDataSO>();
foreach (var i in new[] { 1, 2, 3 })
{
    var path = P + "Block/Decor Shared/Cloud_Spine_" + i + ".asset";
    var so = UnityEditor.AssetDatabase.LoadAssetAtPath<MapBlockDataSO>(path);
    if (so == null)
    {
        so = UnityEngine.ScriptableObject.CreateInstance<MapBlockDataSO>();
        UnityEditor.AssetDatabase.CreateAsset(so, path);
        log.AppendLine("created " + path);
    }
    so.blockType = MapBlockType.Deco;
    so.edgeType = EdgeType.FreePlace;
    so.isSharedAcrossThemes = true;
    so.spineData = data;
    so.spineSkin = "suongmu_" + i;
    so.spineAnimation = "max";
    so.spineContentOffset = offset;
    UnityEditor.EditorUtility.SetDirty(so);
    blocks.Add(so);
}

for (int t = 1; t <= 4; t++)
{
    var pal = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Map.ThemeBlockPaletteSO>(P + "Theme/ThemePalette_" + t + ".asset");
    if (pal == null) { log.AppendLine("missing palette " + t); continue; }
    int added = 0;
    foreach (var so in blocks) if (!pal.decoBlocks.Contains(so)) { pal.decoBlocks.Add(so); added++; }
    UnityEditor.EditorUtility.SetDirty(pal);
    log.AppendLine($"ThemePalette_{t}: +{added}");
}
UnityEditor.AssetDatabase.SaveAssets();
} catch (System.Exception ex) { log.AppendLine("ERROR " + ex); }
return log.ToString();
