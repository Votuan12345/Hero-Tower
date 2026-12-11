// Ảnh kiểm tra Khỉ bậc 1/2/3: mỗi bậc 3 ô = idle (giáp + gậy bậc đó), attack1 giữa đòn (gậy phải hiện), cưỡi mây bậc đó.
var outDir = @"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\";
const string D = "Assets/_Game/Data/Configs/Hero/DivineSimian/";
var heroPath = "Assets/_Game/Prefabs/Character/Heroes/DivineSimian/Hero_DivineSimian.prefab";
UnityEditor.AssetDatabase.Refresh();
var heroGo = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(heroPath);
heroGo.GetComponent<Spine.Unity.SkeletonAnimation>().skeletonDataAsset.Clear();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 5f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.91f, 0.88f, 0.78f, 1f);
const int W = 300;
var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
var sheet = new UnityEngine.Texture2D(W * 3, W * 3, UnityEngine.TextureFormat.RGBA32, false);
var info = new System.Text.StringBuilder();
var armor = new[] { "Skin_Armor_Simian", "Skin_Armor_Simian_2", "Skin_Armor_Simian_3" };
var staff = new[] { "Weapon_Staff_Simian", "Weapon_Staff_Simian_2", "Weapon_Staff_Simian_3" };
var cloud = new[] { "Weapon_Cloud_Simian", "Weapon_Cloud_Simian_2", "Weapon_Cloud_Simian_3" };
for (int tier = 0; tier < 3; tier++)
    for (int c = 0; c < 3; c++)
    {
        var skinSo = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.SkinDataSO>(D + armor[tier] + ".asset");
        var weapon = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(D + (c == 2 ? cloud[tier] : staff[tier]) + ".asset");
        var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(heroGo, scene);
        var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
        var skin = new Spine.Skin("combo");
        foreach (var n in new[] { "default", skinSo.skinName, weapon.skinName })
        {
            var sk = sa.Skeleton.Data.FindSkin(n);
            if (sk != null) skin.AddSkin(sk); else if (n != "default") info.AppendLine("MISSING skin " + n);
        }
        sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
        // idle trước rồi mới attack1 để tái hiện lỗi alpha giữ lại từ anim trước
        sa.AnimationState.SetAnimation(0, "anim_skin_new/idle", false); sa.Update(0.1f);
        if (c == 1) { var te = sa.AnimationState.SetAnimation(0, "anim_skin_new/attack1", false); te.MixDuration = 0; sa.Update(0.6f); }
        sa.LateUpdate();
        if (c == 1)
        {
            var slot = sa.Skeleton.FindSlot("gay_nhu_y_fr");
            info.AppendLine("tier" + (tier + 1) + " attack1 staff alpha " + slot.A + " attach " + (slot.Attachment != null ? slot.Attachment.Name : "-"));
        }
        if (c == 2 && weapon.mountPrefab != null)
        {
            var m = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(weapon.mountPrefab, scene);
            m.transform.position = hero.transform.position;
        }
        cam.transform.position = new UnityEngine.Vector3(0f, 2.6f, -20f);
        cam.Render(); UnityEngine.RenderTexture.active = rt;
        var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
        tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
        sheet.SetPixels(c * W, (2 - tier) * W, W, W, tex.GetPixels());
        foreach (var go in scene.GetRootGameObjects()) if (go != camGo) UnityEngine.Object.DestroyImmediate(go);
    }
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "simian_tiers.png", sheet.EncodeToPNG());
System.IO.File.WriteAllText(outDir + "simian_tiers.txt", info.ToString());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
