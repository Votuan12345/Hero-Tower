// Debug: lúc màn bị hồng/tia (Play → Pause), dump toàn bộ dữ liệu hạt của mọi "Charge" đang chạy. KHÔNG bật/tắt gì (giữ trạng thái lỗi).
// Kết quả: %TEMP%/charge_dump.txt
var log = new System.Text.StringBuilder();
log.AppendLine("frame=" + UnityEngine.Time.frameCount + " dt=" + UnityEngine.Time.deltaTime + " unscaledDt=" + UnityEngine.Time.unscaledDeltaTime + " timeScale=" + UnityEngine.Time.timeScale + " maxDt=" + UnityEngine.Time.maximumDeltaTime + " maxPDt=" + UnityEngine.Time.maximumParticleDeltaTime);
foreach (var ps in UnityEngine.Object.FindObjectsByType<UnityEngine.ParticleSystem>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None))
{
    var path = UnityEditor.AnimationUtility.CalculateTransformPath(ps.transform, null);
    if (!path.Contains("Charge")) continue;
    var r = ps.GetComponent<UnityEngine.ParticleSystemRenderer>();
    var arr = new UnityEngine.ParticleSystem.Particle[ps.particleCount]; ps.GetParticles(arr);
    log.AppendLine("== " + path + " n=" + arr.Length + " time=" + ps.time + " playing=" + ps.isPlaying + " lossy=" + ps.transform.lossyScale + " worldPos=" + ps.transform.position + " bounds=" + r.bounds.size + " det=" + ps.transform.localToWorldMatrix.determinant);
    foreach (var p in arr)
        log.AppendLine(string.Format("  pos={0} vel={1} totVel={2} rot={3} rot3D={4} angVel={5} size3D={6} life={7}/{8} col={9}",
            p.position.ToString("G4"), p.velocity.ToString("G4"), p.totalVelocity.ToString("G4"), p.rotation.ToString("G4"), p.rotation3D.ToString("G4"), p.angularVelocity.ToString("G4"),
            p.GetCurrentSize3D(ps).ToString("G4"), p.remainingLifetime.ToString("G4"), p.startLifetime.ToString("G4"), p.GetCurrentColor(ps)));
}
System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "charge_dump.txt"), log.ToString());
return "ok";
