using UnityEngine; using System.Linq;
var town = GameObject.Find("/Town").transform;
var h = town.Cast<Transform>().First(t=>t.name=="House"&&t.childCount==6);
var m = h.Find("Roof").GetComponent<MeshFilter>().sharedMesh;
return string.Join(" ", m.vertices.Distinct().Select(v=>v.ToString("F1")));
