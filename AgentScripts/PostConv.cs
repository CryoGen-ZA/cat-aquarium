using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Text;
var sb = new StringBuilder();
var town = GameObject.Find("Town").transform;
int prefabs = 0, houses = 0;
foreach (Transform c in town)
{
    var kit = c.Find("Kit"); if (kit == null) continue;
    bool pf = PrefabUtility.IsPartOfPrefabInstance(c.gameObject);
    if (pf) prefabs++;
    if (c.name.StartsWith("House")) houses++;
    if (c.name.StartsWith("House") || true)
        sb.AppendLine(c.name + " | " + c.position + " rot " + c.eulerAngles.y + " | prefab " + pf + " | wall " + kit.GetComponent<MeshRenderer>().sharedMaterials[0].name + " awn " + kit.GetComponent<MeshRenderer>().sharedMaterials.Last().name + " | stop " + (c.GetComponentInChildren<CatQuarium.Shop.Deliveries.DeliveryStop>() != null));
}
sb.AppendLine("prefab instances " + prefabs + " houses " + houses + " stops " + Object.FindObjectsByType<CatQuarium.Shop.Deliveries.DeliveryStop>().Length + " DeliveryStops root " + (GameObject.Find("DeliveryStops") != null));
return sb.ToString();
