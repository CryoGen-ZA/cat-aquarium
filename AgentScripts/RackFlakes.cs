using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using CatQuarium.Player.Equipment;

public static class RackFlakes
{
    public static string Run()
    {
        var rack = GameObject.Find("Town/Fish Shop/RodRack");
        if (rack.transform.Find("Slot7") != null) return "already";
        var flakes = AssetDatabase.LoadAssetAtPath<EquipmentSO>("Assets/CatQuarium/Content/Aquatics/Tanks/Config/FishFlakes.asset");
        var er = rack.GetComponent<EquipmentRack>();
        var so = new SerializedObject(er);
        var items = so.FindProperty("items"); var spots = so.FindProperty("spots");
        float[] xs = { 1.23f, 1.58f };
        for (int k = 0; k < 2; k++)
        {
            int n = 7 + k;
            var slot = (GameObject)Object.Instantiate(rack.transform.Find("Slot6").gameObject, rack.transform);
            slot.name = "Slot" + n; slot.transform.localPosition = new Vector3(xs[k], 0.62f, 0.03f);
            Undo.RegisterCreatedObjectUndo(slot, "Flakes slot");
            var rs = new SerializedObject(slot.GetComponent<RackSlot>()); rs.FindProperty("rack").objectReferenceValue = er; rs.FindProperty("index").intValue = 5 + k + 1; rs.ApplyModifiedPropertiesWithoutUndo();
            var spot = new GameObject("Spot"); spot.transform.SetParent(rack.transform, false);
            spot.transform.localPosition = new Vector3(xs[k], 0.62f, 0.14f);
            Undo.RegisterCreatedObjectUndo(spot, "Flakes spot");
            items.arraySize++; items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue = flakes;
            spots.arraySize++; spots.GetArrayElementAtIndex(spots.arraySize - 1).objectReferenceValue = spot.transform;
        }
        so.ApplyModifiedProperties();
        // The rails run out to the new bottles.
        foreach (Transform t in rack.transform)
            if (t.name == "Rail") { t.localScale = new Vector3(2.8f, t.localScale.y, t.localScale.z); t.localPosition += new Vector3(0.35f, 0, 0); }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return "ok items " + items.arraySize;
    }
}
