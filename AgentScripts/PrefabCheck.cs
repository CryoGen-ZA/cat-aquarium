using UnityEngine;
using UnityEditor;
using System.Text;
using System.Linq;
var sb = new StringBuilder();
foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/CatQuarium/Content/Environment/World/Buildings" }))
{
    var path = AssetDatabase.GUIDToAssetPath(g);
    var root = PrefabUtility.LoadPrefabContents(path);
    var kit = root.transform.Find("Kit");
    var mf = kit.GetComponent<MeshFilter>();
    var subs = AssetDatabase.LoadAllAssetsAtPath(path).Count(o => o is Mesh);
    sb.AppendLine(System.IO.Path.GetFileName(path) + " kit verts " + (mf.sharedMesh ? mf.sharedMesh.vertexCount : -1) + " meshAssets " + subs + " stop " + (root.GetComponentInChildren<CatQuarium.Shop.Deliveries.DeliveryStop>() != null) + " interior " + (root.transform.Find("Interior") != null));
    PrefabUtility.UnloadPrefabContents(root);
}
return sb.ToString();
