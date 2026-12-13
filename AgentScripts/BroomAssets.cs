using UnityEngine;
using UnityEditor;
using CatQuarium.Player.Equipment;
using CatQuarium.Shop.Cleaning;
using CatQuarium.Shop.Building;

public static class BroomAssets
{
    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        string cfg = "Assets/CatQuarium/Content/Shop/Cleaning/Config/";
        var dirt = AssetDatabase.LoadAssetAtPath<DirtSO>(cfg + "Dirt.asset");
        var mop = AssetDatabase.LoadAssetAtPath<EquipmentSO>("Assets/CatQuarium/Content/Player/Equipment/Config/Mop.asset");
        var d = new SerializedObject(dirt);
        log.AppendLine("broom=" + d.FindProperty("broom").objectReferenceValue + " sweepSeconds=" + d.FindProperty("sweepSeconds").floatValue + " cap=" + d.FindProperty("dustpanCapacity").intValue);
        d.FindProperty("broom").objectReferenceValue = mop;
        d.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(dirt);

        // The old mop is now the broom.
        var e = new SerializedObject(mop);
        e.FindProperty("displayName").stringValue = "Broom";
        e.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(mop);

        string mats = "Assets/CatQuarium/Content/Shop/Cleaning/Materials/";
        var handle = AssetDatabase.LoadAssetAtPath<Material>(mats + "MopHandle.mat");
        string brPath = mats + "BroomBristles.mat";
        var bristles = AssetDatabase.LoadAssetAtPath<Material>(brPath);
        if (bristles == null)
        {
            bristles = new Material(handle) { name = "BroomBristles" };
            var c = new Color(0.78f, 0.62f, 0.32f);
            if (bristles.HasProperty("_BaseColor")) bristles.SetColor("_BaseColor", c);
            if (bristles.HasProperty("_Color")) bristles.SetColor("_Color", c);
            AssetDatabase.CreateAsset(bristles, brPath);
        }

        // Pickup
        string pp = "Assets/CatQuarium/Content/Shop/Cleaning/Prefabs/MopPickup.prefab";
        var pc = PrefabUtility.LoadPrefabContents(pp);
        var head = pc.transform.Find("Head");
        head.GetComponent<MeshRenderer>().sharedMaterial = bristles;
        PrefabUtility.SaveAsPrefabAsset(pc, pp); PrefabUtility.UnloadPrefabContents(pc);

        // Player
        string pl = "Assets/CatQuarium/Content/Player/Prefabs/Player.prefab";
        var player = PrefabUtility.LoadPrefabContents(pl);
        var broom = player.GetComponentInChildren<PlayerBroom>(true);
        var dustpan = broom.GetComponent<PlayerDustpan>();
        if (dustpan == null) dustpan = broom.gameObject.AddComponent<PlayerDustpan>();
        var bs = new SerializedObject(broom);
        var ds = new SerializedObject(dustpan);
        ds.FindProperty("building").objectReferenceValue = bs.FindProperty("building").objectReferenceValue;
        ds.ApplyModifiedPropertiesWithoutUndo();
        bs.FindProperty("dustpan").objectReferenceValue = dustpan;
        bs.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine("PlayerBroom on " + broom.gameObject.name + " root has NetworkObject: " + (broom.GetComponentInParent<FishNet.Object.NetworkObject>(true) != null));
        var held = player.transform.Find("Camera/HeldMop");
        if (held != null) held.Find("Head").GetComponent<MeshRenderer>().sharedMaterial = bristles;
        else log.AppendLine("no HeldMop path");
        PrefabUtility.SaveAsPrefabAsset(player, pl); PrefabUtility.UnloadPrefabContents(player);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }
}
