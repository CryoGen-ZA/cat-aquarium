using UnityEngine; using System.Text; using System.Linq;
var sb = new StringBuilder();
var st = GameObject.Find("/Streets").transform;
foreach (var nm in new[]{"StreetLamp","Bench","Bin","Tree","ParkedCar"}) {
  var o = st.Cast<Transform>().First(c=>c.name==nm);
  sb.AppendLine($"## {nm} pos={o.position} rot={o.eulerAngles} comps={string.Join(",",o.GetComponents<Component>().Select(c=>c.GetType().Name))} kids={o.childCount}");
  foreach (Transform c in o) { var mr=c.GetComponent<MeshRenderer>(); var mf=c.GetComponent<MeshFilter>();
    sb.AppendLine($"   {c.name} lp={c.localPosition} lr={c.localEulerAngles} ls={c.localScale} mat={(mr?mr.sharedMaterial.name:"-")} mesh={(mf&&mf.sharedMesh?mf.sharedMesh.name:"-")} comps={string.Join(",",c.GetComponents<Component>().Select(x=>x.GetType().Name))}"); }
}
return sb.ToString();
