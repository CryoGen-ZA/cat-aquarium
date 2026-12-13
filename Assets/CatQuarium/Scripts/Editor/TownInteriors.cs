using System.Collections.Generic;
using System.Linq;
using CatQuarium.Environment.Npc;
using CatQuarium.Environment.Vehicles;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.ProBuilder;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;

namespace CatQuarium.Editor
{
/// Hollows the town's shop blocks into rooms a player can walk into, and dresses them, with one shopkeeper each.
/// Run from Cat-Quarium > Build Shop Interiors. Safe to repeat: a building that already has an Interior is skipped.
public static partial class TownBuilder
{
    const float DoorHalf = 0.65f, DoorHeight = 2.2f, ShellThickness = 0.5f, CeilingY = 4.5f;
    const string NpcDir = "Assets/CatQuarium/Content/Environment/Npc/Config/Shops/";

    struct Theme
    {
        public string building, npc, role;
        public string floor, accent, goods1, goods2;
        public bool tables;
        public string[] lines;
    }

    static readonly Theme[] Themes =
    {
        new Theme { building = "Hardware", npc = "Gruff Gus", role = "Hardware cat", floor = "Stone", accent = "Roof", goods1 = "AwningGreen", goods2 = "Trim",
            lines = new[] { "Nails, hinges, buckets. Nothing here swims, mind you.", "A sturdy bucket keeps fish fresh. Or so they tell me.", "Fixing a tank? Come back when it is fixed, I will sell you the sealant." } },
        new Theme { building = "Cafe", npc = "Latte Lou", role = "Barista cat", floor = "Wood", accent = "Counter", goods1 = "AwningRed", goods2 = "Trim", tables = true,
            lines = new[] { "One milk, no fish. House rule.", "The tuna toastie is on the board. The board is empty. It always is.", "Tired? A good fisher runs on warm milk." } },
        new Theme { building = "Books", npc = "Page", role = "Bookseller", floor = "Wood", accent = "Counter", goods1 = "AwningBlue", goods2 = "AwningRed",
            lines = new[] { "Shh. Well, quietly. Welcome to the bookshop.", "Fifty guides to fishing. Forty-nine are wrong.", "Rare fish like calm water, the old books say." } },
        new Theme { building = "Florist", npc = "Petal", role = "Florist cat", floor = "Stone", accent = "Counter", goods1 = "Leaves", goods2 = "AwningRed",
            lines = new[] { "Fresh cut this morning. The cacti too, somehow.", "A plant in the shop brings customers in, you know.", "Mind the ferns. They bite." } },
        new Theme { building = "Toys", npc = "Bobbin", role = "Toymaker", floor = "Wood", accent = "Counter", goods1 = "AwningRed", goods2 = "AwningBlue",
            lines = new[] { "Wind it up and it swims! Mostly in circles.", "Every kitten asks for a fish that squeaks.", "Look all you like. Pounce on nothing." } },
        new Theme { building = "Pawn Shop", npc = "Slick Nick", role = "Pawnbroker", floor = "Stone", accent = "Roof", goods1 = "Trim", goods2 = "AwningBlue",
            lines = new[] { "Everything here has a story. Most of them are lies.", "I buy, I sell. I do not buy fish. Too smelly.", "Ever lose a rod? Somebody always sells it back to me." } },
    };

    [MenuItem("Cat-Quarium/Build Shop Interiors")]
    static void BuildInteriorsMenu() { Debug.Log(Interiors()); }

    public static string Interiors()
    {
        var log = new List<string>();
        foreach (var t in Themes) log.Add(Interior(t));
        return string.Join("\n", log);
    }

    static string Interior(Theme th)
    {
        var b = GameObject.Find("/Town/" + th.building)?.transform;
        if (b == null) return th.building + ": not found";
        if (b.Find("Interior")) return th.building + ": already has an interior";

        var walls = b.Find("Walls");
        float mx = walls.localPosition.x, w = walls.localScale.x, h = walls.localScale.y, d = walls.localScale.z;
        float front = d / 2, back = -d / 2;

        OpenShell(b, mx, w, h, d);
        walls.GetComponent<Collider>().enabled = false;

        var room = new GameObject("Interior").transform;
        room.SetParent(b, false);
        room.localPosition = new Vector3(mx, 0, 0);
        room.localRotation = Quaternion.identity;
        float inX = w / 2 - 0.2f, inFront = front - ShellThickness, inBack = back + ShellThickness;
        Material floor = Mat(th.floor), accent = Mat(th.accent), g1 = Mat(th.goods1), g2 = Mat(th.goods2), wood = Mat("Wood");
        Material wall = b.Find("Kit").GetComponent<MeshRenderer>().sharedMaterials[0], trim = Mat("Trim");

        var k = new Kit();
        // Shell: floor, ceiling, inner side walls (the outer faces of the old core only show from outside).
        k.Box(floor, new Vector3(mx, 0.02f, 0), new Vector3(w - 0.02f, 0.04f, d - 0.02f));
        k.Box(trim, new Vector3(mx, CeilingY + 0.05f, 0), new Vector3(w - 0.02f, 0.1f, d - 0.02f));
        foreach (float s in new[] { -1f, 1f })
        {
            k.Box(wall, new Vector3(mx + s * (w / 2 - 0.03f), CeilingY / 2, 0), new Vector3(0.06f, CeilingY, d - 0.02f));
            k.Box(trim, new Vector3(mx + s * (w / 2 - 0.08f), 0.1f, 0), new Vector3(0.04f, 0.2f, d - 1f));
        }
        // The shell panels at the front and back only reach the old core; their rooms faces are already there.

        var colliders = new List<(Vector3 c, Vector3 s)>();
        void Solid(Material m, Vector3 c, Vector3 s)
        {
            k.Box(m, new Vector3(c.x, c.y, c.z), s);
            colliders.Add((new Vector3(c.x - mx, c.y, c.z), s));
        }

        // Counter near the back with the shopkeeper behind it.
        float counterW = Mathf.Min(3.2f, w - 2.8f);
        float counterZ = inBack + 2.4f;
        Solid(accent, new Vector3(mx, 0.5f, counterZ), new Vector3(counterW, 1.0f, 0.7f));
        k.Box(wood, new Vector3(mx, 1.03f, counterZ), new Vector3(counterW + 0.1f, 0.06f, 0.8f));
        k.Box(g1, new Vector3(mx - counterW / 4, 1.2f, counterZ), new Vector3(0.3f, 0.3f, 0.3f));
        k.Box(g2, new Vector3(mx + counterW / 4, 1.15f, counterZ + 0.1f), new Vector3(0.4f, 0.2f, 0.25f));

        // Shelf units down both side walls, leaving the middle and the doorway clear.
        int units = Mathf.Max(2, Mathf.FloorToInt((d - 5f) / 2.4f));
        for (int i = 0; i < units; i++)
        {
            float z = inFront - 1.6f - i * 2.4f;
            if (z < counterZ + 1.4f) break;
            foreach (float s in new[] { -1f, 1f })
            {
                float x = mx + s * (w / 2 - 0.55f);
                Solid(wood, new Vector3(x, 1.0f, z), new Vector3(0.6f, 2.0f, 2.0f));
                for (int row = 0; row < 3; row++)
                {
                    float y = 0.35f + row * 0.6f;
                    k.Box(trim, new Vector3(x - s * 0.02f, y - 0.28f, z), new Vector3(0.62f, 0.04f, 2.04f));
                    for (int n = 0; n < 4; n++)
                    {
                        var gm = (row + n + i) % 2 == 0 ? g1 : g2;
                        float zz = z - 0.75f + n * 0.5f;
                        k.Box(gm, new Vector3(x - s * 0.08f, y, zz), new Vector3(0.3f, 0.3f - 0.05f * ((n + row) % 3), 0.36f));
                    }
                }
            }
        }

        if (th.tables)
        {
            // To either side of the way in, so the doorway stays clear to the counter.
            foreach (var (z, side) in new[] { (inFront - 2.4f, -1f), (inFront - 4.4f, 1f) })
            {
                float x = mx + side * Mathf.Min(1.6f, w / 2 - 1.8f);
                Solid(wood, new Vector3(x, 0.55f, z), new Vector3(1.0f, 0.1f, 1.0f));
                k.Box(trim, new Vector3(x, 0.27f, z), new Vector3(0.1f, 0.55f, 0.1f));
                k.Box(g1, new Vector3(x - 0.9f, 0.25f, z), new Vector3(0.4f, 0.5f, 0.4f));
                k.Box(g1, new Vector3(x + 0.9f, 0.25f, z), new Vector3(0.4f, 0.5f, 0.4f));
            }
        }
        // A rug in the middle.
        k.Box(g2, new Vector3(mx, 0.045f, (counterZ + inFront) / 2), new Vector3(Mathf.Min(2.4f, w - 2.4f), 0.01f, 2.0f));
        Emit(b, k, "InteriorKit");

        // Colliders: floor, the solid pieces, and the hollowed shell (walls round a doorway).
        var colRoot = new GameObject("InteriorColliders").transform;
        colRoot.SetParent(room, false);
        void Col(string n, Vector3 c, Vector3 s)
        {
            var g = new GameObject(n); g.transform.SetParent(colRoot, false);
            g.transform.localPosition = c; g.AddComponent<BoxCollider>().size = s;
        }
        Col("Floor", new Vector3(0, 0.02f, 0), new Vector3(w, 0.04f, d));
        Col("BackWall", new Vector3(0, h / 2, back + ShellThickness / 2), new Vector3(w, h, ShellThickness));
        foreach (float s in new[] { -1f, 1f })
            Col("SideWall", new Vector3(s * (w / 2 - 0.2f), h / 2, 0), new Vector3(0.4f, h, d));
        float seg = w / 2 - DoorHalf;
        foreach (float s in new[] { -1f, 1f })
            Col("FrontWall", new Vector3(s * (DoorHalf + seg / 2), h / 2, front - ShellThickness / 2), new Vector3(seg, h, ShellThickness));
        Col("Lintel", new Vector3(0, (DoorHeight + h) / 2, front - ShellThickness / 2), new Vector3(DoorHalf * 2, h - DoorHeight, ShellThickness));
        Col("Roof", new Vector3(0, CeilingY + 0.05f, 0), new Vector3(w, 0.1f, d));
        int ci = 0;
        foreach (var (c, s) in colliders) Col("Furniture" + ci++, c, s);

        // Light, rooms the navigation mesh must not enter, and the no-riding zone.
        var lamp = new GameObject("Lamp"); lamp.transform.SetParent(room, false);
        lamp.transform.localPosition = new Vector3(0, 3.9f, 0);
        var l = lamp.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.93f, 0.8f); l.intensity = 6f; l.range = Mathf.Max(w, d) * 0.9f;
        l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Mixed;

        var nav = new GameObject("NoWalkArea"); nav.transform.SetParent(room, false);
        var vol = nav.AddComponent<NavMeshModifierVolume>();
        vol.size = new Vector3(w - 0.1f, CeilingY, d - 0.1f); vol.center = new Vector3(0, CeilingY / 2, 0); vol.area = 1;

        var zone = new GameObject("NoRidingZone"); zone.transform.SetParent(room, false);
        zone.transform.localPosition = new Vector3(0, 0, 0.75f);
        var nz = zone.AddComponent<NoRidingZone>();
        var nzo = new SerializedObject(nz);
        nzo.FindProperty("size").vector2Value = new Vector2(w, d + 1.5f);
        nzo.ApplyModifiedPropertiesWithoutUndo();

        MakeNpc(th, room, new Vector3(0, 0, counterZ - 1.0f));
        return $"{th.building}: interior {w}x{d}, {k.pieces.Count} pieces";
    }

    // Removes what filled the old solid block: the core's front and back faces and the plugs in the openings.
    static void OpenShell(Transform b, float mx, float w, float h, float d)
    {
        var kit = b.Find("Kit");
        var pb = kit.GetComponent<ProBuilderMesh>();
        var mats = kit.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m.name).ToArray();
        var pos = pb.positions;
        float coreZ = d / 2 - ShellThickness;
        var doomed = new List<Face>();
        foreach (var f in pb.faces)
        {
            string m = mats[Mathf.Min(f.submeshIndex, mats.Length - 1)];
            var vs = f.distinctIndexes.Select(i => pos[i]).ToArray();
            var bb = new Bounds(vs[0], Vector3.zero); foreach (var v in vs) bb.Encapsulate(v);
            var nrm = Math.Normal(pb, f);
            float absZ = Mathf.Abs(bb.center.z);
            bool flatZ = bb.size.z < 0.001f;

            // The core's full-width faces at the inner edge of the front and back panels, and its underside.
            if (m.StartsWith("Wall") && flatZ && Mathf.Abs(absZ - coreZ) < 0.01f && bb.size.x > w - 0.1f && bb.size.y > h - 0.1f) { doomed.Add(f); continue; }
            if (m.StartsWith("Wall") && bb.size.y < 0.001f && bb.center.y < 0.01f && bb.size.x > w - 0.1f) { doomed.Add(f); continue; }
            // Dark backing plugs on the ground floor of the panels.
            if (m == "Tyre" && absZ > d / 2 - 0.62f && absZ < d / 2 && bb.max.y < CeilingY + 0.1f) { doomed.Add(f); continue; }
            // The door leaf, its glass and its handle.
            bool inLeaf = bb.center.z > d / 2 - 0.33f && bb.center.z < d / 2 - 0.1f
                && Mathf.Abs(bb.center.x - mx) < 0.58f && bb.center.y > 0.08f && bb.center.y < DoorHeight;
            if (inLeaf && (m == "Wood" || m == "Glass" || m == "Trim")) { doomed.Add(f); }
        }
        pb.DeleteFaces(doomed);
        pb.ToMesh(); pb.Refresh();
        EditorMeshUtility.Optimize(pb, true);
    }

    static void MakeNpc(Theme th, Transform room, Vector3 localPos)
    {
        Directory.CreateAssetFolder();
        var cfg = AssetDatabase.LoadAssetAtPath<ShopNpcSO>(NpcDir + th.building + ".asset");
        if (cfg == null) { cfg = ScriptableObject.CreateInstance<ShopNpcSO>(); AssetDatabase.CreateAsset(cfg, NpcDir + th.building + ".asset"); }
        var so = new SerializedObject(cfg);
        so.FindProperty("npcName").stringValue = th.npc;
        so.FindProperty("role").stringValue = th.role;
        var arr = so.FindProperty("lines"); arr.arraySize = th.lines.Length;
        for (int i = 0; i < th.lines.Length; i++) arr.GetArrayElementAtIndex(i).stringValue = th.lines[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        var townNpc = Object.FindAnyObjectByType<TownNpc>();
        var go = new GameObject(th.npc);
        go.transform.SetParent(room, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        var body = Object.Instantiate(townNpc.transform.Find("Body").gameObject, go.transform);
        body.name = "Body"; body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
        foreach (var c in body.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        var cap = go.AddComponent<CapsuleCollider>(); cap.center = new Vector3(0, 0.8f, 0); cap.radius = 0.35f; cap.height = 1.7f;
        var npc = go.AddComponent<ShopNpc>();
        var nso = new SerializedObject(npc); nso.FindProperty("config").objectReferenceValue = cfg; nso.ApplyModifiedPropertiesWithoutUndo();

        // A fur colour of their own, so they can be told apart.
        string matPath = "Assets/CatQuarium/Content/Environment/Npc/Materials/Fur_" + th.building.Replace(" ", "") + ".mat";
        var fur = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (fur == null)
        {
            var template = body.transform.Find("Torso").GetComponent<Renderer>().sharedMaterial;
            fur = new Material(template) { name = System.IO.Path.GetFileNameWithoutExtension(matPath) };
            var col = Color.HSVToRGB(Mathf.Abs(th.building.GetHashCode() % 100) / 100f, 0.35f, 0.85f);
            if (fur.HasProperty("_BaseColor")) fur.SetColor("_BaseColor", col);
            if (fur.HasProperty("_Color")) fur.SetColor("_Color", col);
            AssetDatabase.CreateAsset(fur, matPath);
        }
        foreach (var r in body.GetComponentsInChildren<Renderer>())
            if (r.sharedMaterial.name == "NpcFur") r.sharedMaterial = fur;
    }

    static class Directory
    {
        public static void CreateAssetFolder()
        {
            string p = "Assets/CatQuarium/Content/Environment/Npc/Config/Shops";
            if (!AssetDatabase.IsValidFolder(p)) AssetDatabase.CreateFolder("Assets/CatQuarium/Content/Environment/Npc/Config", "Shops");
        }
    }
}
}
