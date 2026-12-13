using UnityEngine;
using System.Text;
var sb = new StringBuilder();
foreach (var b in Object.FindObjectsByType<CatQuarium.Shop.Stock.CrateBin>(FindObjectsInactive.Include))
{
    sb.AppendLine(b.name + " world " + b.transform.position + " active " + b.gameObject.activeInHierarchy + " layer " + b.gameObject.layer);
    foreach (var c in b.GetComponentsInChildren<Collider>(true)) sb.AppendLine("  col " + c.name + " " + c.GetType().Name + " trig " + c.isTrigger + " layer " + c.gameObject.layer + " bounds " + c.bounds.center + " " + c.bounds.size);
}
foreach (var d in Object.FindObjectsByType<CatQuarium.Shop.Cleaning.DustBin>(FindObjectsInactive.Include)) sb.AppendLine("dustbin " + d.transform.position);
return sb.ToString();
