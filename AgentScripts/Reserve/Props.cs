using System.Collections.Generic;
using CatQuarium.Core.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Builds the reserve's non-foliage props under a scene root named "Reserve": the signpost at the gate fork and the
/// footbridge at the ford. Safe to re-run (rebuilds the root). Entry: ReserveProps.Build
public static class ReserveProps
{
    private const string RootName = "Reserve";

    public static string Build()
    {
        var old = GameObject.Find(RootName);
        if (old != null)
        {
            Object.DestroyImmediate(old);
        }

        var gate = GameObject.Find("Town/ReserveGate");
        if (gate == null)
        {
            return "ReserveGate not found";
        }

        Material wood = gate.transform.Find("Beam").GetComponent<MeshRenderer>().sharedMaterial;
        var root = new GameObject(RootName);
        Terrain terrain = Terrain.activeTerrain;

        BuildSignpost(root.transform, gate.transform, wood, terrain);
        string bridge = BuildBridge(root.transform, wood, terrain);

        EditorSceneManager.MarkSceneDirty(root.scene);
        return "props built; " + bridge;
    }

    private static float Ground(Terrain t, float x, float z)
    {
        return t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
    }

    private static GameObject Cube(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!collider)
        {
            Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        }

        return go;
    }

    // a post at the fork where the pass, river and coast trails split, with a board for each trail
    private static void BuildSignpost(Transform root, Transform gate, Material wood, Terrain terrain)
    {
        const float x = 393.2f, z = 233.0f;
        float y = Ground(terrain, x, z);
        var post = new GameObject("Signpost_Fork");
        post.transform.SetParent(root, false);
        post.transform.position = new Vector3(x, y, z);
        Cube("Post", post.transform, new Vector3(0f, 1.7f, 0f), new Vector3(0.22f, 3.4f, 0.22f), wood, true);
        Cube("Cap", post.transform, new Vector3(0f, 3.45f, 0f), new Vector3(0.34f, 0.1f, 0.34f), wood, false);

        // the gate sign: board and label pairs for both faces, copied so the boards match it
        var template = new List<GameObject>();
        for (int i = 0; i < gate.childCount; i++)
        {
            Transform c = gate.GetChild(i);
            if (c.name == "SignBoard" || c.name == "Sign")
            {
                template.Add(c.gameObject);
            }
        }

        // text, height, board direction (+1 toward north, -1 toward south), yaw offset
        var boards = new[]
        {
            ("Mountain Pass", 2.9f, 1f, -10f),
            ("River Trail", 2.35f, -1f, 8f),
            ("Beach", 1.8f, -1f, -12f),
        };

        foreach (var (text, h, dir, yawOffset) in boards)
        {
            var group = new GameObject("Board_" + text.Replace(' ', '_'));
            group.transform.SetParent(post.transform, false);
            group.transform.localPosition = new Vector3(0f, h, 0f);
            group.transform.localRotation = Quaternion.Euler(0f, (dir > 0f ? -90f : 90f) + yawOffset, 0f);
            group.transform.localScale = Vector3.one * 0.5f;
            foreach (GameObject src in template)
            {
                GameObject copy = Object.Instantiate(src, group.transform, false);
                copy.name = src.name;
                Vector3 p = src.transform.localPosition;
                copy.transform.localPosition = new Vector3(2.7f, 0f, p.z);
                copy.transform.localRotation = src.transform.localRotation;
                copy.transform.localScale = src.transform.localScale;
                DocumentLabel label = copy.GetComponent<DocumentLabel>();
                if (label != null)
                {
                    var so = new SerializedObject(label);
                    so.FindProperty("text").stringValue = text;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }
    }

    // a plank footbridge over the ford; the deck is a straight, gently sloping box that meets the banks flush
    private static string BuildBridge(Transform root, Material wood, Terrain terrain)
    {
        const float z = 143.0f, xa = 189.0f, xb = 212.0f;
        float ya = Ground(terrain, xa, z) + 0.03f, yb = Ground(terrain, xb, z) + 0.03f;
        float len = Mathf.Sqrt((xb - xa) * (xb - xa) + (yb - ya) * (yb - ya));
        float angle = Mathf.Atan2(yb - ya, xb - xa) * Mathf.Rad2Deg;
        const float width = 2.2f;

        var bridge = new GameObject("Footbridge");
        bridge.transform.SetParent(root, false);
        var deck = new GameObject("Deck");
        deck.transform.SetParent(bridge.transform, false);
        deck.transform.position = new Vector3((xa + xb) * 0.5f, (ya + yb) * 0.5f, z);
        deck.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        var box = deck.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, -0.1f, 0f);
        box.size = new Vector3(len, 0.2f, width);

        float pitch = 0.5f;
        int count = Mathf.FloorToInt(len / pitch);
        for (int i = 0; i < count; i++)
        {
            float lx = -len * 0.5f + (i + 0.5f) * pitch;
            Cube("Plank", deck.transform, new Vector3(lx, -0.04f, 0f), new Vector3(pitch * 0.88f, 0.08f, width), wood, false);
        }

        foreach (float sz in new[] { -0.85f, 0.85f })
        {
            Cube("Stringer", deck.transform, new Vector3(0f, -0.2f, sz), new Vector3(len, 0.2f, 0.18f), wood, false);
            Cube("Rail_Top", deck.transform, new Vector3(0f, 1.0f, sz * 1.25f), new Vector3(len, 0.09f, 0.09f), wood, false);
            Cube("Rail_Mid", deck.transform, new Vector3(0f, 0.55f, sz * 1.25f), new Vector3(len, 0.07f, 0.07f), wood, false);
            for (float lx = -len * 0.5f + 0.4f; lx < len * 0.5f; lx += 3f)
            {
                Cube("Rail_Post", deck.transform, new Vector3(lx, 0.5f, sz * 1.25f), new Vector3(0.14f, 1.1f, 0.14f), wood, false);
            }
        }

        // piers from the riverbed up to the deck
        foreach (float px in new[] { 194.5f, 200.5f, 206.5f })
        {
            foreach (float sz in new[] { -0.85f, 0.85f })
            {
                float g = Ground(terrain, px, z + sz);
                float deckY = ya + (yb - ya) * (px - xa) / (xb - xa) - 0.3f;
                var pier = Cube("Pier", bridge.transform, new Vector3(px, (g + deckY) * 0.5f - 0.1f, z + sz), new Vector3(0.28f, deckY - g + 0.2f, 0.28f), wood, false);
                pier.transform.rotation = Quaternion.identity;
            }
        }

        return "bridge len " + len.ToString("F1") + " m, ends y " + ya.ToString("F2") + " / " + yb.ToString("F2");
    }
}
