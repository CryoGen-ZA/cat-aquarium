using UnityEngine;
using System.Text;
var sb = new StringBuilder();
Physics.SyncTransforms();
foreach (var s in Object.FindObjectsByType<CatQuarium.Shop.Deliveries.DeliveryStop>())
{
    var p = s.transform.position;
    var hits = Physics.OverlapSphere(p + Vector3.up * 1.2f, 1.0f, ~0, QueryTriggerInteraction.Ignore);
    var n = new System.Collections.Generic.List<string>();
    foreach (var h in hits) if (!(h is TerrainCollider)) n.Add(h.name);
    Physics.Raycast(p + Vector3.up * 5, Vector3.down, out var g, 10);
    sb.AppendLine(s.StopName + " " + p + " ground " + g.point.y + " near: " + string.Join(",", n));
}
return sb.ToString();
