using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using FishNet.Object;
using FishNet.Component.Transforming;
using CatQuarium.Shop.Stock;

public static class BuildTruck
{
    const string Root = "Assets/CatQuarium/Content/Shop/Stock/";

    static Material Mat(Material template, string path, Color c)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(template) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static GameObject Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool collider)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var template = AssetDatabase.LoadAssetAtPath<Material>("Assets/CatQuarium/Content/Shop/Cleaning/Materials/MopHandle.mat");
        string mats = Root + "Materials/";
        if (!AssetDatabase.IsValidFolder(Root + "Materials")) AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Materials");
        var body = Mat(template, mats + "TruckBody.mat", new Color(0.9f, 0.92f, 0.95f));
        var accent = Mat(template, mats + "TruckAccent.mat", new Color(0.15f, 0.4f, 0.75f));
        var dark = Mat(template, mats + "TruckDark.mat", new Color(0.12f, 0.12f, 0.14f));

        // Config
        string soPath = Root + "Config/Truck.asset";
        var config = AssetDatabase.LoadAssetAtPath<TruckSO>(soPath);
        if (config == null) { config = ScriptableObject.CreateInstance<TruckSO>(); AssetDatabase.CreateAsset(config, soPath); }

        // Prefab
        string prefabPath = Root + "Prefabs/DeliveryTruck.prefab";
        var root = new GameObject("DeliveryTruck");
        root.AddComponent<NetworkObject>();
        var nt = root.AddComponent<NetworkTransform>();
        var nso = new SerializedObject(nt);
        nso.FindProperty("_clientAuthoritative").boolValue = false;
        nso.FindProperty("_synchronizePosition").boolValue = true;
        nso.FindProperty("_synchronizeRotation").boolValue = true;
        nso.FindProperty("_synchronizeScale").boolValue = false;
        nso.FindProperty("_interpolation").intValue = 2;
        nso.ApplyModifiedPropertiesWithoutUndo();
        var truck = root.AddComponent<DeliveryTruck>();

        var t = root.transform;
        Cube(t, "Bed", new Vector3(0, 0.15f, -0.675f), new Vector3(1.9f, 0.2f, 3.15f), accent, true);
        Cube(t, "Cab", new Vector3(0, 1.0f, 1.55f), new Vector3(1.9f, 1.5f, 1.3f), body, true);
        Cube(t, "Windscreen", new Vector3(0, 1.35f, 2.21f), new Vector3(1.7f, 0.5f, 0.05f), dark, false);
        Cube(t, "Bumper", new Vector3(0, 0.4f, 2.22f), new Vector3(1.9f, 0.2f, 0.12f), dark, false);
        var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        var cylMesh = cyl.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(cyl);
        foreach (float x in new[] { -0.9f, 0.9f })
            foreach (float z in new[] { -1.6f, 1.2f })
            {
                var w = new GameObject("Wheel"); w.transform.SetParent(t, false);
                w.transform.localPosition = new Vector3(x, 0.35f, z);
                w.transform.localRotation = Quaternion.Euler(0, 0, 90);
                w.transform.localScale = new Vector3(0.7f, 0.1f, 0.7f);
                w.AddComponent<MeshFilter>().sharedMesh = cylMesh;
                w.AddComponent<MeshRenderer>().sharedMaterial = dark;
            }
        var bed = new GameObject("BedZone"); bed.transform.SetParent(t, false); bed.transform.localPosition = new Vector3(0, 0.9f, -0.675f);
        var spots = new GameObject("Spots"); spots.transform.SetParent(t, false);
        var list = new System.Collections.Generic.List<Transform>();
        foreach (float z in new[] { -1.9f, -1.3f, -0.7f, -0.1f })
            foreach (float x in new[] { -0.6f, 0f, 0.6f })
            {
                var s = new GameObject("Spot"); s.transform.SetParent(spots.transform, false);
                s.transform.localPosition = new Vector3(x, 0.26f, z);
                list.Add(s.transform);
            }
        var tso = new SerializedObject(truck);
        tso.FindProperty("config").objectReferenceValue = config;
        tso.FindProperty("bed").objectReferenceValue = bed.transform;
        tso.FindProperty("bedSize").vector3Value = new Vector3(2.0f, 1.6f, 3.4f);
        var sp = tso.FindProperty("spots"); sp.arraySize = list.Count;
        for (int i = 0; i < list.Count; i++) sp.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        tso.ApplyModifiedPropertiesWithoutUndo();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();

        // Scene: the delivery and its route.
        var existing = Object.FindAnyObjectByType<StockDelivery>();
        if (existing != null) return log + "scene already has StockDelivery";
        var go = new GameObject("StockDelivery");
        Undo.RegisterCreatedObjectUndo(go, "Stock delivery");
        go.AddComponent<NetworkObject>();
        var sd = go.AddComponent<StockDelivery>();
        Transform Point(string n, Vector3 p, Quaternion r) { var o = new GameObject(n); o.transform.SetParent(go.transform, false); o.transform.SetPositionAndRotation(p, r); return o.transform; }
        var start = Point("TruckStart", new Vector3(515f, 22f, 273.5f), Quaternion.identity);
        var turn = Point("TruckTurn", new Vector3(488f, 22f, 273.4f), Quaternion.identity);
        var park = Point("TruckPark", new Vector3(488f, 22f, 264.6f), Quaternion.LookRotation(Vector3.forward));
        var exit = Point("TruckExit", new Vector3(461f, 22f, 273.5f), Quaternion.identity);
        var catalog = AssetDatabase.LoadAssetAtPath<ProductCatalogSO>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:ProductCatalogSO")[0]));
        var sso = new SerializedObject(sd);
        sso.FindProperty("config").objectReferenceValue = config;
        sso.FindProperty("products").objectReferenceValue = catalog;
        sso.FindProperty("truckPrefab").objectReferenceValue = prefab.GetComponent<NetworkObject>();
        sso.FindProperty("start").objectReferenceValue = start;
        sso.FindProperty("turn").objectReferenceValue = turn;
        sso.FindProperty("park").objectReferenceValue = park;
        sso.FindProperty("exit").objectReferenceValue = exit;
        sso.ApplyModifiedPropertiesWithoutUndo();

        // The dustbin moves aside for the truck.
        var shop = GameObject.Find("Town/Fish Shop").transform;
        var bin = shop.Find("DustBin");
        if (bin != null) bin.localPosition = new Vector3(-3.0f, 0f, -8.1f);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return "ok";
    }
}
