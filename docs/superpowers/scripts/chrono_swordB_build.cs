// Đòn B kiếm Chrono (idempotent). Từ vệt 2D eff_sword_attacks_3 (đầu nhọn = điểm bắt đầu theo mắt user) tạo:
//  - Sword/SlashB_Chrono: step sword_attacks_2_3, chém từ dưới-sau lên trước (flip 0, xoay 20).
//  - Sword/ChopB_Chrono : step sword_attacks_3, bổ 0.30–0.40 từ sau-trên qua đầu xuống trước (flip 1, xoay -142).
// Góc chọn bằng chrono_swordB_orient.cs. Scale event = 1 (user yêu cầu).
const string dir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dir + "eff_sword_attacks_3.prefab");
const float speed = 1.15f;
UnityEngine.GameObject Build(string name, float flipX, float rotDeg, UnityEngine.Vector3 sparksPos)
{
    var tmp = UnityEngine.Object.Instantiate(src);
    tmp.name = name;
    foreach (var ps in tmp.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var m = ps.main;
        if (ps.gameObject == tmp) { m.duration = 0.984f / speed; continue; }
        m.simulationSpeed = speed;
        if (ps.name == "Finisher arc")
        {
            m.startDelay = 0f;
            m.startRotation = rotDeg * UnityEngine.Mathf.Deg2Rad;
            ps.GetComponent<UnityEngine.ParticleSystemRenderer>().flip = new UnityEngine.Vector3(flipX, 0f, 0f);
        }
        else if (ps.name == "Trailing sparks")
        {
            m.startDelay = 0.06f;
            ps.transform.localPosition = sparksPos;
        }
    }
    var p = UnityEditor.PrefabUtility.SaveAsPrefabAsset(tmp, dir + "Sword/" + name + ".prefab");
    UnityEngine.Object.DestroyImmediate(tmp);
    return p;
}
var slash = Build("SlashB_Chrono", 0f, 20f, new UnityEngine.Vector3(4.2f, 3.15f, 0f));
var chop = Build("ChopB_Chrono", 1f, -142f, new UnityEngine.Vector3(4.5f, 0.1f, 0f));

var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset");
var s0 = w.attackB.steps[0];
var s1 = w.attackB.steps[1];
if (s0.animationName != "sword_attacks_2/sword_attacks_2_3" || s1.animationName != "sword_attacks_3") return "unexpected steps";
var e0 = s0.vfxEvents[0];
e0.vfxPrefab = slash; e0.delay = 0.1f; e0.offset = UnityEngine.Vector3.zero;
e0.localRotation = UnityEngine.Vector3.zero; e0.localScale = new UnityEngine.Vector3(-1f, 1f, 1f);
s0.hitEvents[0].delay = 0.17f;
var e1 = s1.vfxEvents[0];
e1.vfxPrefab = chop; e1.delay = 0.29f; e1.offset = new UnityEngine.Vector3(0f, 1.4f, 0f);
e1.localRotation = UnityEngine.Vector3.zero; e1.localScale = new UnityEngine.Vector3(-1f, 1f, 1f);
s1.hitEvents[0].delay = 0.367f;
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssets();
return "ok slash=" + UnityEditor.AssetDatabase.GetAssetPath(slash) + " chop=" + UnityEditor.AssetDatabase.AssetPathToGUID(UnityEditor.AssetDatabase.GetAssetPath(chop));
