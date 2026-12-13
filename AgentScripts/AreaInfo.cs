using UnityEngine;
using System.Text;
using UnityEngine.AI;
using Unity.AI.Navigation;
var sb = new StringBuilder();
foreach (var path in new[] { "Town/Fish Shop/ShopFloorArea", "Town/Fish Shop/StaffOnly", "Town/Fish Shop/NoRidingZone" })
{
    var t = GameObject.Find(path)?.transform;
    if (t == null) { sb.AppendLine(path + " missing"); continue; }
    foreach (var c in t.GetComponents<Component>()) sb.AppendLine(path + ": " + c.GetType().Name);
    var v = t.GetComponent<NavMeshModifierVolume>();
    if (v != null) sb.AppendLine("  vol size " + v.size + " center " + v.center + " area " + v.area);
    var bc = t.GetComponent<BoxCollider>(); if (bc) sb.AppendLine("  box " + bc.size + " " + bc.center + " trig " + bc.isTrigger);
}
var s = Object.FindAnyObjectByType<NavMeshSurface>();
sb.AppendLine("surface collect " + s.collectObjects + " layers " + s.layerMask.value + " useGeo " + s.useGeometry + " size " + s.size);
for (int i = 0; i < 6; i++) sb.AppendLine("area " + i + " " + NavMesh.GetAreaFromName(i == 0 ? "Walkable" : i == 1 ? "Not Walkable" : i == 2 ? "Jump" : "") );
sb.AppendLine("Shop " + NavMesh.GetAreaFromName("Shop") + " Staff " + NavMesh.GetAreaFromName("Staff"));
return sb.ToString();
