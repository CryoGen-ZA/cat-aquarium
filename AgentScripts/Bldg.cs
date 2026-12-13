using UnityEngine;
using System.Text;
var sb = new StringBuilder();
foreach (var n in new[] { "Hardware", "Cafe", "Books", "Florist", "Toys", "Pawn Shop", "Fish Shop" })
{
    var t = GameObject.Find("Town/" + n)?.transform;
    if (t == null) { sb.AppendLine(n + " missing"); continue; }
    sb.AppendLine("== " + n + " pos " + t.position + " rot " + t.eulerAngles + " scale " + t.localScale);
    foreach (Transform c in t)
    {
        var col = c.GetComponent<Collider>();
        sb.AppendLine("  " + c.name + " lpos " + c.localPosition + " lscale " + c.localScale + " lrot " + c.localEulerAngles + " act " + c.gameObject.activeSelf + (col ? " COL " + col.GetType().Name + " " + col.bounds.size : "") + (c.childCount > 0 ? " kids " + c.childCount : ""));
    }
}
return sb.ToString();
