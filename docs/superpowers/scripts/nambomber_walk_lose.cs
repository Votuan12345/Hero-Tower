// Biến thể THUA: trước khi chạm Node_5 hạ power hero → Nam Bomber ném lựu đạn.
// Play mode (level test Level_NamBomberTest): hero power cao, chạm lần lượt Node_2..Node_5 như người chơi (đợi Idle giữa các lần),
// chụp Camera.main + log Bomber/bom mỗi 1s trong ~30s.
var S = "C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/faa43cde-d71d-4333-bee3-09f4760d54e6/scratchpad/";
var route = new[] { "Node_2", "Node_3", "Node_4", "Node_5" };
var p = GameManager.Instance.Player;
p.SetPower(5000, false, false);
var map = HeroTower.Map.MapController.Current;
var tap = typeof(HeroTower.Player.PlayerController).GetMethod("HandleNodeTapped", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
var cam = UnityEngine.Camera.main;
int W = 270, H = 480, cols = 8, rows = 4;
var sheet = new UnityEngine.Texture2D(W * cols, H * rows, UnityEngine.TextureFormat.RGBA32, false);
var rt = new UnityEngine.RenderTexture(W, H, 24);
var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
var log = new System.Text.StringBuilder();
float start = UnityEngine.Time.realtimeSinceStartup; int idx = 0; int step = 0; float lastTap = -10f;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!UnityEditor.EditorApplication.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    var now = UnityEngine.Time.realtimeSinceStartup;
    if (step < route.Length && now - lastTap > 0.5f && p.StateMachine.IsState<HeroTower.Player.PlayerIdleState>())
    {
        var n = map.GetNodeById(route[step]);
        log.AppendLine("  tap " + route[step] + " at " + (now - start).ToString("0.0") + " from " + p.CurrentNode?.NodeId + " path=" + (map.FindPath(p.CurrentNode, n) != null));
        if (step == route.Length - 1) p.SetPower(50, false, false);
        tap.Invoke(p, new object[] { n });
        step++; lastTap = now;
    }
    if (now - start < (idx < 10 ? idx * 1.2f : 12f + (idx - 10) * 0.25f)) return;
    var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    sheet.SetPixels((idx % cols) * W, (rows - 1 - idx / cols) * H, W, H, tex.GetPixels());
    var line = "t=" + (now - start).ToString("0.00") + " hero=" + p.CurrentNode?.NodeId + " power=" + p.CurrentPower + " state=" + p.StateMachine.CurrentState?.GetType().Name;
    foreach (var b in UnityEngine.Object.FindObjectsByType<HeroTower.Entities.BomberEntity>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
        line += " | " + b.GetInstanceID() + " act=" + b.gameObject.activeInHierarchy + " node=" + b.OccupiedNode?.NodeId + " bomb=" + (b.Bomb ? b.Bomb.gameObject.activeInHierarchy.ToString() : "-");
    log.AppendLine(line);
    idx++;
    if (idx >= cols * rows)
    {
        UnityEditor.EditorApplication.update -= cb;
        System.IO.File.WriteAllBytes(S + "lose_game.png", sheet.EncodeToPNG());
        System.IO.File.WriteAllText(S + "lose_game.txt", log.ToString());
    }
};
UnityEditor.EditorApplication.update += cb;
return "walking";
