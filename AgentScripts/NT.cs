using UnityEngine;
using UnityEditor;
using System.Text;
public static class NT
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var npc = Object.FindAnyObjectByType<CatQuarium.Environment.Npc.TownNpc>();
        foreach (var c in npc.GetComponents<Component>()) sb.AppendLine(c.GetType().FullName);
        var nt = npc.GetComponent<FishNet.Component.Transforming.NetworkTransform>();
        var so = new SerializedObject(nt); var it = so.GetIterator(); it.Next(true);
        while (it.NextVisible(true))
        {
            string v = it.propertyType == SerializedPropertyType.Boolean ? it.boolValue.ToString() : it.propertyType == SerializedPropertyType.Integer ? it.intValue.ToString() : it.propertyType == SerializedPropertyType.Float ? it.floatValue.ToString() : it.propertyType == SerializedPropertyType.Enum ? it.enumValueIndex.ToString() : "";
            if (v != "") sb.AppendLine("  " + it.propertyPath + " = " + v);
        }
        // Road, cars and what is around the planned route.
        Physics.SyncTransforms();
        foreach (var p in new[] { new Vector3(488, 23.2f, 270.5f), new Vector3(488, 23.2f, 266f), new Vector3(488, 23.2f, 272.7f), new Vector3(500, 23.2f, 273.5f), new Vector3(475, 23.2f, 273.5f) })
        {
            var hits = Physics.OverlapBox(p, new Vector3(1.3f, 1.0f, 2.4f));
            var names = new System.Collections.Generic.List<string>();
            foreach (var h in hits) if (!(h is TerrainCollider)) names.Add(h.name + "(" + (h.transform.parent ? h.transform.parent.name : "") + ")");
            sb.AppendLine(p + " -> " + string.Join(", ", names));
        }
        return sb.ToString();
    }
}
