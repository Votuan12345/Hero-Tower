// Play mode: dump node + entity + neighbor + có đường từ hero không (chỉ đọc).
var sb = new System.Text.StringBuilder();
var map = HeroTower.Map.MapController.Current; var p = GameManager.Instance.Player;
foreach (var n in map.GetAllNodes())
{
    var ents = string.Join(",", System.Linq.Enumerable.Select(n.Entities, x => (x as UnityEngine.Component) ? ((UnityEngine.Component)x).name : x.GetType().Name));
    var nbs = string.Join(",", System.Linq.Enumerable.Select(n.Neighbors, x => x.NodeId));
    sb.AppendLine(n.NodeId + " path=" + (map.FindPath(p.CurrentNode, n) != null) + " blocked=" + n.IsBlocked + " ents=[" + ents + "] nb=[" + nbs + "]");
}
return sb.ToString();
