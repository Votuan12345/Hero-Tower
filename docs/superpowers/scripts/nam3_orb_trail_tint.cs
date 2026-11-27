// Đuôi lửa độc của PoisonOrb_NamEnemy: đẩy màu về xanh độc (bản CFXR gốc ra vàng nhạt khi HDR bị clamp).
var path = "Assets/_Game/Prefabs/Arrow/PoisonOrb_NamEnemy.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
var f = root.transform.Find("ToxicFlame");
var m1 = f.GetComponent<UnityEngine.ParticleSystem>().main; m1.startColor = new UnityEngine.Color(0.22f, 0.85f, 0.1f, 1f);
var m2 = f.Find("White Center").GetComponent<UnityEngine.ParticleSystem>().main; m2.startColor = new UnityEngine.Color(0.4f, 1f, 0.3f, 0.75f);
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
return "tinted";
