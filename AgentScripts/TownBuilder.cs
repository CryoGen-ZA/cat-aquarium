using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.ProBuilder;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;

public static class TownBuilder
{
    const string MatDir = "Assets/CatQuarium/Generated/";
    static Material Mat(string n) => AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat");

    struct Piece { public Material mat; public Vector3 c, s; public Quaternion r; }
    struct Opening { public float x0, x1, y0, y1; public bool door; public int side; }

    class Kit
    {
        public List<Piece> pieces = new List<Piece>();
        public void Box(Material m, Vector3 c, Vector3 s, Quaternion? r = null)
        {
            if (s.x <= 0.0001f || s.y <= 0.0001f || s.z <= 0.0001f) return;
            pieces.Add(new Piece { mat = m, c = c, s = s, r = r ?? Quaternion.identity });
        }
    }

    // Shop: flat-roofed shopfront with ground-floor door/windows, upper windows, awning, sign board.
    public static string Shop(string path)
    {
        var b = GameObject.Find(path)?.transform;
        if (b == null) return "not found: " + path;
        var walls = b.Find("Walls");
        float cx = walls.localPosition.x, w = walls.localScale.x, h = walls.localScale.y, d = walls.localScale.z;
        float xl = cx - w / 2, xr = cx + w / 2, t = 0.5f;
        Material wall = walls.GetComponent<MeshRenderer>() ? walls.GetComponent<MeshRenderer>().sharedMaterial : null;
        if (wall == null) wall = b.Find("Kit")?.GetComponent<MeshRenderer>()?.sharedMaterials[0];
        Material trim = Mat("Trim"), stone = Mat("Stone"), wood = Mat("Wood"), glass = Mat("Glass"), dark = Mat("Tyre"), roof = Mat("Roof");

        // Gather the old openings and awning.
        var ops = new List<Opening>();
        Transform awning = null, signBoard = null;
        foreach (Transform c in b)
        {
            if (c.name == "Kit") continue;
            bool isWin = c.name == "Window", isDoor = c.name == "Door";
            if (isWin || isDoor)
            {
                int side = Mathf.Abs(c.localEulerAngles.y - 180f) < 1f ? -1 : 1;
                ops.Add(new Opening { x0 = c.localPosition.x - c.localScale.x / 2, x1 = c.localPosition.x + c.localScale.x / 2,
                    y0 = c.localPosition.y - c.localScale.y / 2, y1 = c.localPosition.y + c.localScale.y / 2, door = isDoor, side = side });
            }
            else if (c.name == "Awning") awning = c;
            else if (c.name == "SignBoard") signBoard = c;
        }
        float? awnX = awning ? awning.localPosition.x : (float?)null;

        var k = new Kit();
        // Core (solid mass) between the front and rear shell panels.
        k.Box(wall, new Vector3(cx, h / 2, 0), new Vector3(w, h, d - 2 * t));

        foreach (int s in new[] { 1, -1 })
        {
            var so = ops.Where(o => o.side == s).ToList();
            float faceZ = s * d / 2;
            Vector3 P(float x, float y, float off) => new Vector3(x, y, faceZ + s * off);

            // Wall panels with holes.
            var xs = new SortedSet<float> { xl, xr };
            var ys = new SortedSet<float> { 0, h };
            foreach (var o in so) { xs.Add(o.x0); xs.Add(o.x1); ys.Add(o.y0); ys.Add(o.y1); }
            var xa = xs.ToList(); var ya = ys.ToList();
            for (int i = 0; i < xa.Count - 1; i++)
            {
                float runStart = -1;
                for (int j = 0; j < ya.Count; j++)
                {
                    bool solid = false;
                    if (j < ya.Count - 1)
                    {
                        float mx = (xa[i] + xa[i + 1]) / 2, my = (ya[j] + ya[j + 1]) / 2;
                        solid = !so.Any(o => mx > o.x0 && mx < o.x1 && my > o.y0 && my < o.y1);
                    }
                    if (solid && runStart < 0) runStart = ya[j];
                    if (!solid && runStart >= 0)
                    {
                        float top = ya[j];
                        k.Box(wall, P((xa[i] + xa[i + 1]) / 2, (runStart + top) / 2, -t / 2), new Vector3(xa[i + 1] - xa[i], top - runStart, t));
                        runStart = -1;
                    }
                }
            }

            // Plinth on the front/back, broken at doors.
            var segs = new List<(float a, float b)> { (xl - 0.06f, xr + 0.06f) };
            foreach (var o in so.Where(o => o.door))
            {
                var next = new List<(float a, float b)>();
                foreach (var sg in segs)
                {
                    if (o.x1 <= sg.a || o.x0 >= sg.b) { next.Add(sg); continue; }
                    if (o.x0 > sg.a) next.Add((sg.a, o.x0));
                    if (o.x1 < sg.b) next.Add((o.x1, sg.b));
                }
                segs = next;
            }
            foreach (var sg in segs) k.Box(stone, P((sg.a + sg.b) / 2, 0.25f, 0.03f - 0.0f), new Vector3(sg.b - sg.a, 0.5f, 0.12f));

            // Corner pilasters.
            foreach (float px in new[] { xl + 0.2f, xr - 0.2f })
                k.Box(trim, P(px, h / 2, 0.04f), new Vector3(0.4f, h, 0.08f));

            foreach (var o in so)
            {
                float ow = o.x1 - o.x0, oh = o.y1 - o.y0, mx = (o.x0 + o.x1) / 2, my = (o.y0 + o.y1) / 2;
                k.Box(dark, P(mx, my, -0.46f), new Vector3(ow, oh, 0.04f));
                const float fw = 0.1f;
                // Frame (jambs, head, and sill/threshold)
                k.Box(trim, P(o.x0 + fw / 2, my, -0.04f), new Vector3(fw, oh, 0.16f));
                k.Box(trim, P(o.x1 - fw / 2, my, -0.04f), new Vector3(fw, oh, 0.16f));
                k.Box(trim, P(mx, o.y1 - fw / 2, -0.04f), new Vector3(ow - 2 * fw, fw, 0.16f));
                if (!o.door)
                {
                    k.Box(trim, P(mx, o.y0 + fw / 2, -0.04f), new Vector3(ow - 2 * fw, fw, 0.16f));
                    k.Box(stone, P(mx, o.y0 - 0.035f, 0.08f), new Vector3(ow + 0.24f, 0.07f, 0.34f));
                    k.Box(stone, P(mx, o.y1 + 0.08f, 0.03f), new Vector3(ow + 0.24f, 0.16f, 0.12f));
                    k.Box(glass, P(mx, my, -0.25f), new Vector3(ow - 2 * fw, oh - 2 * fw, 0.03f));
                    k.Box(trim, P(mx, my, -0.22f), new Vector3(0.05f, oh - 2 * fw, 0.06f));
                    k.Box(trim, P(mx, o.y0 + oh * 0.72f, -0.22f), new Vector3(ow - 2 * fw, 0.05f, 0.06f));
                }
                else
                {
                    float lw = ow - 2 * fw, lh = oh - fw;
                    k.Box(wood, P(mx, lh / 2, -0.25f), new Vector3(lw, lh, 0.07f));
                    k.Box(glass, P(mx, lh * 0.66f, -0.21f), new Vector3(lw * 0.62f, lh * 0.42f, 0.02f));
                    k.Box(trim, P(mx, lh * 0.66f, -0.19f), new Vector3(lw * 0.62f + 0.08f, lh * 0.42f + 0.08f, 0.02f));
                    k.Box(trim, P(mx + lw * 0.36f, lh * 0.45f, -0.18f), new Vector3(0.05f, 0.18f, 0.06f));
                    k.Box(stone, P(mx, 0.05f, 0.3f), new Vector3(ow + 0.3f, 0.1f, 0.64f));
                }
            }
        }

        // Mid cornice above the shopfront (where the old Ledge was).
        float ledgeY = b.Find("Ledge") ? b.Find("Ledge").localPosition.y : 4.2f;
        k.Box(trim, new Vector3(cx, ledgeY, 0), new Vector3(w + 0.2f, 0.18f, d + 0.2f));
        k.Box(trim, new Vector3(cx, ledgeY - 0.14f, 0), new Vector3(w + 0.1f, 0.1f, d + 0.1f));

        // Roof: slab, crown cornice, parapet and coping.
        k.Box(roof, new Vector3(cx, h + 0.05f, 0), new Vector3(w, 0.1f, d));
        k.Box(trim, new Vector3(cx, h - 0.1f, 0), new Vector3(w + 0.24f, 0.2f, d + 0.24f));
        k.Box(trim, new Vector3(cx, h - 0.27f, 0), new Vector3(w + 0.12f, 0.14f, d + 0.12f));
        float pth = 0.5f, pt = 0.26f, py = h + 0.1f + pth / 2;
        k.Box(wall, new Vector3(cx, py, d / 2 - pt / 2 + 0.05f), new Vector3(w + 0.1f, pth, pt));
        k.Box(wall, new Vector3(cx, py, -d / 2 + pt / 2 - 0.05f), new Vector3(w + 0.1f, pth, pt));
        k.Box(wall, new Vector3(xl + pt / 2 - 0.05f, py, 0), new Vector3(pt, pth, d - 2 * pt + 0.1f));
        k.Box(wall, new Vector3(xr - pt / 2 + 0.05f, py, 0), new Vector3(pt, pth, d - 2 * pt + 0.1f));
        float cy = h + 0.1f + pth + 0.035f;
        k.Box(stone, new Vector3(cx, cy, d / 2 - pt / 2 + 0.05f), new Vector3(w + 0.26f, 0.07f, pt + 0.08f));
        k.Box(stone, new Vector3(cx, cy, -d / 2 + pt / 2 - 0.05f), new Vector3(w + 0.26f, 0.07f, pt + 0.08f));
        k.Box(stone, new Vector3(xl + pt / 2 - 0.05f, cy, 0), new Vector3(pt + 0.08f, 0.07f, d - 2 * pt + 0.1f));
        k.Box(stone, new Vector3(xr - pt / 2 + 0.05f, cy, 0), new Vector3(pt + 0.08f, 0.07f, d - 2 * pt + 0.1f));

        // Awning: sloped canopy, valance and brackets.
        if (awning)
        {
            var am = awning.GetComponent<MeshRenderer>() ? awning.GetComponent<MeshRenderer>().sharedMaterial : null;
            if (am == null) am = Mat("AwningRed");
            var ar = Quaternion.Euler(awning.localEulerAngles);
            var ap = awning.localPosition; var asz = awning.localScale;
            k.Box(am, ap, new Vector3(asz.x, 0.07f, asz.z), ar);
            k.Box(am, ap + ar * new Vector3(0, -0.07f, asz.z / 2), new Vector3(asz.x, 0.2f, 0.04f), ar);
            foreach (float sx in new[] { -1f, 1f })
            {
                k.Box(am, ap + ar * new Vector3(sx * (asz.x / 2 - 0.02f), -0.05f, 0), new Vector3(0.04f, 0.14f, asz.z), ar);
                k.Box(dark, ap + ar * new Vector3(sx * (asz.x / 2 - 0.3f), -0.12f, -0.1f), new Vector3(0.05f, 0.05f, asz.z - 0.1f), ar);
            }
        }
        // Frame around the sign board.
        if (signBoard)
        {
            var sp = signBoard.localPosition; var ss = signBoard.localScale;
            float f = 0.07f;
            k.Box(trim, sp + new Vector3(0, ss.y / 2 + f / 2, 0.01f), new Vector3(ss.x + 2 * f, f, ss.z + 0.04f));
            k.Box(trim, sp + new Vector3(0, -ss.y / 2 - f / 2, 0.01f), new Vector3(ss.x + 2 * f, f, ss.z + 0.04f));
            k.Box(trim, sp + new Vector3(-ss.x / 2 - f / 2, 0, 0.01f), new Vector3(f, ss.y, ss.z + 0.04f));
            k.Box(trim, sp + new Vector3(ss.x / 2 + f / 2, 0, 0.01f), new Vector3(f, ss.y, ss.z + 0.04f));
        }

        Emit(b, k);

        // Disable old visuals (kept, inactive, so the builder can be re-run).
        foreach (Transform c in b)
        {
            if (c.name == "Kit") continue;
            if (c.name == "Walls") { var mr = c.GetComponent<MeshRenderer>(); if (mr) mr.enabled = false; }
            else if (new[] { "Door", "Window", "Awning", "Ledge", "RoofSlab", "Parapet" }.Contains(c.name)) c.gameObject.SetActive(false);
        }
        return $"{path}: {k.pieces.Count} pieces";
    }

    static void Emit(Transform b, Kit k)
    {
        var old = b.Find("Kit");
        if (old) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("Kit").transform;
        root.SetParent(b, false);
        var meshes = new List<ProBuilderMesh>();
        var anchor = ShapeGenerator.GenerateCube(PivotLocation.Center, Vector3.one * 0.01f);
        anchor.transform.SetParent(root, false);
        anchor.GetComponent<MeshRenderer>().sharedMaterial = k.pieces[0].mat;
        meshes.Add(anchor);
        foreach (var p in k.pieces)
        {
            var m = ShapeGenerator.GenerateCube(PivotLocation.Center, p.s);
            m.transform.SetParent(root, false);
            m.transform.localPosition = p.c;
            m.transform.localRotation = p.r;
            m.GetComponent<MeshRenderer>().sharedMaterial = p.mat;
            meshes.Add(m);
        }
        var res = CombineMeshes.Combine(meshes, anchor);
        foreach (var m in meshes) if (m != anchor && m) Object.DestroyImmediate(m.gameObject);
        anchor.DeleteFaces(anchor.faces.Take(6).ToArray());
        anchor.ToMesh(); anchor.Refresh();
        EditorMeshUtility.Optimize(anchor, true);
        anchor.gameObject.name = "Kit";
        // the anchor lives at Kit/<anchor>; collapse: reparent anchor to building and drop root
        anchor.transform.SetParent(b, false);
        Object.DestroyImmediate(root.gameObject);
        GameObjectUtility.SetStaticEditorFlags(anchor.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        var rend = anchor.GetComponent<MeshRenderer>();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
    }
}
