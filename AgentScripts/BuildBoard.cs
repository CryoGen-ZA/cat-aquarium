using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Reflection;
using System.Text;
using FishNet.Object;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Deliveries;
using CatQuarium.Shop.Customers;
using CatQuarium.Environment.Vehicles;
using CatQuarium.Environment.Npc;

public static class BuildBoard
{
    static Material Mat(string name, Color c)
    {
        string path = "Assets/CatQuarium/Content/Shop/Deliveries/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var template = AssetDatabase.LoadAssetAtPath<Material>("Assets/CatQuarium/Content/Shop/Stock/Materials/TruckBody.mat");
        m = new Material(template) { name = name };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    public static string Run()
    {
        var log = new StringBuilder();
        string root = "Assets/CatQuarium/Content/Shop/Deliveries";
        foreach (var d in new[] { root, root + "/Config", root + "/Prefabs", root + "/Materials" })
            if (!AssetDatabase.IsValidFolder(d)) AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(d).Replace('\\', '/'), System.IO.Path.GetFileName(d));

        string cfgPath = root + "/Config/Deliveries.asset";
        var cfg = AssetDatabase.LoadAssetAtPath<DeliverySO>(cfgPath);
        if (cfg == null) { cfg = ScriptableObject.CreateInstance<DeliverySO>(); AssetDatabase.CreateAsset(cfg, cfgPath); }

        var catalog = AssetDatabase.LoadAssetAtPath<BuildCatalogSO>("Assets/CatQuarium/Content/Shop/Building/Config/BuildCatalog.asset");
        string itemPath = "Assets/CatQuarium/Content/Shop/Building/Config/DeliveryBoard.asset";
        var item = AssetDatabase.LoadAssetAtPath<WallItemSO>(itemPath);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<WallItemSO>();
            AssetDatabase.CreateAsset(item, itemPath);
        }

        // Prefab
        string prefabPath = root + "/Prefabs/DeliveryBoard.prefab";
        var go = new GameObject("DeliveryBoard");
        var box = go.AddComponent<BoxCollider>(); box.size = new Vector3(0.9f, 1.1f, 0.05f); box.center = new Vector3(0, 0, 0.025f);
        go.AddComponent<NetworkObject>();
        var placed = go.AddComponent<PlacedItem>();
        go.AddComponent<FreePickUp>();
        var board = go.AddComponent<DeliveryBoard>();
        MakeBox(go.transform, "Backing", new Vector3(0, 0, 0.02f), new Vector3(0.9f, 1.1f, 0.04f), Mat("BoardWood", new Color(0.45f, 0.3f, 0.17f)));
        MakeBox(go.transform, "Paper1", new Vector3(-0.2f, 0.25f, 0.045f), new Vector3(0.35f, 0.4f, 0.01f), Mat("BoardPaper", new Color(0.95f, 0.92f, 0.8f)));
        MakeBox(go.transform, "Paper2", new Vector3(0.22f, 0.3f, 0.045f), new Vector3(0.3f, 0.35f, 0.01f), Mat("BoardPaper", new Color(0.95f, 0.92f, 0.8f)));
        MakeBox(go.transform, "Paper3", new Vector3(0f, -0.25f, 0.045f), new Vector3(0.5f, 0.35f, 0.01f), Mat("BoardPaper", new Color(0.95f, 0.92f, 0.8f)));
        MakeBox(go.transform, "Pin", new Vector3(0f, 0.45f, 0.05f), new Vector3(0.08f, 0.08f, 0.02f), Mat("BoardPin", new Color(0.85f, 0.15f, 0.15f)));
        var bso = new SerializedObject(board);
        bso.FindProperty("config").objectReferenceValue = cfg;
        bso.FindProperty("catalog").objectReferenceValue = catalog;
        bso.ApplyModifiedPropertiesWithoutUndo();
        var pso = new SerializedObject(placed);
        pso.FindProperty("item").objectReferenceValue = item;
        pso.ApplyModifiedPropertiesWithoutUndo();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);

        var iso = new SerializedObject(item);
        iso.FindProperty("displayName").stringValue = "Delivery board";
        iso.FindProperty("category").enumValueIndex = (int)PlaceableCategory.Decoration;
        iso.FindProperty("size").vector3Value = new Vector3(0.9f, 1.1f, 0.05f);
        iso.FindProperty("price").intValue = 30;
        iso.FindProperty("decorationPercent").floatValue = 1f;
        iso.FindProperty("prefab").objectReferenceValue = prefab.GetComponent<NetworkObject>();
        iso.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(item);

        var cso = new SerializedObject(catalog);
        var items = cso.FindProperty("items");
        bool listed = false;
        for (int i = 0; i < items.arraySize; i++) if (items.GetArrayElementAtIndex(i).objectReferenceValue == item) listed = true;
        if (!listed) { items.arraySize++; items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue = item; cso.ApplyModifiedPropertiesWithoutUndo(); }

        // Player prefab
        string pp = "Assets/CatQuarium/Content/Player/Prefabs/Player.prefab";
        var player = PrefabUtility.LoadPrefabContents(pp);
        var rider = player.GetComponentInChildren<PlayerRider>(true);
        var req = player.GetComponentInChildren<RequestPanel>(true);
        var deliveries = player.GetComponent<PlayerDeliveries>();
        if (deliveries == null) deliveries = player.AddComponent<PlayerDeliveries>();
        var panel = req.GetComponent<DeliveryPanel>();
        if (panel == null) panel = req.gameObject.AddComponent<DeliveryPanel>();
        var dso = new SerializedObject(deliveries);
        dso.FindProperty("config").objectReferenceValue = cfg;
        dso.FindProperty("rider").objectReferenceValue = rider;
        dso.FindProperty("document").objectReferenceValue = new SerializedObject(req).FindProperty("document").objectReferenceValue;
        dso.ApplyModifiedPropertiesWithoutUndo();
        var src = new SerializedObject(req); var dst = new SerializedObject(panel);
        foreach (var n in new[] { "player", "document", "interactor" })
            dst.FindProperty(n).objectReferenceValue = src.FindProperty(n).objectReferenceValue;
        dst.FindProperty("deliveries").objectReferenceValue = deliveries;
        dst.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine("rider on " + rider.gameObject.name + ", doc " + (dso.FindProperty("document").objectReferenceValue != null));
        PrefabUtility.SaveAsPrefabAsset(player, pp); PrefabUtility.UnloadPrefabContents(player);

        // Scene stops
        if (Object.FindAnyObjectByType<DeliveryStop>() == null)
        {
            var parent = new GameObject("DeliveryStops");
            foreach (var (name, x, z) in new[] { ("Hardware", 452f, 243f), ("Books", 542.37f, 243f), ("Pawn Shop", 525.87f, 243f), ("Cafe", 535.37f, 243f), ("Florist", 531.93f, 235f), ("Toys", 519.43f, 235f) })
            {
                var s = new GameObject(name + " Door");
                s.transform.SetParent(parent.transform);
                s.transform.position = new Vector3(x, 22f, z);
                var st = s.AddComponent<DeliveryStop>();
                var sso = new SerializedObject(st); sso.FindProperty("stopName").stringValue = name; sso.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
        AssetDatabase.SaveAssets();
        return log.ToString() + "done";
    }

    static void MakeBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material m)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = name; c.transform.SetParent(parent, false);
        c.transform.localPosition = pos; c.transform.localScale = scale;
        Object.DestroyImmediate(c.GetComponent<Collider>());
        c.GetComponent<Renderer>().sharedMaterial = m;
    }
}
