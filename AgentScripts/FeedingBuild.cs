using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using CatQuarium.Player.Equipment;
using CatQuarium.Aquatics.Tanks;

// Makes the feeding bottle, and takes the flakes off the rack and out of the hotbar.
public static class FeedingBuild
{
    const string Root = "Assets/CatQuarium/Content/Aquatics/Tanks/";
    const string PickupPath = Root + "Prefabs/FishFlakesPickup.prefab";
    const string FlakesPath = Root + "Config/FishFlakes.asset";
    const string BottlePath = Root + "Prefabs/FeedingBottle.prefab";
    const string FlakeMaterialPath = Root + "Materials/FishFlake.mat";
    const string PlayerPath = "Assets/CatQuarium/Content/Player/Prefabs/Player.prefab";

    public static string Run()
    {
        string log = Bottle();
        log += Wire();
        log += Rack();
        log += Catalog();
        AssetDatabase.DeleteAsset(FlakesPath);
        AssetDatabase.DeleteAsset(PickupPath);
        AssetDatabase.SaveAssets();
        return log;
    }

    static string Bottle()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(BottlePath) != null) return "bottle already\n";

        var pickup = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPath);
        var parts = pickup.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f => f.name);
        var mesh = parts["Body"].sharedMesh;

        var root = new GameObject("FeedingBottle");
        var bottle = new GameObject("Bottle");
        bottle.transform.SetParent(root.transform, false);
        // Upside down: the cap is at the mouth, on the pivot, and the body above it.
        Part(bottle.transform, "Cap", mesh, parts["Cap"].GetComponent<MeshRenderer>().sharedMaterial, 0f, 0.038f, 0.03f);
        Part(bottle.transform, "Body", mesh, parts["Body"].GetComponent<MeshRenderer>().sharedMaterial, 0.03f, 0.054f, 0.14f);

        var material = AssetDatabase.LoadAssetAtPath<Material>(FlakeMaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "FishFlake" };
            material.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(material, FlakeMaterialPath);
        }

        var flakes = new GameObject("Flakes", typeof(ParticleSystem));
        flakes.transform.SetParent(root.transform, false);
        flakes.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var system = flakes.GetComponent<ParticleSystem>();
        var main = system.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = 0.8f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.016f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.6f, 0.12f), new Color(0.72f, 0.2f, 0.08f));
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
        main.gravityModifier = 0.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;
        var emission = system.emission;
        emission.rateOverTime = 0f;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 30f;
        shape.radius = 0.012f;
        var renderer = flakes.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        PrefabUtility.SaveAsPrefabAsset(root, BottlePath);
        Object.DestroyImmediate(root);
        return "bottle made\n";
    }

    // A cylinder from a height above the pivot, so wide and so tall.
    static void Part(Transform parent, string name, Mesh mesh, Material material, float from, float width, float height)
    {
        var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(parent, false);
        Vector3 size = mesh.bounds.size;
        part.transform.localScale = new Vector3(width / size.x, height / size.y, width / size.z);
        part.transform.localPosition = new Vector3(0f, from + height * 0.5f, 0f);
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    static string Wire()
    {
        var flakes = AssetDatabase.LoadAssetAtPath<EquipmentSO>(FlakesPath);
        var player = PrefabUtility.LoadPrefabContents(PlayerPath);

        var feeding = new SerializedObject(player.GetComponentInChildren<FeedingPanel>(true));
        feeding.FindProperty("bottlePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(BottlePath);
        feeding.ApplyModifiedPropertiesWithoutUndo();

        var hotbar = new SerializedObject(player.GetComponentInChildren<PlayerHotbar>(true));
        var held = hotbar.FindProperty("held");
        int removed = 0;
        for (int i = held.arraySize - 1; i >= 0; i--)
        {
            var entry = held.GetArrayElementAtIndex(i);
            if (flakes == null || entry.FindPropertyRelative("Item").objectReferenceValue != flakes) continue;

            var visual = entry.FindPropertyRelative("Visual").objectReferenceValue as GameObject;
            held.DeleteArrayElementAtIndex(i);
            hotbar.ApplyModifiedPropertiesWithoutUndo();
            Object.DestroyImmediate(visual);
            removed++;
        }

        PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
        PrefabUtility.UnloadPrefabContents(player);
        return "held visuals removed " + removed + "\n";
    }

    static string Rack()
    {
        var flakes = AssetDatabase.LoadAssetAtPath<EquipmentSO>(FlakesPath);
        var rack = GameObject.Find("Town/Fish Shop/RodRack");
        if (rack.transform.Find("Slot7") == null) return "rack already\n";

        var so = new SerializedObject(rack.GetComponent<EquipmentRack>());
        var items = so.FindProperty("items");
        var spots = so.FindProperty("spots");
        while (items.arraySize > 0 && items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue == flakes)
        {
            var spot = (Transform)spots.GetArrayElementAtIndex(spots.arraySize - 1).objectReferenceValue;
            Object.DestroyImmediate(spot.gameObject);
            items.arraySize--;
            spots.arraySize--;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        Object.DestroyImmediate(rack.transform.Find("Slot7").gameObject);
        Object.DestroyImmediate(rack.transform.Find("Slot8").gameObject);
        // Back to the length that reaches the brooms.
        foreach (Transform t in rack.transform)
        {
            if (t.name != "Rail") continue;

            t.localScale = new Vector3(2.1f, t.localScale.y, t.localScale.z);
            t.localPosition -= new Vector3(0.35f, 0f, 0f);
        }

        EditorSceneManager.MarkSceneDirty(rack.scene);
        EditorSceneManager.SaveScene(rack.scene);
        return "rack items " + items.arraySize + " spots " + spots.arraySize + "\n";
    }

    static string Catalog()
    {
        var flakes = AssetDatabase.LoadAssetAtPath<EquipmentSO>(FlakesPath);
        var catalog = new SerializedObject(AssetDatabase.LoadAssetAtPath<EquipmentCatalogSO>(
            "Assets/CatQuarium/Content/Player/Equipment/Config/EquipmentCatalog.asset"));
        var items = catalog.FindProperty("items");
        if (items.arraySize > 0 && items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue == flakes)
        {
            items.arraySize--;
            catalog.ApplyModifiedPropertiesWithoutUndo();
        }

        return "catalog items " + items.arraySize + "\n";
    }
}
