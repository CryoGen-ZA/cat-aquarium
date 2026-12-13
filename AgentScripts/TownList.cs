using UnityEngine;
using System.Text;
var sb = new StringBuilder();
var town = GameObject.Find("Town").transform;
foreach (Transform c in town)
{
    var w = c.Find("Walls");
    sb.AppendLine(c.name + " | kids " + c.childCount + " | pos " + c.position + " rot " + c.eulerAngles.y + (w ? " walls " + w.localScale + " collider " + (w.GetComponent<Collider>() ? "y" : "n") : "") + " | prefab? " + UnityEditor.PrefabUtility.IsPartOfAnyPrefab(c.gameObject));
}
var tf = Object.FindAnyObjectByType<CatQuarium.Environment.Npc.RequestNpc>();
sb.AppendLine("collector " + tf.transform.position);
return sb.ToString();
