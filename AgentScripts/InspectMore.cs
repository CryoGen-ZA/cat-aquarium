using UnityEngine;
using UnityEditor;
using System.Text;
using CatQuarium.Player.Equipment;
public static class InspectMore
{
    static void Dump(Object o, StringBuilder sb)
    {
        var so = new SerializedObject(o);
        var it = so.GetIterator(); it.Next(true);
        while (it.NextVisible(true))
        {
            if (it.propertyPath.StartsWith("m_Script")) continue;
            string v = it.propertyType == SerializedPropertyType.ObjectReference ? (it.objectReferenceValue ? it.objectReferenceValue.name + "<" + it.objectReferenceValue.GetType().Name + ">" : "null") : it.propertyType == SerializedPropertyType.Float ? it.floatValue.ToString() : it.propertyType.ToString();
            sb.AppendLine("    " + it.propertyPath + " = " + v);
        }
    }
    public static string Run()
    {
        var sb = new StringBuilder();
        var mp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CatQuarium/Content/Shop/Cleaning/Prefabs/MopPickup.prefab");
        sb.AppendLine("EquipmentPickup:"); Dump(mp.GetComponent<EquipmentPickup>(), sb);
        var rack = GameObject.Find("Town/Fish Shop/RodRack");
        foreach (Transform t in rack.transform)
        {
            var r = t.GetComponent<Renderer>();
            sb.AppendLine(t.name + " scale " + t.localScale + " comps " + string.Join(",", System.Array.ConvertAll(t.GetComponents<Component>(), c => c.GetType().Name)) + (r ? " bounds " + r.bounds.size : ""));
        }
        var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CatQuarium/Content/Player/Prefabs/Player.prefab");
        var gc = player.GetComponentInChildren<CatQuarium.Aquatics.Tanks.GlassCleaningPanel>(true);
        sb.AppendLine("GlassCleaningPanel on " + gc.gameObject.name);
        foreach (var c in gc.GetComponents<Component>()) sb.AppendLine("  " + c.GetType().Name);
        Dump(gc, sb);
        var tw = player.GetComponentInChildren<CatQuarium.Aquatics.Tanks.TankWheel>(true);
        sb.AppendLine("TankWheel on " + tw.gameObject.name); Dump(tw, sb);
        var care = AssetDatabase.FindAssets("t:TankCareSO");
        foreach (var g in care) sb.AppendLine("care " + AssetDatabase.GUIDToAssetPath(g));
        return sb.ToString();
    }
}
