using UnityEngine;
using System.Text;
using EditorSM = UnityEditor.SceneManagement.EditorSceneManager;
public static class Clearance
{
    public static string Run()
    {
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        // Reversing corridor, truck facing +z (length 4.5, width 1.9, above the wheels).
        for (float z = 273.4f; z >= 264.6f; z -= 0.8f)
        {
            var hits = Physics.OverlapBox(new Vector3(488f, 23.0f, z), new Vector3(0.95f, 0.75f, 2.25f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            var names = new System.Collections.Generic.List<string>();
            foreach (var h in hits) if (!(h is TerrainCollider) && h.name != "Road") names.Add(h.name + "/" + (h.transform.parent ? h.transform.parent.name : ""));
            if (names.Count > 0) sb.AppendLine("z " + z.ToString("0.0") + " -> " + string.Join(", ", names));
        }
        // Road lane east and west of the turning point, truck facing -x.
        foreach (float x in new[] { 515f, 505f, 495f, 488f, 480f, 470f, 461f })
        {
            var hits = Physics.OverlapBox(new Vector3(x, 23.0f, 273.5f), new Vector3(2.25f, 0.75f, 0.95f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            var names = new System.Collections.Generic.List<string>();
            foreach (var h in hits) if (!(h is TerrainCollider) && h.name != "Road") names.Add(h.name);
            if (names.Count > 0) sb.AppendLine("x " + x + " -> " + string.Join(", ", names));
        }
        var sd = Object.FindAnyObjectByType<CatQuarium.Shop.Stock.StockDelivery>();
        var no = sd.GetComponent<FishNet.Object.NetworkObject>();
        var so = new UnityEditor.SerializedObject(no);
        var it = so.GetIterator(); it.Next(true);
        while (it.NextVisible(true)) if (it.propertyPath.ToLower().Contains("sceneid")) sb.AppendLine(it.propertyPath + " = " + it.longValue);
        sb.AppendLine("done");
        return sb.ToString();
    }
}
