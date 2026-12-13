using UnityEngine;
using UnityEditor;
using FishNet.Object;
using CatQuarium.Shop.Deliveries;
using CatQuarium.Shop.Stock;
public static class ParcelWire
{
    public static string Run()
    {
        var cat = AssetDatabase.LoadAssetAtPath<ProductCatalogSO>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:ProductCatalogSO")[0]));
        var cfg = AssetDatabase.LoadAssetAtPath<DeliverySO>("Assets/CatQuarium/Content/Shop/Deliveries/Config/Deliveries.asset");
        var so = new SerializedObject(cfg);
        so.FindProperty("parcelPrefab").objectReferenceValue = cat.CratePrefab.GetComponent<NetworkObject>();
        so.ApplyModifiedProperties();
        string pp = "Assets/CatQuarium/Content/Player/Prefabs/Player.prefab";
        var player = PrefabUtility.LoadPrefabContents(pp);
        var d = player.GetComponent<PlayerDeliveries>();
        var dso = new SerializedObject(d);
        dso.FindProperty("carrier").objectReferenceValue = player.GetComponentInChildren<PlayerCarrier>(true);
        dso.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(player, pp); PrefabUtility.UnloadPrefabContents(player);
        AssetDatabase.SaveAssets();
        return "wired " + cat.CratePrefab.name;
    }
}
