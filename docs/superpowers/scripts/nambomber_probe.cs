// Play mode: trạng thái Bomber + hero (chỉ đọc).
var sb = new System.Text.StringBuilder();
var gm = GameManager.Instance;
var p = gm != null ? gm.Player : null;
sb.AppendLine("player=" + (p ? p.name + " pos=" + p.transform.position + " power=" + p.CurrentPower + " node=" + p.CurrentNode?.NodeId : "null") + " t=" + UnityEngine.Time.time);
foreach (var b in UnityEngine.Object.FindObjectsByType<HeroTower.Entities.BomberEntity>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{
    var bomb = b.Bomb;
    sb.AppendLine(b.name + " id=" + b.GetInstanceID() + " active=" + b.gameObject.activeInHierarchy + " node=" + b.OccupiedNode?.NodeId + " power=" + b.Power + " pos=" + b.transform.position
        + " bombActive=" + (bomb ? bomb.gameObject.activeSelf.ToString() : "-")
        + " bombModel=" + (bomb ? bomb.transform.GetChild(0).gameObject.activeInHierarchy.ToString() : "-"));
}
return sb.ToString();
