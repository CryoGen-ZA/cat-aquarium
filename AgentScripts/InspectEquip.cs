using UnityEngine;
using UnityEditor;
using System.Text;
using CatQuarium.Player.Equipment;
public static class InspectEquip
{
    static void Dump(SerializedObject so, StringBuilder sb)
    {
        var it = so.GetIterator();
        bool enter = true;
        while (it.NextVisible(enter))
        {
            enter = false;
            if (it.propertyType == SerializedPropertyType.ObjectReference)
                sb.AppendLine("  " + it.propertyPath + " = " + (it.objectReferenceValue ? it.objectReferenceValue.name + " (" + AssetDatabase.GetAssetPath(it.objectReferenceValue) + ")" : "null"));
            else if (it.propertyType == SerializedPropertyType.Generic) { }
            else sb.AppendLine("  " + it.propertyPath + " = " + it.propertyType);
        }
    }
    public static string Run()
    {
        var sb = new StringBuilder();
        foreach (var g in AssetDatabase.FindAssets("t:EquipmentSO"))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            sb.AppendLine(p);
            Dump(new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>(p)), sb);
        }
        var cat = AssetDatabase.FindAssets("t:EquipmentCatalogSO");
        foreach (var g in cat)
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            sb.AppendLine("CATALOG " + p);
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>(p));
            var it = so.GetIterator(); it.Next(true);
            while (it.NextVisible(true)) sb.AppendLine("  " + it.propertyPath + " " + it.propertyType + (it.propertyType==SerializedPropertyType.ObjectReference ? " "+(it.objectReferenceValue?it.objectReferenceValue.name:"null") : ""));
        }
        var pickup = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CatQuarium/Content/Shop/Cleaning/Prefabs/MopPickup.prefab");
        sb.AppendLine("MopPickup:");
        foreach (var t in pickup.GetComponentsInChildren<Transform>(true)) sb.AppendLine("  " + t.name + " " + string.Join(",", System.Array.ConvertAll(t.GetComponents<Component>(), c => c ? c.GetType().Name : "missing")) + " pos " + t.localPosition + " scale " + t.localScale);
        var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CatQuarium/Content/Player/Prefabs/Player.prefab");
        var hot = player.GetComponentInChildren<PlayerHotbar>(true);
        sb.AppendLine("Hotbar on " + hot.name);
        var hso = new SerializedObject(hot);
        var held = hso.FindProperty("held");
        sb.AppendLine("held size " + (held != null ? held.arraySize : -1));
        if (held != null) for (int i = 0; i < held.arraySize; i++) { var e = held.GetArrayElementAtIndex(i); sb.AppendLine("  [" + i + "] " + (e.FindPropertyRelative("Item").objectReferenceValue?.name) + " -> " + (e.FindPropertyRelative("Visual").objectReferenceValue as GameObject)?.transform.parent.name + "/" + (e.FindPropertyRelative("Visual").objectReferenceValue?.name)); }
        return sb.ToString();
    }
}
