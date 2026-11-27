// Play mode (level test): hero power cao → chọn node có Nam Bomber → chụp Camera.main + log trạng thái bom mỗi 0.5s trong 9s.
var S = "C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/faa43cde-d71d-4333-bee3-09f4760d54e6/scratchpad/";
var node = System.IO.File.Exists(S + "node.txt") ? System.IO.File.ReadAllText(S + "node.txt").Trim() : "Node_14";
var p = GameManager.Instance.Player;
p.SetPower(5000, false, false);
var map = HeroTower.Map.MapController.Current;
var target = map.GetNodeById(node);
var info = "";
if (map.FindPath(p.CurrentNode, target) == null)
{
    // Không có đường từ chỗ đứng → dịch hero sang node trống kề quái rồi mới chạm.
    foreach (var nb in target.Neighbors)
        if (nb.Entities.Count == 0) { p.TeleportToNode(nb); info = "teleported to " + nb.NodeId; break; }
}
typeof(HeroTower.Player.PlayerController).GetMethod("HandleNodeTapped", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(p, new object[] { target });
var cam = UnityEngine.Camera.main;
int W = 360, H = 640, cols = 9, rows = 2;
var sheet = new UnityEngine.Texture2D(W * cols, H * rows, UnityEngine.TextureFormat.RGBA32, false);
var rt = new UnityEngine.RenderTexture(W, H, 24);
var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
var log = new System.Text.StringBuilder();
float start = UnityEngine.Time.time; int idx = 0;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!UnityEditor.EditorApplication.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    if (UnityEngine.Time.time - start < idx * 0.75f) return;
    var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    sheet.SetPixels((idx % cols) * W, (rows - 1 - idx / cols) * H, W, H, tex.GetPixels());
    var line = "t=" + (idx * 0.75f) + " player node=" + p.CurrentNode?.NodeId + " pos=" + p.transform.position + " power=" + p.CurrentPower;
    foreach (var b in UnityEngine.Object.FindObjectsByType<HeroTower.Entities.BomberEntity>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
        line += " | " + b.GetInstanceID() + " act=" + b.gameObject.activeInHierarchy + " node=" + b.OccupiedNode?.NodeId + " bomb=" + (b.Bomb ? b.Bomb.gameObject.activeInHierarchy.ToString() : "-");
    log.AppendLine(line);
    idx++;
    if (idx >= cols * rows)
    {
        UnityEditor.EditorApplication.update -= cb;
        System.IO.File.WriteAllBytes(S + node + "_game.png", sheet.EncodeToPNG());
        System.IO.File.WriteAllText(S + node + "_game.txt", log.ToString());
    }
};
UnityEditor.EditorApplication.update += cb;
return "driving " + info + " path=" + (map.FindPath(p.CurrentNode, target) != null);
