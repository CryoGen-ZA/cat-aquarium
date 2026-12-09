using UnityEngine;
using System.Text;
var sb = new StringBuilder();
var t = GameObject.Find("/Town/Books").transform;
sb.AppendLine($"Books pos={t.position} rot={t.eulerAngles} scale={t.localScale}");
foreach (Transform c in t) {
  var mr = c.GetComponent<MeshRenderer>(); var bc = c.GetComponent<BoxCollider>();
  sb.AppendLine($"{c.name} lp={c.localPosition} lr={c.localEulerAngles} ls={c.localScale} mat={(mr? mr.sharedMaterial.name:"-")} mesh={(c.TryGetComponent<MeshFilter>(out var mf)&&mf.sharedMesh?mf.sharedMesh.name:"-")} bc={(bc? bc.size.ToString():"-")}");
}
return sb.ToString();
