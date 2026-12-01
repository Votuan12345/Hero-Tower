// Debug: khi màn bị loá (Play → bấm Pause ngay lúc đó) chạy file này: liệt kê renderer lớn nhất / NaN và chuỗi scale cha.
// Chạy: unity command eval_file <file>. Kết quả: %TEMP%/find_huge.txt
var log = new System.Text.StringBuilder();
log.AppendLine("playing=" + UnityEngine.Application.isPlaying + " paused=" + UnityEditor.EditorApplication.isPaused + " frame=" + UnityEngine.Time.frameCount);
System.Func<UnityEngine.Vector3, bool> bad = v => float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsInfinity(v.x) || float.IsInfinity(v.y) || v.magnitude > 1000f;
System.Func<UnityEngine.Transform, string> chain = t => { var s = ""; for (var c = t; c != null; c = c.parent) s = c.name + "(" + c.localScale.ToString("F2") + ")" + (s == "" ? "" : " > " + s); return s; };
var list = new System.Collections.Generic.List<(float, string)>();
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None))
{
    if (!r.enabled) continue;
    var b = r.bounds; float s = UnityEngine.Mathf.Max(b.size.x, b.size.y); bool flag = bad(b.size) || bad(b.center) || bad(r.transform.position) || bad(r.transform.lossyScale);
    string extra = "";
    var pr = r as UnityEngine.ParticleSystemRenderer;
    if (pr != null)
    {
        var ps = pr.GetComponent<UnityEngine.ParticleSystem>();
        if (ps.particleCount == 0) continue;
        var arr = new UnityEngine.ParticleSystem.Particle[ps.particleCount]; ps.GetParticles(arr);
        UnityEngine.Vector3 mx3 = UnityEngine.Vector3.zero, far = UnityEngine.Vector3.zero; int nan = 0;
        foreach (var p in arr) { var s3 = p.GetCurrentSize3D(ps); if (bad(s3) || bad(p.position)) nan++; if (s3.magnitude > mx3.magnitude || float.IsNaN(s3.x)) mx3 = s3; if (p.position.magnitude > far.magnitude || float.IsNaN(p.position.x)) far = p.position; }
        if (nan > 0) flag = true;
        s = UnityEngine.Mathf.Max(s, mx3.x, mx3.y);
        extra = " n=" + arr.Length + " badParticles=" + nan + " maxSize3D=" + mx3 + " farPos=" + far + " mode=" + pr.renderMode + " maxPS=" + pr.maxParticleSize + " mat=" + (pr.sharedMaterial ? pr.sharedMaterial.name : "null") + " sim=" + ps.main.simulationSpace;
    }
    list.Add((flag ? float.MaxValue : (float.IsNaN(s) ? float.MaxValue : s), (flag ? "!!! " : "") + chain(r.transform) + " | " + r.GetType().Name + " sort=" + r.sortingLayerName + "/" + r.sortingOrder + " bounds=" + b.size + " pos=" + r.transform.position + extra));
}
list.Sort((a, b) => b.Item1.CompareTo(a.Item1));
for (int i = 0; i < UnityEngine.Mathf.Min(30, list.Count); i++) log.AppendLine(list[i].Item2);
System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "find_huge.txt"), log.ToString());
return "ok";
