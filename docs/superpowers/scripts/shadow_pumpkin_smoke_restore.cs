// Dựng lại RIÊNG lớp Smoke trong Shadow_PumpkinBurst (giữ nguyên các lớp khác user đã chỉnh tay). Chạy lại an toàn.
// Khói v2: bỏ texture pumpkin_smoke_2x2 (lõi hồng phát sáng + 2 ô xoắn chữ S trông như hồn ma), dùng puff xám reaper_smokepuff_2x2
// (style đã duyệt) tô màu tím than qua startColor → khói tròn, mềm, không tự phát sáng, xoay ô nào cũng ổn.
var log = new System.Text.StringBuilder();
var burstPath = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/Shadow_PumpkinBurst.prefab";
var dropPath = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/Shadow_PumpkinDrop.prefab";
var matPath = "Assets/_Game/Materials/Particle/ShadowPrince/M_pumpkin_smoke_puff.mat";
var shader = UnityEngine.Shader.Find("HeroTower/VFX/Particle Blend");

var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
if (m == null) { m = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(m, matPath); }
m.shader = shader;
m.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>("Assets/_Game/Texture/VFX/Pet/Reaper/reaper_smokepuff_2x2.png"));
m.SetFloat("_Emission", 1f); m.SetFloat("_Opacity", 1f);
m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", 10f);
m.SetFloat("_ZWrite", 0f); m.renderQueue = 3000;
UnityEditor.EditorUtility.SetDirty(m);
UnityEditor.AssetDatabase.SaveAssets();

// Đo bí ngô (giống shadow_pumpkin_burst_build.cs).
float cy, pw, ph;
{
    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var drop = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dropPath), scene);
    var sa = drop.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(true);
    sa.Initialize(true); sa.transform.localPosition = UnityEngine.Vector3.zero;
    var te = sa.AnimationState.SetAnimation(0, "idle_bingo", true); te.TimeScale = 0f;
    sa.Update(0f); sa.LateUpdate();
    var slot = sa.Skeleton.FindSlot("snake_head");
    float[] verts;
    if (slot.Attachment is Spine.RegionAttachment ra) { verts = new float[8]; ra.ComputeWorldVertices(slot, verts, 0); }
    else { var va = (Spine.VertexAttachment)slot.Attachment; verts = new float[va.WorldVerticesLength]; va.ComputeWorldVertices(slot, 0, va.WorldVerticesLength, verts, 0, 2); }
    var b = new UnityEngine.Bounds(sa.transform.TransformPoint(verts[0], verts[1], 0f), UnityEngine.Vector3.zero);
    for (int i = 2; i < verts.Length; i += 2) b.Encapsulate(sa.transform.TransformPoint(verts[i], verts[i + 1], 0f));
    cy = b.center.y; pw = b.size.x; ph = b.size.y;
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
}
var P = pw / 6f;
System.Func<float, float, UnityEngine.ParticleSystem.MinMaxCurve> R = (a, c) => new UnityEngine.ParticleSystem.MinMaxCurve(a, c);

var root = UnityEditor.PrefabUtility.LoadPrefabContents(burstPath);
var old = root.transform.Find("Smoke");
int sibling = old != null ? old.GetSiblingIndex() : root.transform.childCount;
if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

var go = new UnityEngine.GameObject("Smoke");
go.transform.SetParent(root.transform, false);
go.transform.SetSiblingIndex(sibling);
go.transform.localPosition = new UnityEngine.Vector3(0f, cy, 0f);
var ps = go.AddComponent<UnityEngine.ParticleSystem>();
var main = ps.main;
main.loop = false; main.playOnAwake = true; main.duration = 1f;
main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
main.startDelay = 0.08f;
main.startLifetime = R(0.9f, 1.3f);
main.startSize = R(2f * P, 3.2f * P);
main.startSpeed = 0f; main.gravityModifier = 0f; main.maxParticles = 32;
main.startRotation = R(0f, UnityEngine.Mathf.PI * 2f);
main.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(0.36f, 0.28f, 0.46f, 1f), new UnityEngine.Color(0.52f, 0.4f, 0.64f, 1f));
var em = ps.emission; em.enabled = true; em.rateOverTime = 0f;
em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)9) });
var sh = ps.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Box;
sh.position = new UnityEngine.Vector3(0f, -0.3f * ph, 0f); sh.scale = new UnityEngine.Vector3(0.75f * pw, 0.35f * ph, 0.1f); sh.rotation = UnityEngine.Vector3.zero;
var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.numTilesX = 2; tsa.numTilesY = 2;
tsa.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet;
tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f); tsa.startFrame = R(0f, 3.999f); tsa.cycleCount = 1;
var vol = ps.velocityOverLifetime; vol.enabled = true; vol.space = UnityEngine.ParticleSystemSimulationSpace.Local;
vol.x = R(-2.6f, 2.6f); vol.y = R(1.2f, 2.8f); vol.z = R(0f, 0f); // cùng mode với x/y, lệch mode Unity báo "Particle Velocity curves must all be in the same mode"
var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.drag = 0.1f; lim.multiplyDragByParticleSize = false; lim.multiplyDragByParticleVelocity = true; lim.limit = 100f;
var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = R(-35f * UnityEngine.Mathf.Deg2Rad, 35f * UnityEngine.Mathf.Deg2Rad);
var sol = ps.sizeOverLifetime; sol.enabled = true;
sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.45f, 0f, 2.5f), new UnityEngine.Keyframe(0.4f, 1.05f), new UnityEngine.Keyframe(1f, 1.4f)));
var g = new UnityEngine.Gradient();
g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(new UnityEngine.Color(0.85f, 0.82f, 0.9f), 1f) },
    new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(0.9f, 0.1f), new UnityEngine.GradientAlphaKey(0.75f, 0.45f), new UnityEngine.GradientAlphaKey(0f, 1f) });
var col = ps.colorOverLifetime; col.enabled = true; col.color = new UnityEngine.ParticleSystem.MinMaxGradient(g);
var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
r.sharedMaterial = m; r.renderMode = UnityEngine.ParticleSystemRenderMode.Billboard;
r.sortingLayerName = "VFX"; r.sortingOrder = 50;
r.alignment = UnityEngine.ParticleSystemRenderSpace.View; r.maxParticleSize = 10f;

UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, burstPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
log.AppendLine($"Smoke rebuilt (P {P:0.00}, cy {cy:0.00}), material {matPath}");
System.IO.File.WriteAllText(@"C:/Users/VoTuan/AppData/Local/Temp/claude/s/375208197309/scratchpad/pumpkin_smoke_restore.txt", log.ToString());
return log.ToString();
