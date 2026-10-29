#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// TEMP DEBUG (xoá sau khi đo xong): ghi vị trí Anchor + Main Camera mỗi frame trong 25s đầu Play
// ra <project>/Temp/CameraJitter.csv để phân tích camera giật lúc intro. Tự tạo, không cần gắn vào scene.
[DefaultExecutionOrder(10000)] // sau CinemachineBrain.LateUpdate → đọc đúng vị trí camera đã render
public sealed class CameraJitterProbe : MonoBehaviour
{
    private const float RecordSeconds = 25f;

    private readonly StringBuilder _sb = new StringBuilder(1 << 20);
    private Transform _anchor;
    private Transform _cam;
    private float _startTime;
    private bool _written;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        var go = new GameObject("[CameraJitterProbe]");
        DontDestroyOnLoad(go);
        go.AddComponent<CameraJitterProbe>();
    }

    private void Start()
    {
        _startTime = Time.realtimeSinceStartup;
        _sb.AppendLine("frame,realTime,unscaledDt,dt,anchorX,anchorY,anchorLocalX,anchorLocalY,camX,camY,orthoSize");
    }

    private void LateUpdate()
    {
        if (_written) return;

        if (_cam == null && Camera.main != null) _cam = Camera.main.transform;
        if (_anchor == null)
        {
            var controller = FindObjectOfType<HeroTower.Camera.CameraController>();
            if (controller != null)
            {
                var field = typeof(HeroTower.Camera.CameraController).GetField("cameraAnchor",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                _anchor = field?.GetValue(controller) as Transform;
            }
        }

        if (_cam == null || _anchor == null) return;

        var t = Time.realtimeSinceStartup - _startTime;
        var ortho = Camera.main != null ? Camera.main.orthographicSize : 0f;
        _sb.Append(Time.frameCount).Append(',')
           .Append(t.ToString("F4")).Append(',')
           .Append(Time.unscaledDeltaTime.ToString("F4")).Append(',')
           .Append(Time.deltaTime.ToString("F4")).Append(',')
           .Append(_anchor.position.x.ToString("F4")).Append(',')
           .Append(_anchor.position.y.ToString("F4")).Append(',')
           .Append(_anchor.localPosition.x.ToString("F4")).Append(',')
           .Append(_anchor.localPosition.y.ToString("F4")).Append(',')
           .Append(_cam.position.x.ToString("F4")).Append(',')
           .Append(_cam.position.y.ToString("F4")).Append(',')
           .Append(ortho.ToString("F3")).AppendLine();

        if (t >= RecordSeconds) Write();
    }

    private void OnApplicationQuit() => Write();

    private void Write()
    {
        if (_written) return;
        _written = true;

        var path = Path.Combine(Application.dataPath, "../Temp/CameraJitter.csv");
        File.WriteAllText(path, _sb.ToString());
        Debug.Log($"[CameraJitterProbe] wrote {path}");
    }
}
#endif
