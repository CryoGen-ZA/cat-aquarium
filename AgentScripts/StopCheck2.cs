using UnityEngine;
using System.Text;
using UnityEngine.AI;
var sb = new StringBuilder();
Physics.SyncTransforms();
int bad = 0;
foreach (var s in Object.FindObjectsByType<CatQuarium.Shop.Deliveries.DeliveryStop>())
{
    var p = s.transform.position;
    var hits = Physics.OverlapSphere(p + Vector3.up * 1.2f, 0.6f, ~0, QueryTriggerInteraction.Ignore);
    var n = new System.Collections.Generic.List<string>();
    foreach (var h in hits) if (!(h is TerrainCollider)) n.Add(h.name + "/" + h.transform.root.name);
    bool nav = NavMesh.SamplePosition(p, out var nh, 2f, NavMesh.AllAreas);
    if (n.Count > 0 || !nav) { bad++; sb.AppendLine(s.StopName + " " + p + " inside: " + string.Join(",", n) + " nav " + nav); }
}
// shop reachable?
var shop = Object.FindAnyObjectByType<CatQuarium.Shop.Building.BuildArea>();
var spawner = Object.FindAnyObjectByType<CatQuarium.Shop.Customers.CustomerSpawner>();
var path = new NavMeshPath();
NavMesh.SamplePosition(spawner.RandomPoint(), out var a, 3f, NavMesh.AllAreas);
NavMesh.SamplePosition(shop.PointAt(new Vector2(0.5f, 0.85f)), out var b, 3f, NavMesh.AllAreas);
bool ok = NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
return sb + "bad stops " + bad + " | spawn->shop path " + ok + " " + path.status;
