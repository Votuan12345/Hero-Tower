// Render ảnh test trail pet khi bay (đổi petName để render pet khác) (pet + hero đúng tỉ lệ game, cùng bay 8 u/s) — chỉ đọc, ghi PNG ra outDir.
var outDir = "C:/Users/VoTuan/AppData/Local/Temp/claude/s/986863412593/scratchpad/";
var petName = "Pet_RedPhoenix";
var floor = new UnityEngine.Color(0.91f, 0.878f, 0.784f, 1f);   // #E8E0C8
var night = new UnityEngine.Color(0.165f, 0.18f, 0.227f, 1f);   // #2A2E3A
const float speed = 8f, dt = 1f / 60f, petScale = 1.3f;
float[] shots = { 0.9f, 1.05f, 1.2f, 1.35f };
const int W = 480, H = 360;

var dataSo = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/_Game/Data/Configs/Pet/" + petName + ".asset"));
var petPrefab = (UnityEngine.GameObject)dataSo.FindProperty("visualPrefab").objectReferenceValue;
var trailPrefab = (UnityEngine.GameObject)dataSo.FindProperty("moveTrailVfx").objectReferenceValue;
var boneName = dataSo.FindProperty("trailBone").stringValue;
var moveAnim = dataSo.FindProperty("anims").FindPropertyRelative("move").stringValue;
var auraPrefab = (UnityEngine.GameObject)dataSo.FindProperty("auraVfx").objectReferenceValue;
var auraOffset = dataSo.FindProperty("auraOffset").vector2Value;
var heroPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/Hero_Defalt/Hero_Default.prefab");

var sheet = new UnityEngine.Texture2D(W * shots.Length, H * 3, UnityEngine.TextureFormat.RGBA32, false);
var full = new UnityEngine.Texture2D(540, 960, UnityEngine.TextureFormat.RGBA32, false);
var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
var rt = new UnityEngine.RenderTexture(W, H, 24);
var rtFull = new UnityEngine.RenderTexture(540, 960, 24);

System.Action<bool, int, int> run = (faceRight, rowFloor, rowNight) =>
{
    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    try
    {
        var camGo = new UnityEngine.GameObject("cam");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
        var cam = camGo.AddComponent<UnityEngine.Camera>();
        cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 4.5f;
        cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;

        float dir = faceRight ? 1f : -1f;
        var petRoot = new UnityEngine.GameObject("pet");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(petRoot, scene);
        var visual = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(petPrefab, petRoot.transform);
        var vs = visual.transform.localScale * petScale;
        vs.x = UnityEngine.Mathf.Abs(vs.x) * (faceRight ? -1f : 1f); // art quay trái
        visual.transform.localScale = vs;
        var petSa = visual.GetComponentInChildren<Spine.Unity.SkeletonAnimation>();
        petSa.Initialize(true);
        petSa.AnimationState.SetAnimation(0, moveAnim, true);
        petSa.GetComponent<UnityEngine.MeshRenderer>().sortingOrder = 10;
        var bone = petSa.Skeleton.FindBone(boneName);

        var trail = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(trailPrefab, petRoot.transform);
        trail.transform.localScale *= petScale;
        foreach (var r in trail.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true)) r.sortingOrder += 10;
        var systems = new System.Collections.Generic.List<UnityEngine.ParticleSystem>(trail.GetComponentsInChildren<UnityEngine.ParticleSystem>(true));
        if (auraPrefab != null)
        {
            var aura = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(auraPrefab, visual.transform);
            aura.transform.localPosition = auraOffset;
            foreach (var r in aura.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true)) r.sortingOrder += 10;
            systems.AddRange(aura.GetComponentsInChildren<UnityEngine.ParticleSystem>(true));
        }

        var heroParent = new UnityEngine.GameObject("heroModel");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(heroParent, scene);
        heroParent.transform.localScale = UnityEngine.Vector3.one * 0.7f;
        var hero = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(heroPrefab, heroParent.transform);
        var heroSa = hero.GetComponentInChildren<Spine.Unity.SkeletonAnimation>();
        heroSa.Initialize(true);
        var hs = heroParent.transform.localScale; hs.x = UnityEngine.Mathf.Abs(hs.x) * dir; heroParent.transform.localScale = hs;
        heroSa.GetComponent<UnityEngine.MeshRenderer>().sortingOrder = 20;

        float x0 = -dir * 10f;
        bool first = true;
        int shot = 0;
        for (float t = 0f; shot < shots.Length; t += dt)
        {
            float x = x0 + dir * speed * t;
            petRoot.transform.position = new UnityEngine.Vector3(x, 2f, 0f);
            heroParent.transform.position = new UnityEngine.Vector3(x + dir * 3.5f, 0f, 0f);
            petSa.Update(dt); petSa.LateUpdate();
            heroSa.Update(dt); heroSa.LateUpdate();
            trail.transform.position = bone != null ? Spine.Unity.SkeletonExtensions.GetWorldPosition(bone, petSa.transform) : petRoot.transform.position;
            foreach (var ps in systems) ps.Simulate(first ? 0f : dt, false, first, false);
            first = false;

            if (t + dt * 0.5f < shots[shot]) continue;
            cam.transform.position = new UnityEngine.Vector3(x + dir * 1.2f, 1.6f, -20f);
            cam.targetTexture = rt;
            UnityEngine.RenderTexture.active = rt;
            int col = faceRight ? shot : shots.Length - 1 - shot;
            foreach (var pair in new[] { (rowFloor, floor), (rowNight, night) })
            {
                if (pair.Item1 < 0) continue;
                cam.backgroundColor = pair.Item2;
                cam.Render();
                tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
                sheet.SetPixels(col * W, (2 - pair.Item1) * H, W, H, tex.GetPixels());
            }
            if (faceRight && shot == 2)
            {
                cam.orthographicSize = 30f; cam.targetTexture = rtFull; cam.backgroundColor = floor;
                cam.transform.position = new UnityEngine.Vector3(x + 3.5f, 8f, -20f);
                cam.Render();
                UnityEngine.RenderTexture.active = rtFull;
                full.ReadPixels(new UnityEngine.Rect(0, 0, 540, 960), 0, 0); full.Apply();
                cam.orthographicSize = 4.5f;
            }
            shot++;
        }
    }
    finally
    {
        UnityEngine.RenderTexture.active = null;
        UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    }
};

run(true, 0, 1);
run(false, 2, -1);
System.IO.File.WriteAllBytes(outDir + petName + "_move_sheet.png", sheet.EncodeToPNG());
System.IO.File.WriteAllBytes(outDir + petName + "_move_fullscreen.png", full.EncodeToPNG());
return "ok bone=" + boneName;
