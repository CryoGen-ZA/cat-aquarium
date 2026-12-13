using UnityEngine;
using System.Text;
var sb = new StringBuilder();
foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
{
    if (t.name == "Door" || t.name == "SignBoard" || t.name.Contains("Entrance") || t.name.Contains("FrontDoor"))
        sb.AppendLine(t.name + " | " + (t.parent ? t.parent.name : "-") + " | " + (t.parent && t.parent.parent ? t.parent.parent.name : "-") + " | " + t.position + " fwd " + t.forward + " active " + t.gameObject.activeInHierarchy);
}
var st = Object.FindAnyObjectByType<CatQuarium.Environment.Vehicles.BicycleStand>();
sb.AppendLine("stand " + (st ? st.transform.position.ToString() : "none"));
return sb.ToString();
