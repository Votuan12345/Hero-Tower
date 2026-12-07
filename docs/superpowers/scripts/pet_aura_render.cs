// Render aura các pet (đứng idle, đúng visualScale + auraOffset như PetController) trên nền sàn / nền tối + khung toàn màn hình ortho 30 — chỉ đọc.
var outDir = "C:/Users/VoTuan/AppData/Local/Temp/claude/s/986863412593/scratchpad/";
string[] pets = { "Pet_MiniReaper", "Pet_RedPhoenix", "Pet_DominanceDragon" };
var floor = new UnityEngine.Color(0.91f, 0.878f, 0.784f, 1f);
var night = new UnityEngine.Color(0.165f, 0.18f, 0.227f, 1f);
float[] shots = { 1.5f, 2.2f, 3.0f };
const int W = 360, H = 360, FW = 360, FH = 640;
var heroPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/Hero_Defalt/Hero_Default.prefab");

var sheet = new UnityEngine.Texture2D(W * shots.Length * 2, H * pets.Length, UnityEngine.TextureFormat.RGBA32, false);
var full = new UnityEngine.Texture2D(FW * pets.Length, FH, UnityEngine.TextureFormat.RGBA32, false);
var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
var ftex = new UnityEngine.Texture2D(FW, FH, UnityEngine.TextureFormat.RGBA32, false);
var rt = new UnityEngine.RenderTexture(W, H, 24);
var frt = new UnityEngine.RenderTexture(FW, FH, 24);
var log = "";

for (int row = 0; row < pets.Length; row++)
{
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/_Game/Data/Configs/Pet/" + pets[row] + ".asset"));
    var visualPrefab = (UnityEngine.GameObject)so.FindProperty("visualPrefab").objectReferenceValue;
    var auraPrefab = (UnityEngine.GameObject)so.FindProperty("auraVfx").objectReferenceValue;
    float vs = so.FindProperty("visualScale").floatValue;
    var auraOffset = so.FindProperty("auraOffset").vector2Value;
    float lift = so.FindProperty("followOffset").vector2Value.y;
    string idle = so.FindProperty("anims").FindPropertyRelative("idle").stringValue;

    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    try
    {
        var camGo = new UnityEngine.GameObject("cam");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
        var cam = camGo.AddComponent<UnityEngine.Camera>();
        cam.scene = scene; cam.orthographic = true;
        cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;

        var petRoot = new UnityEngine.GameObject("pet");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(petRoot, scene);
        petRoot.transform.position = new UnityEngine.Vector3(-3f, lift, 0f);
        var visual = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(visualPrefab, petRoot.transform);
        var s = visual.transform.localScale * vs; s.x = -UnityEngine.Mathf.Abs(s.x); // quay phải (art quay trái)
        visual.transform.localScale = s;
        var sa = visual.GetComponentInChildren<Spine.Unity.SkeletonAnimation>();
        sa.Initialize(true);
        if (!string.IsNullOrEmpty(idle)) sa.AnimationState.SetAnimation(0, idle, true);
        sa.GetComponent<UnityEngine.MeshRenderer>().sortingOrder = 10;
        var aura = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(auraPrefab, visual.transform);
        aura.transform.localPosition = auraOffset;
        foreach (var r in aura.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true)) r.sortingOrder += 10;
        var systems = aura.GetComponentsInChildren<UnityEngine.ParticleSystem>(true);

        var heroParent = new UnityEngine.GameObject("hero");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(heroParent, scene);
        heroParent.transform.localScale = UnityEngine.Vector3.one * 0.7f;
        var hero = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(heroPrefab, heroParent.transform);
        var heroSa = hero.GetComponentInChildren<Spine.Unity.SkeletonAnimation>();
        heroSa.Initialize(true);
        heroSa.GetComponent<UnityEngine.MeshRenderer>().sortingOrder = 20;

        const float dt = 1f / 60f;
        bool first = true; int shot = 0;
        for (float t = 0f; shot < shots.Length; t += dt)
        {
            sa.Update(dt); sa.LateUpdate();
            heroSa.Update(dt); heroSa.LateUpdate();
            foreach (var ps in systems) ps.Simulate(first ? 0f : dt, false, first, false);
            first = false;
            if (t + dt * 0.5f < shots[shot]) continue;

            cam.orthographicSize = 4.5f; cam.targetTexture = rt;
            cam.transform.position = new UnityEngine.Vector3(-3f, lift + 1.2f, -20f);
            UnityEngine.RenderTexture.active = rt;
            for (int b = 0; b < 2; b++)
            {
                cam.backgroundColor = b == 0 ? floor : night;
                cam.Render();
                tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
                sheet.SetPixels((b * shots.Length + shot) * W, (pets.Length - 1 - row) * H, W, H, tex.GetPixels());
            }
            if (shot == shots.Length - 1)
            {
                cam.orthographicSize = 30f; cam.targetTexture = frt; cam.backgroundColor = floor;
                cam.transform.position = new UnityEngine.Vector3(0f, 8f, -20f);
                cam.Render();
                UnityEngine.RenderTexture.active = frt;
                ftex.ReadPixels(new UnityEngine.Rect(0, 0, FW, FH), 0, 0); ftex.Apply();
                full.SetPixels(row * FW, 0, FW, FH, ftex.GetPixels());
            }
            shot++;
        }
        log += pets[row] + " ok; ";
    }
    finally
    {
        UnityEngine.RenderTexture.active = null;
        UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    }
}
System.IO.File.WriteAllBytes(outDir + "pet_aura_sheet.png", sheet.EncodeToPNG());
System.IO.File.WriteAllBytes(outDir + "pet_aura_fullscreen.png", full.EncodeToPNG());
return log;
