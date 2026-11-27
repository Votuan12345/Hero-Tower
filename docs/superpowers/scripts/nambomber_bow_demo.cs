// Play mode (level test bản cung): hero cầm Weapon_Bow_1, chạm Node_2 (Nam Bomber 200).
// mode trong scratchpad/mode.txt: "win" (power 5000) | "lose" (power 50). Log khoảng cách hero↔quái + trạng thái bom.
var S = "C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/faa43cde-d71d-4333-bee3-09f4760d54e6/scratchpad/";
var mode = System.IO.File.Exists(S + "mode.txt") ? System.IO.File.ReadAllText(S + "mode.txt").Trim() : "win";
var p = GameManager.Instance.Player;
var bow = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Items/Weapon_Data/Weapon_Bow_1.asset");
p.SetWeapon(bow);
p.SetPower(mode == "win" ? 5000 : 50, false, false);
var map = HeroTower.Map.MapController.Current;
var target = map.GetNodeById("Node_2");
HeroTower.Entities.EnemyEntity enemy = null;
foreach (var en in target.Entities) if (en is HeroTower.Entities.EnemyEntity ee) enemy = ee;
var tap = typeof(HeroTower.Player.PlayerController).GetMethod("HandleNodeTapped", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
var log = new System.Text.StringBuilder();
log.AppendLine("mode=" + mode + " weapon=" + p.CurrentWeapon + " enemy=" + (enemy ? enemy.name : "null") + " ranged=" + (enemy ? enemy.IsRangedAttacker.ToString() : "-"));
float t0 = UnityEngine.Time.realtimeSinceStartup; bool tapped = false; float next = 0f; string lastState = "";
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!UnityEditor.EditorApplication.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    var t = UnityEngine.Time.realtimeSinceStartup - t0;
    if (!tapped && t > 1.5f) { tap.Invoke(p, new object[] { target }); tapped = true; log.AppendLine("tap at " + t.ToString("0.0")); }
    var st = p.StateMachine.CurrentState?.GetType().Name;
    if (t < next && st == lastState) return;
    next = t + 1f; lastState = st;
    var dist = enemy ? UnityEngine.Vector2.Distance(p.transform.position, enemy.transform.position) : -1f;
    var b = enemy as HeroTower.Entities.BomberEntity;
    log.AppendLine("t=" + t.ToString("0.0") + " state=" + st + " power=" + p.CurrentPower + " dist=" + dist.ToString("0.00") + " enemyActive=" + (enemy ? enemy.gameObject.activeInHierarchy.ToString() : "-") + " bomb=" + (b && b.Bomb ? b.Bomb.gameObject.activeInHierarchy.ToString() : "-"));
    if (t > (mode == "win" ? 24f : 9f))
    {
        UnityEditor.EditorApplication.update -= cb;
        System.IO.File.WriteAllText(S + "bow_" + mode + ".txt", log.ToString());
    }
};
UnityEditor.EditorApplication.update += cb;
return "demo " + mode;
