using UnityEngine;
using System.Text;
var sb = new StringBuilder();
foreach (var l in GameObject.Find("Town/Fish Shop").GetComponentsInChildren<Light>(true))
    sb.AppendLine(l.transform.parent.name + "/" + l.name + " type " + l.type + " int " + l.intensity + " range " + l.range + " col " + l.color + " shadows " + l.shadows + " mode " + l.lightmapBakeType + " pos " + l.transform.localPosition);
var pc = GameObject.Find("Player");
var cc = Object.FindAnyObjectByType<CharacterController>(FindObjectsInactive.Include);
sb.AppendLine("cc " + (cc ? cc.radius + " h " + cc.height : "none (prefab only)"));
return sb.ToString();
