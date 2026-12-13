using UnityEngine;
using UnityEngine.ProBuilder;
using System.Linq;
using System.Text;
var sb = new StringBuilder();
var town = GameObject.Find("Town").transform;
foreach (Transform c in town)
{
    if (c.name != "House") continue;
    var kit = c.Find("Kit"); var w = c.Find("Walls");
    var mf = kit.GetComponent<MeshFilter>().sharedMesh;
    var mats = kit.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m.name);
    var pb = kit.GetComponent<ProBuilderMesh>();
    var pos = pb.positions; var names = kit.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m.name).ToArray();
    Bounds wood = new Bounds(); bool any = false;
    foreach (var f in pb.faces) { if (names[Mathf.Min(f.submeshIndex, names.Length - 1)] != "Wood") continue; var vs = f.distinctIndexes.Select(i => pos[i]).ToArray(); var b = new Bounds(vs[0], Vector3.zero); foreach (var v in vs) b.Encapsulate(v); if (!any) { wood = b; any = true; } else wood.Encapsulate(b); }
    sb.AppendLine(c.GetSiblingIndex() + " " + c.position + " rot " + c.eulerAngles.y + " walls " + w.localScale + "@" + w.localPosition + " verts " + mf.vertexCount + " bounds " + mf.bounds.size + " mats " + string.Join("/", mats) + " door " + (any ? wood.center + " " + wood.size : "none") + " kids " + string.Join(",", c.Cast<Transform>().Select(t => t.name)));
}
return sb.ToString();
