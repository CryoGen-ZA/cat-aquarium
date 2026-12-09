using UnityEngine; using System.Text;
var sb = new StringBuilder();
var town = GameObject.Find("/Town").transform;
int i=0;
foreach (Transform b in town) {
  if (b.name!="House" ) continue;
  if (i++ > 2 && b.childCount < 20) continue;
  sb.AppendLine($"## {b.name} pos={b.position} rot={b.eulerAngles} children={b.childCount}");
  int n=0;
  foreach (Transform c in b) { if (n++>14) break;
    var mr=c.GetComponent<MeshRenderer>(); var mf=c.GetComponent<MeshFilter>();
    sb.AppendLine($" {c.name} lp={c.localPosition} lr={c.localEulerAngles} ls={c.localScale} mat={(mr?mr.sharedMaterial.name:"-")} mesh={(mf&&mf.sharedMesh?mf.sharedMesh.name:"-")}");
  }
}
return sb.ToString();
