// Play mode, scene EnemyAttackPreview: chọn SO (sửa đường dẫn), PlayOnce, chụp Camera.main theo mốc thời gian (scaled) ra 1 sheet.
var outPath = "C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/faa43cde-d71d-4333-bee3-09f4760d54e6/scratchpad/boss_play.png";
var pv = UnityEngine.Object.FindFirstObjectByType<HeroTower.ToolEditor.EnemyAttackPreviewer>();
var T = pv.GetType(); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var data = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Boss/Boss_Nam.asset");
T.GetField("selected", BF).SetValue(pv, data);
T.GetField("speed", BF).SetValue(pv, 1f);
T.GetMethod("ApplySpeed", BF)?.Invoke(pv, null);
T.GetMethod("Stop", BF).Invoke(pv, null);
T.GetMethod("OnSelectionChanged", BF).Invoke(pv, null);
var marks = new System.Collections.Generic.List<float>();
for (float t = 1.1f; t < 1.9f; t += 0.05f) marks.Add(t);
var cam = UnityEngine.Camera.main;
int W = 420, H = 420;
var sheet = new UnityEngine.Texture2D(W * 8, H * 2, UnityEngine.TextureFormat.RGBA32, false);
var rt = new UnityEngine.RenderTexture(W, H, 24);
var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
float start = -1f; int idx = 0; int warm = 0;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!UnityEditor.EditorApplication.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    if (start < 0f) { if (++warm < 20) return; T.GetMethod("PlayOnce", BF).Invoke(pv, null); start = UnityEngine.Time.time; return; }
    if (idx >= marks.Count || idx >= 16)
    {
        UnityEditor.EditorApplication.update -= cb;
        System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
        return;
    }
    if (UnityEngine.Time.time - start < marks[idx]) return;
    var prev = cam.targetTexture; var os = cam.orthographicSize; cam.orthographicSize = os * 1.0f; var cp = cam.transform.position; cam.transform.position = cp + new UnityEngine.Vector3(1.5f, 4f, 0f); cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev; cam.orthographicSize = os; cam.transform.position = cp;
    UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    sheet.SetPixels((idx % 8) * W, (1 - idx / 8) * H, W, H, tex.GetPixels());
    idx++;
};
UnityEditor.EditorApplication.update += cb;
return "started";
