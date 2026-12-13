using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using CatQuarium.Shop.Deliveries;

public static class BuildMarker
{
    public static string Run()
    {
        const string Dir = "Assets/CatQuarium/Content/Shop/Deliveries";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Materials/Beacon.mat");
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, Dir + "/Materials/Beacon.mat");
        }
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        mat.SetColor("_BaseColor", new Color(1f, 0.82f, 0.23f, 0.3f));
        EditorUtility.SetDirty(mat);

        var root = new GameObject("DeliveryBeacon");
        var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pillar.name = "Pillar";
        Object.DestroyImmediate(pillar.GetComponent<Collider>());
        pillar.transform.SetParent(root.transform, false);
        pillar.transform.localPosition = new Vector3(0f, 8f, 0f);
        pillar.transform.localScale = new Vector3(0.5f, 8f, 0.5f);
        var r = pillar.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        var beacon = PrefabUtility.SaveAsPrefabAsset(root, Dir + "/Prefabs/DeliveryBeacon.prefab");
        Object.DestroyImmediate(root);

        const string PlayerPath = "Assets/CatQuarium/Content/Player/Prefabs/Player.prefab";
        var player = PrefabUtility.LoadPrefabContents(PlayerPath);
        var panel = player.GetComponentInChildren<DeliveryPanel>(true);
        var marker = panel.GetComponent<DeliveryMarker>();
        if (marker == null) marker = panel.gameObject.AddComponent<DeliveryMarker>();
        var setup = new SerializedObject(player.GetComponent<CatQuarium.Player.LocalPlayerSetup>());
        var so = new SerializedObject(marker);
        so.FindProperty("deliveries").objectReferenceValue = player.GetComponent<PlayerDeliveries>();
        so.FindProperty("view").objectReferenceValue = setup.FindProperty("view").objectReferenceValue;
        so.FindProperty("document").objectReferenceValue = new SerializedObject(player.GetComponent<PlayerDeliveries>()).FindProperty("document").objectReferenceValue;
        so.FindProperty("beaconPrefab").objectReferenceValue = beacon;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
        PrefabUtility.UnloadPrefabContents(player);
        AssetDatabase.SaveAssets();
        return "wired on " + PlayerPath;
    }
}
