using UnityEngine; using System.Text; using System.Linq;
var sb = new StringBuilder();
var town = GameObject.Find("/Town").transform;
foreach (Transform b in town) {
  if (b.name!="House" || b.childCount<20) continue;
  var g = b.Cast<Transform>().GroupBy(c=>c.name).Select(x=>x.Key+"x"+x.Count());
  sb.AppendLine(b.position+" "+string.Join(", ",g));
  foreach (Transform c in b) if (c.name!="Window" && c.name!="Walls"&&c.name!="Forecourt"&&c.name!="Door"&&c.name!="Awning"){
    var mr=c.GetComponent<MeshRenderer>();
    sb.AppendLine($"   {c.name} lp={c.localPosition} ls={c.localScale} mat={(mr?mr.sharedMaterial.name:"-")}");}
  var ys = b.Cast<Transform>().Where(c=>c.name=="Window").Select(c=>c.localPosition.y).Distinct().OrderBy(y=>y);
  sb.AppendLine("   window ys: "+string.Join(",",ys));
  break;
}
// cottage roof mesh bounds
var h = town.Cast<Transform>().First(t=>t.name=="House"&&t.childCount==6);
foreach (Transform c in h) if (c.name=="Roof"){ var m=c.GetComponent<MeshFilter>().sharedMesh; sb.AppendLine("RoofMesh bounds "+m.bounds+" verts "+m.vertexCount);}
sb.AppendLine("Books children not hidden: "+string.Join(",",town.Find("Books").Cast<Transform>().Where(c=>c.gameObject.activeSelf).Select(c=>c.name)));
return sb.ToString();
