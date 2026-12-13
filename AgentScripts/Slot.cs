using UnityEngine;
using UnityEditor;
using System.Text;
public static class SlotDump
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var rack = GameObject.Find("Town/Fish Shop/RodRack");
        var slot = rack.transform.Find("Slot6").GetComponent<CatQuarium.Player.Equipment.RackSlot>();
        var so = new SerializedObject(slot); var it = so.GetIterator(); it.Next(true);
        while (it.NextVisible(true)) sb.AppendLine(it.propertyPath + " " + it.propertyType + " " + (it.propertyType==SerializedPropertyType.Integer? it.intValue.ToString(): it.propertyType==SerializedPropertyType.ObjectReference ? (it.objectReferenceValue?it.objectReferenceValue.name:"null") : ""));
        var b = rack.transform.Find("Slot6").GetComponent<BoxCollider>(); sb.AppendLine("box " + b.center + b.size);
        return sb.ToString();
    }
}
