using UnityEngine;
var h = GameObject.Find("Town/House (3)");
var town = GameObject.Find("Town").transform;
Transform first = null; foreach (Transform c in town) if (c.name == "House") { first = c; break; }
var r = first.Find("Kit").GetComponent<MeshRenderer>();
return "lightmaps " + LightmapSettings.lightmaps.Length + " renderer lmIndex " + r.lightmapIndex + " static " + UnityEditor.GameObjectUtility.GetStaticEditorFlags(first.Find("Kit").gameObject) + " mode " + UnityEditor.Lightmapping.lightingSettings?.name;
