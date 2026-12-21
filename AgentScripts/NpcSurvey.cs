using System.Linq;
using System.Text;
using CatQuarium.Environment.Npc;
using UnityEditor;
using UnityEngine;

/// Describes every townsfolk and shopkeeper, to compare before and after moving them onto prefabs.
public static class NpcSurvey
{
    public static string Run()
    {
        var sb = new StringBuilder();
        foreach (var n in Object.FindObjectsByType<TownNpc>(FindObjectsInactive.Include).Select(n => n.transform)
            .Concat(Object.FindObjectsByType<TalkingNpc>(FindObjectsInactive.Include).Select(n => n.transform))
            .Distinct().OrderBy(t => t.name).ThenBy(t => t.position.x))
        {
            sb.AppendLine($"{n.parent.name}/{n.name} pos={n.position:F3} rot={n.eulerAngles:F2} scale={n.lossyScale:F2} layer={n.gameObject.layer} static={n.gameObject.isStatic} active={n.gameObject.activeSelf}");
            sb.AppendLine("  " + string.Join(", ", n.GetComponents<Component>().Select(c => c == null ? "MISSING" : c.GetType().Name)));
            sb.AppendLine("  " + string.Join("; ", n.GetComponentsInChildren<Renderer>().Select(r =>
                $"{r.name} {r.transform.localPosition:F3} {r.transform.localScale:F2} {r.GetComponent<MeshFilter>().sharedMesh?.name} {r.sharedMaterial?.name} static={r.gameObject.isStatic} shadow={r.shadowCastingMode} colliders={r.GetComponents<Collider>().Length}")));
            foreach (var c in n.GetComponents<Component>())
            {
                if (c is Transform) continue;
                var it = new SerializedObject(c).GetIterator(); it.Next(true);
                var props = new StringBuilder();
                while (it.NextVisible(true))
                {
                    if (it.name == "SceneId") { continue; }
                    string v = it.propertyType == SerializedPropertyType.ObjectReference ? (it.objectReferenceValue ? it.objectReferenceValue.name : "null")
                        : it.propertyType == SerializedPropertyType.Generic ? null : it.boxedValue?.ToString();
                    if (v != null) props.Append(it.propertyPath + "=" + v + " ");
                }
                sb.AppendLine("  [" + c.GetType().Name + "] " + props);
            }
        }
        return sb.ToString();
    }
}
