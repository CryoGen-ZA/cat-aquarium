using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using CatQuarium.Player.Equipment;
using CatQuarium.Aquatics.Tanks;

public static class BuildFlakes
{
    const string Root = "Assets/CatQuarium/Content/Aquatics/Tanks/";
    const string MopPickup = "Assets/CatQuarium/Content/Shop/Cleaning/Prefabs/MopPickup.prefab";

    static Material _bottle, _cap;

    static void Bottle(Transform parent, Vector3 pos, Quaternion rot, float s, Mesh cyl)
    {
        var root = new GameObject("Bottle"); root.transform.SetParent(parent, false);
        root.transform.localPosition = pos; root.transform.localRotation = rot;
        Part(root.transform, "Body", new Vector3(0, 0.09f * s, 0), new Vector3(0.07f * s, 0.09f * s, 0.07f * s), cyl, _bottle);
        Part(root.transform, "Cap", new Vector3(0, 0.2f * s, 0), new Vector3(0.05f * s, 0.02f * s, 0.05f * s), cyl, _cap);
    }

    static void Part(Transform parent, string name, Vector3 pos, Vector3 scale, Mesh mesh, Material mat)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static Material MakeMaterial(Material template, string path, Color c)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(template) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var mopPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MopPickup);
        var cyl = mopPrefab.transform.Find("Pole").GetComponent<MeshFilter>().sharedMesh;
        var template = mopPrefab.transform.Find("Pole").GetComponent<MeshRenderer>().sharedMaterial;
        _bottle = MakeMaterial(template, Root + "Materials/FlakesBottle.mat", new Color(0.93f, 0.55f, 0.16f));
        _cap = MakeMaterial(template, Root + "Materials/FlakesCap.mat", new Color(0.85f, 0.2f, 0.2f));

        // Equipment asset
        string soPath = Root + "Config/FishFlakes.asset";
        var flakes = AssetDatabase.LoadAssetAtPath<EquipmentSO>(soPath);
        if (flakes == null)
        {
            flakes = ScriptableObject.CreateInstance<EquipmentSO>();
            AssetDatabase.CreateAsset(flakes, soPath);
        }
        var fso = new SerializedObject(flakes);
        fso.FindProperty("displayName").stringValue = "Fish flakes";
        fso.ApplyModifiedPropertiesWithoutUndo();

        // Pickup prefab
        string pickupPath = Root + "Prefabs/FishFlakesPickup.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(pickupPath) == null)
        {
            AssetDatabase.CopyAsset(MopPickup, pickupPath);
        }
        var contents = PrefabUtility.LoadPrefabContents(pickupPath);
        foreach (var n in new[] { "Pole", "Head", "Bottle" })
        {
            var t = contents.transform.Find(n);
            if (t) Object.DestroyImmediate(t.gameObject);
        }
        Bottle(contents.transform, Vector3.zero, Quaternion.identity, 1f, cyl);
        var box = contents.GetComponent<BoxCollider>(); box.center = new Vector3(0, 0.11f, 0); box.size = new Vector3(0.12f, 0.22f, 0.12f);
        var ep = new SerializedObject(contents.GetComponent<EquipmentPickup>());
        ep.FindProperty("item").objectReferenceValue = flakes; ep.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(contents, pickupPath);
        PrefabUtility.UnloadPrefabContents(contents);
        var pickupAsset = AssetDatabase.LoadAssetAtPath<GameObject>(pickupPath);
        fso = new SerializedObject(flakes);
        fso.FindProperty("worldPrefab").objectReferenceValue = pickupAsset.GetComponent<FishNet.Object.NetworkObject>();
        fso.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(flakes);

        // Catalog (append only)
        var catalog = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/CatQuarium/Content/Player/Equipment/Config/EquipmentCatalog.asset");
        var cso = new SerializedObject(catalog);
        var items = cso.FindProperty("items");
        bool have = false;
        for (int i = 0; i < items.arraySize; i++) if (items.GetArrayElementAtIndex(i).objectReferenceValue == flakes) have = true;
        if (!have) { items.arraySize++; items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue = flakes; cso.ApplyModifiedPropertiesWithoutUndo(); }
        log.AppendLine("catalog size " + items.arraySize);

        // Tank care
        var care = AssetDatabase.LoadAssetAtPath<TankCareSO>(Root + "Config/TankCare.asset");
        var cs = new SerializedObject(care);
        cs.FindProperty("flakes").objectReferenceValue = flakes;
        cs.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(care);
        AssetDatabase.SaveAssets();

        // Player prefab
        string playerPath = "Assets/CatQuarium/Content/Player/Prefabs/Player.prefab";
        var player = PrefabUtility.LoadPrefabContents(playerPath);
        var hotbar = player.GetComponentInChildren<PlayerHotbar>(true);
        var held = new SerializedObject(hotbar).FindProperty("held");
        bool hasHeld = false;
        for (int i = 0; i < held.arraySize; i++) if (held.GetArrayElementAtIndex(i).FindPropertyRelative("Item").objectReferenceValue == flakes) hasHeld = true;
        if (!hasHeld)
        {
            var mopVisual = held.GetArrayElementAtIndex(1).FindPropertyRelative("Visual").objectReferenceValue as GameObject;
            var camera = mopVisual.transform.parent;
            var visual = new GameObject("HeldFlakes"); visual.transform.SetParent(camera, false);
            Bottle(visual.transform, new Vector3(0.38f, -0.5f, 1.0f), Quaternion.Euler(-10f, 0f, 15f), 1.6f, cyl);
            // Hotbar visuals use the camera's layer; copy it from the mop.
            foreach (var t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = mopVisual.layer;
            visual.SetActive(false);
            var hso = new SerializedObject(hotbar);
            var h = hso.FindProperty("held");
            h.arraySize++;
            var e = h.GetArrayElementAtIndex(h.arraySize - 1);
            e.FindPropertyRelative("Item").objectReferenceValue = flakes;
            e.FindPropertyRelative("Visual").objectReferenceValue = visual;
            hso.ApplyModifiedPropertiesWithoutUndo();
        }
        var cleaning = player.GetComponentInChildren<GlassCleaningPanel>(true);
        var feeding = cleaning.GetComponent<FeedingPanel>();
        if (feeding == null) feeding = cleaning.gameObject.AddComponent<FeedingPanel>();
        var src = new SerializedObject(cleaning); var dst = new SerializedObject(feeding);
        foreach (var n in new[] { "player", "document", "interactor", "view" })
            dst.FindProperty(n).objectReferenceValue = src.FindProperty(n).objectReferenceValue;
        dst.FindProperty("glideSeconds").floatValue = src.FindProperty("glideSeconds").floatValue;
        dst.FindProperty("hotbar").objectReferenceValue = hotbar;
        dst.ApplyModifiedPropertiesWithoutUndo();
        var wheel = player.GetComponentInChildren<TankWheel>(true);
        var wso = new SerializedObject(wheel); wso.FindProperty("feeding").objectReferenceValue = feeding; wso.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(player, playerPath);
        PrefabUtility.UnloadPrefabContents(player);

        AssetDatabase.SaveAssets();
        log.AppendLine("done");
        return log.ToString();
    }
}
