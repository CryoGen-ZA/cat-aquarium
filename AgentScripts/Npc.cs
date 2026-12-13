using UnityEngine;
using System.Text;
public static class NpcLook
{
    static void Dump(Transform t, StringBuilder sb, int d)
    {
        var r = t.GetComponent<Renderer>();
        sb.AppendLine(new string(' ', d * 2) + t.name + " pos " + t.localPosition + " scale " + t.localScale + (r ? " mat " + r.sharedMaterial.name : ""));
        foreach (Transform c in t) Dump(c, sb, d + 1);
    }
    public static string Run()
    {
        var sb = new StringBuilder();
        var npc = Object.FindAnyObjectByType<CatQuarium.Environment.Npc.TownNpc>();
        Dump(npc.transform, sb, 0);
        sb.AppendLine("npc world " + npc.transform.position + " layer " + npc.gameObject.layer + " collider " + npc.GetComponent<Collider>());
        Physics.SyncTransforms();
        foreach (var p in new[] { new Vector3(493.5f, 22f, 242.5f), new Vector3(482f, 22f, 242.5f), new Vector3(488f, 22f, 242.5f) })
        {
            var hits = Physics.OverlapBox(p + Vector3.up, new Vector3(0.6f, 1f, 0.6f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            var n = new System.Collections.Generic.List<string>();
            foreach (var h in hits) if (!(h is TerrainCollider)) n.Add(h.name + "/" + (h.transform.parent ? h.transform.parent.name : ""));
            sb.AppendLine(p + " -> " + string.Join(", ", n));
            if (Physics.Raycast(p + Vector3.up * 5, Vector3.down, out var g, 10)) sb.AppendLine("   ground " + g.point.y + " " + g.collider.name);
        }
        return sb.ToString();
    }
}
