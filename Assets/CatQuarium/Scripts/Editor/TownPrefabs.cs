using System.Collections.Generic;
using System.Linq;
using CatQuarium.Shop.Deliveries;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace CatQuarium.Editor
{
/// <summary>
/// Turns the town's shops and houses into prefabs, so a building is edited in one place. The Fish Shop stays a scene
/// object. Run from Cat-Quarium > Convert Buildings To Prefabs; safe to repeat (a building that is already a prefab
/// instance is left alone). Each prefab holds the building's meshes, its door's delivery stop, and for a shop its interior.
/// </summary>
public static class TownPrefabs
{
    const string Dir = "Assets/CatQuarium/Content/Environment/World/Buildings";
    static readonly string[] Shops = { "Hardware", "Cafe", "Books", "Florist", "Toys", "Pawn Shop" };
    const float StopOut = 2.5f;

    [MenuItem("Cat-Quarium/Convert Buildings To Prefabs")]
    static void ConvertMenu() { Debug.Log(Convert()); }

    public static string Convert()
    {
        if (!AssetDatabase.IsValidFolder(Dir))
            AssetDatabase.CreateFolder("Assets/CatQuarium/Content/Environment/World", "Buildings");
        var town = GameObject.Find("/Town").transform;
        var log = new List<string>();

        foreach (string shop in Shops)
        {
            var b = town.Find(shop);
            if (b == null || PrefabUtility.IsPartOfAnyPrefab(b.gameObject)) continue;
            MoveStopInto(b, shop);
            Save(b, shop);
            log.Add(shop + ": prefab");
        }

        // Houses sharing a shape and position of the kit are one prefab, with their own colours kept on each instance.
        var houses = town.Cast<Transform>().Where(c => c.name == "House" && c.Find("Walls") && !PrefabUtility.IsPartOfAnyPrefab(c.gameObject)).ToList();
        var groups = houses.GroupBy(Signature).ToList();
        int number = 1;
        foreach (var g in groups)
        {
            var members = g.ToList();
            var first = members[0];
            AddHouseStop(first);
            string name = $"House_{g.Key}";
            var prefab = Save(first, name);
            foreach (var other in members.Skip(1))
            {
                if (!SameMesh(first, other))
                {
                    log.Add($"{name}: a house at {other.position} has a different mesh, left as is");
                    continue;
                }

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, town);
                inst.transform.SetSiblingIndex(other.GetSiblingIndex());
                inst.transform.SetPositionAndRotation(other.position, other.rotation);
                CopyMaterials(other, inst.transform);
                Object.DestroyImmediate(other.gameObject);
            }
            log.Add($"{name}: {members.Count} houses");
        }

        // Number them in the order they sit under Town.
        foreach (Transform c in town)
        {
            if (!PrefabUtility.IsPartOfAnyPrefab(c.gameObject)) continue;
            var asset = PrefabUtility.GetCorrespondingObjectFromSource(c.gameObject);
            if (asset != null && asset.name.StartsWith("House_")) c.name = "House " + number++;
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        return string.Join("\n", log);
    }

    static string Signature(Transform b)
    {
        var w = b.Find("Walls");
        var p = w.localPosition;
        return $"{w.localScale.x:0}x{w.localScale.z:0}x{w.localScale.y:0}_{Mathf.RoundToInt(p.x * 100)}_{Mathf.RoundToInt(p.z * 100)}";
    }

    static bool SameMesh(Transform a, Transform b)
    {
        var ma = a.Find("Kit").GetComponent<MeshFilter>().sharedMesh;
        var mb = b.Find("Kit").GetComponent<MeshFilter>().sharedMesh;
        return ma.vertexCount == mb.vertexCount && (ma.bounds.size - mb.bounds.size).sqrMagnitude < 0.0001f;
    }

    static GameObject Save(Transform b, string name)
    {
        string oldName = b.name;
        string path = $"{Dir}/{name}.prefab";
        var asset = PrefabUtility.SaveAsPrefabAssetAndConnect(b.gameObject, path, InteractionMode.AutomatedAction);
        return asset;
    }

    // Copies per-house colours (wall, awning, roof) onto a fresh instance of the shared prefab.
    static void CopyMaterials(Transform from, Transform to)
    {
        foreach (var r in from.GetComponentsInChildren<Renderer>(true))
        {
            string path = RelativePath(from, r.transform);
            var target = path.Length == 0 ? to : to.Find(path);
            var tr = target != null ? target.GetComponent<Renderer>() : null;
            if (tr == null) continue;
            if (!tr.sharedMaterials.SequenceEqual(r.sharedMaterials))
            {
                tr.sharedMaterials = r.sharedMaterials;
                EditorUtility.SetDirty(tr);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tr);
            }
        }
    }

    static string RelativePath(Transform root, Transform t)
    {
        var parts = new List<string>();
        for (var c = t; c != root; c = c.parent) parts.Add(c.name);
        parts.Reverse();
        return string.Join("/", parts);
    }

    // A shop's stop was placed in the scene; it moves into the building, keeping its place.
    static void MoveStopInto(Transform b, string shop)
    {
        var stop = Object.FindObjectsByType<DeliveryStop>().FirstOrDefault(s => s.StopName == shop);
        if (stop == null) return;
        var root = stop.transform.parent;
        stop.transform.SetParent(b, true);
        stop.transform.name = "DoorStop";
        if (root != null && root.name == "DeliveryStops" && root.childCount == 0) Object.DestroyImmediate(root.gameObject);
    }

    // A house's door is the Wood faces of its kit; the stop goes a little out from it.
    static void AddHouseStop(Transform b)
    {
        if (b.Find("DoorStop")) return;
        var kit = b.Find("Kit");
        var pb = kit.GetComponent<ProBuilderMesh>();
        var mats = kit.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m.name).ToArray();
        var pos = pb.positions;
        Bounds door = new Bounds(); bool any = false;
        foreach (var f in pb.faces)
        {
            if (mats[Mathf.Min(f.submeshIndex, mats.Length - 1)] != "Wood") continue;
            foreach (int i in f.distinctIndexes)
            {
                if (!any) { door = new Bounds(pos[i], Vector3.zero); any = true; }
                else door.Encapsulate(pos[i]);
            }
        }
        if (!any) { Debug.LogWarning(b.name + ": no door found for a delivery stop"); return; }

        var go = new GameObject("DoorStop");
        go.transform.SetParent(b, false);
        go.transform.localPosition = new Vector3(door.center.x, 0f, door.max.z + StopOut);
        go.AddComponent<DeliveryStop>();
    }
}
}
