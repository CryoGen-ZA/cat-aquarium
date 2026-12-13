using UnityEngine;
using UnityEditor;
using System.Text;
using CatQuarium.Player.Equipment;
public static class InspectRack
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CatQuarium/Content/Player/Prefabs/Player.prefab");
        var hot = player.GetComponentInChildren<PlayerHotbar>(true);
        var held = new SerializedObject(hot).FindProperty("held");
        var vis = held.GetArrayElementAtIndex(1).FindPropertyRelative("Visual").objectReferenceValue as GameObject;
        sb.AppendLine("HeldMop at " + vis.transform.localPosition + " rot " + vis.transform.localEulerAngles + " scale " + vis.transform.localScale + " active " + vis.activeSelf);
        foreach (var t in vis.GetComponentsInChildren<Transform>(true)) sb.AppendLine("  " + t.name + " pos " + t.localPosition + " rot " + t.localEulerAngles + " scale " + t.localScale + " " + string.Join(",", System.Array.ConvertAll(t.GetComponents<Component>(), c => c ? c.GetType().Name : "missing")));
        var rack = GameObject.Find("Town/Fish Shop/RodRack");
        foreach (var c in rack.GetComponents<Component>()) sb.AppendLine("RodRack comp " + c.GetType().Name);
        var er = rack.GetComponent<EquipmentRack>();
        var so = new SerializedObject(er);
        var it = so.GetIterator(); it.Next(true);
        while (it.NextVisible(true)) sb.AppendLine("  " + it.propertyPath + " " + it.propertyType + (it.propertyType==SerializedPropertyType.ObjectReference ? " "+(it.objectReferenceValue?it.objectReferenceValue.name:"null") : ""));
        foreach (Transform t in rack.transform) sb.AppendLine("  child " + t.name + " " + t.localPosition + " kids " + t.childCount);
        var mp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CatQuarium/Content/Shop/Cleaning/Prefabs/MopPickup.prefab");
        var pole = mp.transform.Find("Pole");
        sb.AppendLine("mat " + pole.GetComponent<MeshRenderer>().sharedMaterial + " mesh " + pole.GetComponent<MeshFilter>().sharedMesh);
        var box = mp.GetComponent<BoxCollider>(); sb.AppendLine("box " + box.center + " " + box.size);
        var d = AssetDatabase.LoadAssetAtPath<Object>("Assets/DefaultPrefabObjects.asset");
        sb.AppendLine("DefaultPrefabObjects " + (d ? "found" : "missing"));
        return sb.ToString();
    }
}
