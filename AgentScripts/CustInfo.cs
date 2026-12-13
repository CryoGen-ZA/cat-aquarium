using UnityEngine;
using UnityEngine.AI;
using System.Text;
using FishNet.Component.Transforming;
var sb = new StringBuilder();
var sp = Object.FindAnyObjectByType<CatQuarium.Shop.Customers.CustomerSpawner>();
var prefab = (FishNet.Object.NetworkObject)typeof(CatQuarium.Shop.Customers.CustomerSpawner).GetField("prefab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(sp);
sb.AppendLine("prefab " + UnityEditor.AssetDatabase.GetAssetPath(prefab));
foreach (var c in prefab.GetComponentsInChildren<Component>(true)) sb.AppendLine("  " + c.gameObject.name + ": " + c.GetType().Name);
var a = prefab.GetComponent<NavMeshAgent>();
sb.AppendLine("agent radius " + a.radius + " h " + a.height + " speed " + a.speed + " angular " + a.angularSpeed + " accel " + a.acceleration + " type " + a.agentTypeID + " stop " + a.stoppingDistance);
var nt = prefab.GetComponent<NetworkTransform>();
if (nt != null) { var so = new UnityEditor.SerializedObject(nt); var it = so.GetIterator(); it.Next(true); while (it.NextVisible(false)) sb.AppendLine("  nt " + it.propertyPath + " = " + (it.propertyType == UnityEditor.SerializedPropertyType.Boolean ? it.boolValue.ToString() : it.propertyType == UnityEditor.SerializedPropertyType.Integer ? it.intValue.ToString() : it.propertyType == UnityEditor.SerializedPropertyType.Float ? it.floatValue.ToString() : it.propertyType == UnityEditor.SerializedPropertyType.Enum ? it.enumValueIndex.ToString() : "")); }
var shop = Object.FindAnyObjectByType<CatQuarium.Shop.Building.BuildArea>();
sb.AppendLine("shop point " + shop.PointAt(new Vector2(0.5f, 0.85f)) + " till " + Object.FindAnyObjectByType<CatQuarium.Shop.Checkout.Till>()?.transform.position);
return sb.ToString();
