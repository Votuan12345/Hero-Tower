// Play mode (Level_BossNamTest): hero đi Node_2→3→4→6→7→8 (Boss_Nam). mode (scratchpad/mode.txt): "win" | "lose" (hạ power trước khi chạm boss).
// Log mỗi 0.25s (realtime) anim boss + 3 nấm lùn + số lần rung camera; chụp Camera.main quanh lúc đánh boss.
var S = "C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/faa43cde-d71d-4333-bee3-09f4760d54e6/scratchpad/";
var mode = System.IO.File.Exists(S + "mode.txt") ? System.IO.File.ReadAllText(S + "mode.txt").Trim() : "win";
var route = new[] { "Node_2", "Node_3", "Node_4", "Node_6", "Node_7", "Node_8" };
var p = GameManager.Instance.Player;
p.SetPower(5000, false, false);
var map = HeroTower.Map.MapController.Current;
var tap = typeof(HeroTower.Player.PlayerController).GetMethod("HandleNodeTapped", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
HeroTower.Entities.BossEntity boss = null;
foreach (var en in map.GetNodeById("Node_8").Entities) if (en is HeroTower.Entities.BossEntity bb) boss = bb;
var minions = boss.GetComponentsInChildren<Spine.Unity.SkeletonAnimation>(true);
var bossSa = boss.transform.Find("Model").GetComponent<Spine.Unity.SkeletonAnimation>();
int shakes = 0;
System.Action<HeroTower.Events.CameraShakeRequestedEvent> onShake = ev => shakes++;
HeroTower.Core.EventBus<HeroTower.Events.CameraShakeRequestedEvent>.Subscribe(onShake);
var cam = UnityEngine.Camera.main;
int W = 300, H = 300, cols = 8, rows = 3;
var sheet = new UnityEngine.Texture2D(W * cols, H * rows, UnityEngine.TextureFormat.RGBA32, false);
var rt = new UnityEngine.RenderTexture(W, H, 24);
var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
var log = new System.Text.StringBuilder();
float t0 = UnityEngine.Time.realtimeSinceStartup; int step = 0; float lastTap = -10f; float nextLog = 0f; float bossTapAt = -1f; int shot = 0;
System.Func<Spine.Unity.SkeletonAnimation, string> cur = s => { var e = s.AnimationState?.GetCurrent(0); return e == null ? "-" : e.Animation.Name + "@" + e.TrackTime.ToString("0.00"); };
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!UnityEditor.EditorApplication.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    var t = UnityEngine.Time.realtimeSinceStartup - t0;
    if (step < route.Length && t - lastTap > 0.5f && p.StateMachine.IsState<HeroTower.Player.PlayerIdleState>())
    {
        if (step == route.Length - 1) { if (mode == "lose") p.SetPower(10, false, false); bossTapAt = t; }
        log.AppendLine("tap " + route[step] + " at " + t.ToString("0.0"));
        tap.Invoke(p, new object[] { map.GetNodeById(route[step]) });
        step++; lastTap = t;
    }
    if (bossTapAt > 0f && shot < cols * rows && t > bossTapAt + 0.6f + shot * 0.3f)
    {
        var bp = boss.transform.position; var prevTT = cam.targetTexture; var cp = cam.transform.position; var os = cam.orthographicSize;
        cam.transform.position = new UnityEngine.Vector3(bp.x - 4f, bp.y + 6f, cp.z); cam.orthographicSize = 13f;
        cam.targetTexture = rt; cam.Render(); cam.targetTexture = prevTT; cam.transform.position = cp; cam.orthographicSize = os;
        UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
        sheet.SetPixels((shot % cols) * W, (rows - 1 - shot / cols) * H, W, H, tex.GetPixels());
        shot++;
    }
    if (t >= nextLog && bossTapAt > 0f)
    {
        nextLog = t + 0.25f;
        var line = "t=" + t.ToString("0.00") + " st=" + p.StateMachine.CurrentState?.GetType().Name + " pw=" + p.CurrentPower + " boss=" + (boss.gameObject.activeInHierarchy ? cur(bossSa) : "inactive") + " shakes=" + shakes + " |";
        foreach (var m in minions) if (m != bossSa && m.name.StartsWith("Minion")) line += " " + m.name.Replace("Minion_", "") + "=" + (m.gameObject.activeInHierarchy ? cur(m) + " s" + m.transform.localScale.y.ToString("0.0") : "off");
        log.AppendLine(line);
    }
    if (shot >= cols * rows)
    {
        UnityEditor.EditorApplication.update -= cb;
        HeroTower.Core.EventBus<HeroTower.Events.CameraShakeRequestedEvent>.Unsubscribe(onShake);
        var tag = System.IO.File.Exists(S + "boss_so.txt") ? System.IO.Path.GetFileNameWithoutExtension(System.IO.File.ReadAllText(S + "boss_so.txt").Trim()) : "Boss_Nam";
        System.IO.File.WriteAllBytes(S + tag + "_" + mode + ".png", sheet.EncodeToPNG());
        System.IO.File.WriteAllText(S + tag + "_" + mode + ".txt", log.ToString());
    }
};
UnityEditor.EditorApplication.update += cb;
return "walking " + mode + " minions=" + minions.Length;
