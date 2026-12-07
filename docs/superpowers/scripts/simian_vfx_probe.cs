// Đọc (chỉ đọc) thông số particle Codex của Divine Simian để quy đổi từ hero_co_VFX.
var log = new System.Text.StringBuilder();
const string Dir = "Assets/_Game/Model_Spine/Character/Divine Simian/Particle Systems/";
foreach (var n in new[] { "vfx_attack1", "vfx_attack2.1", "vfx_attack2.3", "vfx_attack4.0", "vfx_attack4.1" })
{
    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Dir + n + ".prefab");
    log.AppendLine("== " + n + " root lp=" + go.transform.localPosition + " ls=" + go.transform.localScale + " lr=" + go.transform.localEulerAngles + " children=" + go.transform.childCount);
    foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var m = ps.main;
        var r = ps.GetComponent<UnityEngine.ParticleSystemRenderer>();
        var ts = ps.textureSheetAnimation;
        var sh = ps.shape;
        log.AppendLine(" ps " + ps.name + " lp=" + ps.transform.localPosition + " ls=" + ps.transform.localScale
            + " dur=" + m.duration + " life=" + m.startLifetime.constant + " size3D=" + m.startSize3D
            + " sx=" + m.startSizeX.constant + " sy=" + m.startSizeY.constant + " s=" + m.startSize.constant
            + " rot3D=" + m.startRotation3D + " rot=" + (m.startRotation.constant * UnityEngine.Mathf.Rad2Deg) + " rotZ=" + (m.startRotationZ.constant * UnityEngine.Mathf.Rad2Deg)
            + " flipRot=" + m.flipRotation + " space=" + m.simulationSpace + " scaling=" + m.scalingMode + " speed=" + m.startSpeed.constant + " maxP=" + m.maxParticles + " color=" + m.startColor.color);
        log.AppendLine("    renderer mode=" + r.renderMode + " align=" + r.alignment + " pivot=" + r.pivot + " flip=" + r.flip + " sortLayer=" + r.sortingLayerName + "/" + r.sortingOrder + " mat=" + (r.sharedMaterial ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : "null"));
        log.AppendLine("    sheet enabled=" + ts.enabled + " tiles=" + ts.numTilesX + "x" + ts.numTilesY + " mode=" + ts.animation + " timeMode=" + ts.timeMode + " fps=" + ts.fps + " cycles=" + ts.cycleCount + " startFrame=" + ts.startFrame.constant + " frameOverTime=" + ts.frameOverTime.mode + " mult=" + ts.frameOverTimeMultiplier);
        log.AppendLine("    shape enabled=" + sh.enabled + " emission bursts=" + ps.emission.burstCount + " rate=" + ps.emission.rateOverTime.constant
            + " sizeOverLife=" + ps.sizeOverLifetime.enabled + " colorOverLife=" + ps.colorOverLifetime.enabled + " rotOverLife=" + ps.rotationOverLifetime.enabled + " vel=" + ps.velocityOverLifetime.enabled);
        if (r.sharedMaterial && r.sharedMaterial.mainTexture) log.AppendLine("    tex " + r.sharedMaterial.mainTexture.width + "x" + r.sharedMaterial.mainTexture.height);
    }
}
var s = UnityEngine.Shader.Find("Spine/Skeleton");
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\276879827534\scratchpad\simian_vfx_probe.txt", log.ToString());
return "ok";
