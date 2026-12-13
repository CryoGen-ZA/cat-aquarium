using UnityEngine;
using UnityEngine.ProBuilder;
using System.Text;
using System.Linq;
var sb = new StringBuilder();
foreach (var n in new[] { "Hardware", "Cafe", "Books", "Florist", "Toys", "Pawn Shop" })
{
    var k = GameObject.Find("Town/" + n + "/Kit");
    var pb = k.GetComponent<ProBuilderMesh>();
    var mats = k.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m.name).ToArray();
    sb.AppendLine("== " + n + " " + string.Join(",", mats));
    var pos = pb.positions;
    var wood = new Bounds(); bool any = false;
    foreach (var f in pb.faces)
    {
        string mn = mats[Mathf.Min(f.submeshIndex, mats.Length - 1)];
        if (mn != "Wood") continue;
        var vs = f.distinctIndexes.Select(i => pos[i]).ToArray();
        var b = new Bounds(vs[0], Vector3.zero); foreach (var v in vs) b.Encapsulate(v);
        if (!any) { wood = b; any = true; } else wood.Encapsulate(b);
    }
    sb.AppendLine("  wood total bounds c " + wood.center + " s " + wood.size);
}
return sb.ToString();
