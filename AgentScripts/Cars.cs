using UnityEngine;
using System.Text;
public static class Cars
{
    public static string Run()
    {
        var sb = new StringBuilder();
        foreach (var go in Object.FindObjectsByType<Transform>())
        {
            if (go.name != "ParkedCar") continue;
            var cols = go.GetComponentsInChildren<Collider>();
            Bounds b = default; bool first = true;
            foreach (var c in cols) { if (first) { b = c.bounds; first = false; } else b.Encapsulate(c.bounds); }
            if (b.center.x > 470 && b.center.x < 510 && b.center.z > 255 && b.center.z < 285) sb.AppendLine("car " + b.min + " .. " + b.max);
        }
        foreach (var go in Object.FindObjectsByType<Transform>())
            if (go.name == "Road" && go.position.x > 400 && go.position.z > 250 && go.position.z < 290)
            { var r = go.GetComponent<Renderer>(); sb.AppendLine("road " + go.position + " " + (r ? r.bounds.size.ToString() : "") + " scale " + go.localScale); }
        return sb.ToString();
    }
}
