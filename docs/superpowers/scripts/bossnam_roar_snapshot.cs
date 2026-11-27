// Chụp Boss_Nam anim roar (roarSpineObj bật ở roar_start..roar_end) + 3 anim của nấm lùn (anim_quai_nho) — chỉ đọc.
var S = "C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/faa43cde-d71d-4333-bee3-09f4760d54e6/scratchpad/";
var log = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var boss = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Boss/Boss_Nam.prefab"), scene);
var anim = boss.GetComponentInChildren<HeroTower.Entities.BossSpineAnimator>(true);
var roarObj = (UnityEngine.GameObject)new UnityEditor.SerializedObject(anim).FindProperty("roarSpineObj").objectReferenceValue;
log.AppendLine("roarObj=" + roarObj.name + " parent=" + roarObj.transform.parent.name + " lp=" + roarObj.transform.localPosition + " ls=" + roarObj.transform.localScale + " world=" + roarObj.transform.position);
foreach (UnityEngine.Transform c in roarObj.transform) log.AppendLine("  child " + c.name + " lp=" + c.localPosition + " ls=" + c.localScale);
var sa = boss.transform.Find("Model").GetComponent<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
var camGo = new UnityEngine.GameObject("cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>(); cam.scene = scene; cam.orthographic = true;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.18f, 0.2f, 0.24f, 1f);
int SZ = 440; var rt = new UnityEngine.RenderTexture(SZ, SZ, 24); cam.targetTexture = rt;
var tex = new UnityEngine.Texture2D(SZ, SZ, UnityEngine.TextureFormat.RGBA32, false);
var shots = new System.Collections.Generic.List<UnityEngine.Color[]>();
System.Action grab = () => { cam.Render(); UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, SZ, SZ), 0, 0); tex.Apply(); shots.Add(tex.GetPixels()); UnityEngine.RenderTexture.active = null; };
cam.orthographicSize = 8f; cam.transform.position = new UnityEngine.Vector3(-1.5f, 6.5f, -20f);
foreach (var t in new[] { 0.5f, 0.75f, 0.9f, 1.2f, 1.4f })
{
    sa.AnimationState.ClearTracks(); sa.Skeleton.SetToSetupPose();
    var te = sa.AnimationState.SetAnimation(0, "roar", false); te.MixDuration = 0f; te.TrackTime = t; te.TimeScale = 0f;
    sa.Update(0f); sa.LateUpdate();
    roarObj.SetActive(t >= 0.667f && t <= 1.467f);
    foreach (var ps in roarObj.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) ps.Simulate(0.3f, true, true, true);
    foreach (var s2 in roarObj.GetComponentsInChildren<Spine.Unity.SkeletonAnimation>(true)) { s2.Initialize(false); s2.Update(0.3f); s2.LateUpdate(); }
    foreach (var m in boss.GetComponentsInChildren<Spine.Unity.SkeletonAnimation>(true)) if (m != sa && m.gameObject.name.StartsWith("Minion")) { m.Initialize(false); var me = m.AnimationState.SetAnimation(0, "gam_gian_du", false); me.MixDuration = 0f; me.TrackTime = UnityEngine.Mathf.Max(0f, t - 0.15f); me.TimeScale = 0f; m.Update(0f); m.LateUpdate(); }
    grab();
}
UnityEngine.Object.DestroyImmediate(boss);
var mini = new UnityEngine.GameObject("mini"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(mini, scene);
var msa = Spine.Unity.SkeletonAnimation.AddToGameObject(mini, UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>("Assets/_Game/Model_Spine/Boss/boss_nam/anim_quai_nho_SkeletonData.asset"));
msa.Initialize(true);
cam.orthographicSize = 1.6f; cam.transform.position = new UnityEngine.Vector3(0.3f, 1.2f, -20f);
foreach (var pair in new (string, float)[0])
{
    msa.AnimationState.ClearTracks(); msa.Skeleton.SetToSetupPose();
    var te = msa.AnimationState.SetAnimation(0, pair.Item1, false); te.MixDuration = 0f; te.TrackTime = pair.Item2; te.TimeScale = 0f;
    msa.Update(0f); msa.LateUpdate(); grab();
}
log.AppendLine("mini bounds=" + mini.GetComponent<UnityEngine.MeshRenderer>().bounds);
var sheet = new UnityEngine.Texture2D(SZ * shots.Count, SZ, UnityEngine.TextureFormat.RGBA32, false);
for (int i = 0; i < shots.Count; i++) sheet.SetPixels(i * SZ, 0, SZ, SZ, shots[i]);
System.IO.File.WriteAllBytes(S + "bossnam_roar.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return log.ToString();
