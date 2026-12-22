using UnityEngine;
using UnityEditor;
using CatQuarium.Shop.Upgrades;

/// Puts the personal upgrades on display in the pawn shop prefab. Safe to repeat: it replaces what it made.
public static class BuildPawnDisplays
{
    const string Shop = "Assets/CatQuarium/Content/Environment/World/Buildings/PFB_Pawn Shop.prefab";
    const string Materials = "Assets/CatQuarium/Content/Environment/World/Materials/";
    const float Top = 0.8f;

    static Material Mat(string name)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(Materials + name + ".mat");
        if (m == null) throw new System.Exception("No material " + name);
        return m;
    }

    static Transform Part(Transform parent, PrimitiveType type, Material mat, Vector3 at, Vector3 size, Vector3 turn = default)
    {
        var g = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.name = type.ToString();
        g.transform.SetParent(parent, false);
        g.transform.localPosition = at;
        g.transform.localEulerAngles = turn;
        g.transform.localScale = size;
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return g.transform;
    }

    // Only what can be seen, so that nothing networked or rideable comes along.
    static void CopyVisuals(Transform from, Transform to)
    {
        var filter = from.GetComponent<MeshFilter>();
        var renderer = from.GetComponent<MeshRenderer>();
        if (filter != null && renderer != null)
        {
            to.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            to.gameObject.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
        }

        foreach (Transform child in from)
        {
            if (!child.gameObject.activeSelf || child.name == "Driver" || child.name == "Passenger") continue;
            if (child.GetComponentInChildren<MeshRenderer>() == null) continue;
            var copy = new GameObject(child.name).transform;
            copy.SetParent(to, false);
            copy.localPosition = child.localPosition;
            copy.localRotation = child.localRotation;
            copy.localScale = child.localScale;
            CopyVisuals(child, copy);
        }
    }

    static Transform Display(Transform parent, string name, UpgradeKind kind, Vector3 at, float turn, Vector3 centre, Vector3 size)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = at;
        g.transform.localEulerAngles = new Vector3(0, turn, 0);
        var box = g.AddComponent<BoxCollider>();
        box.center = centre;
        box.size = size;
        var display = g.AddComponent<UpgradeDisplay>();
        var so = new SerializedObject(display);
        so.FindProperty("catalog").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<UpgradeCatalogSO>("Assets/CatQuarium/Content/Shop/Upgrades/Config/Upgrades.asset");
        so.FindProperty("kind").intValue = (int)kind;
        so.ApplyModifiedPropertiesWithoutUndo();
        return g.transform;
    }

    public static string Run()
    {
        var shop = PrefabUtility.LoadPrefabContents(Shop);
        try
        {
            var interior = shop.transform.Find("Interior");
            var old = interior.Find("Displays");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            // Use shop coordinates so the table and bicycle flank the aisle independently of Nick.
            var root = new GameObject("Displays").transform;
            root.SetParent(interior, false);
            root.position = shop.transform.TransformPoint(new Vector3(0.54f, 0.11f, -4f));
            root.rotation = shop.transform.rotation;

            Material wood = Mat("Wood"), metal = Mat("StreetMetal"), red = Mat("AwningRed"), trim = Mat("Trim"), blue = Mat("AwningBlue");

            var table = new GameObject("Table").transform;
            table.SetParent(root, false);
            table.localPosition = new Vector3(2.4f, 0, 0);
            var solid = table.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0, Top / 2, 0);
            solid.size = new Vector3(2.6f, Top, 0.8f);
            Part(table, PrimitiveType.Cube, wood, new Vector3(0, Top - 0.04f, 0), new Vector3(2.6f, 0.08f, 0.8f));
            Part(table, PrimitiveType.Cube, blue, new Vector3(0, Top + 0.003f, 0), new Vector3(2.4f, 0.01f, 0.6f));
            foreach (float x in new[] { -1.2f, 1.2f })
                foreach (float z in new[] { -0.3f, 0.3f })
                    Part(table, PrimitiveType.Cube, wood, new Vector3(x, (Top - 0.08f) / 2, z), new Vector3(0.1f, Top - 0.08f, 0.1f));

            var bucket = Display(root, "Bucket", UpgradeKind.Bucket, new Vector3(3.35f, Top, 0), 0,
                new Vector3(0, 0.2f, 0), new Vector3(0.42f, 0.4f, 0.42f));
            Part(bucket, PrimitiveType.Cylinder, red, new Vector3(0, 0.15f, 0), new Vector3(0.32f, 0.14f, 0.32f));
            Part(bucket, PrimitiveType.Cylinder, metal, new Vector3(0, 0.29f, 0), new Vector3(0.36f, 0.015f, 0.36f));
            Part(bucket, PrimitiveType.Cylinder, blue, new Vector3(0, 0.3f, 0), new Vector3(0.3f, 0.01f, 0.3f));
            const int Links = 8;
            for (int i = 0; i < Links; i++)
            {
                float a = Mathf.PI * (i + 0.5f) / Links;
                Part(bucket, PrimitiveType.Cube, metal, new Vector3(Mathf.Cos(a) * 0.17f, 0.3f + Mathf.Sin(a) * 0.17f, 0),
                    new Vector3(0.015f, 0.07f, 0.015f), new Vector3(0, 0, a * Mathf.Rad2Deg));
            }

            var rod = Display(root, "Fishing Rod", UpgradeKind.FishingRod, new Vector3(2.4f, Top, 0), 0,
                new Vector3(0, 0.09f, 0), new Vector3(1.15f, 0.2f, 0.4f));
            CopyVisuals(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CatQuarium/Content/Aquatics/Fishing/Prefabs/FishingRodPickup.prefab").transform, rod);

            var shoes = Display(root, "Running Shoes", UpgradeKind.MovementSpeed, new Vector3(1.45f, Top, 0), 20,
                new Vector3(0, 0.1f, 0), new Vector3(0.42f, 0.22f, 0.42f));
            foreach (float x in new[] { -0.09f, 0.09f })
            {
                Part(shoes, PrimitiveType.Cube, trim, new Vector3(x, 0.025f, 0), new Vector3(0.12f, 0.03f, 0.32f));
                Part(shoes, PrimitiveType.Sphere, red, new Vector3(x, 0.06f, 0.07f), new Vector3(0.12f, 0.1f, 0.2f));
                Part(shoes, PrimitiveType.Capsule, red, new Vector3(x, 0.09f, -0.07f), new Vector3(0.12f, 0.08f, 0.16f));
                Part(shoes, PrimitiveType.Cube, trim, new Vector3(x, 0.1f, 0.045f), new Vector3(0.07f, 0.015f, 0.1f), new Vector3(30, 0, 0));
            }

            var bike = Display(root, "Bicycle", UpgradeKind.BikeSpeed, new Vector3(-3.68f, 0, 0), 0,
                new Vector3(0, 0.52f, 0), new Vector3(0.5f, 1.04f, 1.8f));
            CopyVisuals(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CatQuarium/Content/Environment/Vehicles/Prefabs/Bicycle.prefab").transform, bike);

            PrefabUtility.SaveAsPrefabAsset(shop, Shop);
            return "displays: " + root.GetComponentsInChildren<UpgradeDisplay>().Length;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(shop);
        }
    }
}
