using UnityEngine;
using UnityEngine.ProBuilder;
using System.Text;
using System.Linq;
var sb = new StringBuilder();
foreach (var n in new[] { "Hardware", "Cafe", "Florist" })
{
    var k = GameObject.Find("Town/" + n + "/Kit");
    var pb = k.GetComponent<ProBuilderMesh>();
    sb.AppendLine("== " + n + " pb " + (pb != null) + " faces " + (pb ? pb.faceCount : -1) + " verts " + k.GetComponent<MeshFilter>().sharedMesh.vertexCount + " mats " + string.Join(",", k.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m.name)));
    if (pb == null) continue;
    var pos = pb.positions;
    foreach (var f in pb.faces)
    {
        var vs = f.distinctIndexes.Select(i => pos[i]).ToArray();
        var b = new Bounds(vs[0], Vector3.zero); foreach (var v in vs) b.Encapsulate(v);
        float area = 0; var idx = f.indexes; for (int i = 0; i + 2 < idx.Count; i += 3) area += Vector3.Cross(pos[idx[i + 1]] - pos[idx[i]], pos[idx[i + 2]] - pos[idx[i]]).magnitude / 2;
        if (area > 12) sb.AppendLine("  face area " + area.ToString("0.0") + " bounds c " + b.center + " s " + b.size + " nrm " + UnityEngine.ProBuilder.Math.Normal(pb, f) + " sub " + f.submeshIndex);
    }
}
return sb.ToString();
