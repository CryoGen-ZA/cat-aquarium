using System.Collections.Generic;
using CatQuarium.Upgrades;
using System.Linq;
using UnityEditor;
using UnityEditor.ProBuilder;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;

namespace CatQuarium.Editor
{
/// Rebuilds the town's buildings and street furniture as ProBuilder meshes, keeping footprints, names and colliders.
/// Run from Cat-Quarium > Rebuild Town; safe to repeat (it skips what already has a Kit mesh), except the Fish Shop facade.
public static class TownBuilder
{
    [MenuItem("Cat-Quarium/Rebuild Town")]
    static void RebuildAll() { Debug.Log(Houses() + "\n" + Furniture()); }

    const string MatDir = "Assets/CatQuarium/Generated/";
    static Material Mat(string n) => AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat");

    struct Piece { public Material mat; public Vector3 c, s; public Quaternion r; public bool prism; public Vector3[] pv; public int shape; }
    struct Opening { public float x0, x1, y0, y1; public bool door; public int side; }

    class Kit
    {
        public List<Piece> pieces = new List<Piece>();
        public void Box(Material m, Vector3 c, Vector3 s, Quaternion? r = null)
        {
            if (s.x <= 0.0001f || s.y <= 0.0001f || s.z <= 0.0001f) return;
            pieces.Add(new Piece { mat = m, c = c, s = s, r = r ?? Quaternion.identity });
        }
        // Cylinder along local y (radius, height) and icosphere (radius).
        public void Cyl(Material m, Vector3 c, float radius, float height, int div = 10, Quaternion? r = null)
            => pieces.Add(new Piece { mat = m, c = c, s = new Vector3(radius, height, div), r = r ?? Quaternion.identity, shape = 1 });
        public void Ball(Material m, Vector3 c, float radius)
            => pieces.Add(new Piece { mat = m, c = c, s = new Vector3(radius, radius, radius), r = Quaternion.identity, shape = 2 });
        // Triangular prism: base rectangle on y=baseY, ridge along x at height rh. Slopes face +/-z.
        public void Gable(Material m, float cx, float cz, float baseY, float w, float d, float rh)
        {
            Vector3 A = new Vector3(cx - w / 2, baseY, cz - d / 2), B = new Vector3(cx + w / 2, baseY, cz - d / 2);
            Vector3 C = new Vector3(cx + w / 2, baseY, cz + d / 2), D = new Vector3(cx - w / 2, baseY, cz + d / 2);
            Vector3 R0 = new Vector3(cx - w / 2, baseY + rh, cz), R1 = new Vector3(cx + w / 2, baseY + rh, cz);
            // each face as its own vertex loop (flat shading); quads are listed as 4 verts, triangles as 3
            var loops = new List<Vector3[]>
            {
                new[] { A, B, R1, R0 },   // -z slope
                new[] { C, D, R0, R1 },   // +z slope
                new[] { D, A, R0 },       // -x gable
                new[] { B, C, R1 },       // +x gable
                new[] { A, D, C, B },     // underside
            };
            pieces.Add(new Piece { mat = m, prism = true, pv = loops.SelectMany(l => l).ToArray(), r = Quaternion.identity, s = new Vector3(loops[0].Length, loops[1].Length, 0), c = new Vector3(cx, baseY + rh / 3, cz) });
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

    // Generic building: openings on any side (read from Window/Door children), pitched or flat roof.
    public static string Building(string path)
    {
        var f = GameObject.Find(path)?.transform;
        return f == null ? "not found: " + path : Building(f);
    }

    // Rebuild every house/block under Town that has not been rebuilt yet.
    public static string Houses()
    {
        var town = GameObject.Find("/Town").transform;
        var log = new List<string>();
        foreach (Transform c in town.Cast<Transform>().ToList())
            if (c.name == "House" && c.Find("Walls") && !c.Find("Kit")) log.Add(Building(c));
        return string.Join("\n", log);
    }

    public static string Building(Transform b)
    {
        string path = b.name;
        var walls = b.Find("Walls");
        var wmr = walls.GetComponent<MeshRenderer>();
        Vector3 wp = walls.localPosition;
        float w = walls.localScale.x, h = walls.localScale.y, d = walls.localScale.z, t = 0.5f;
        Material wall = wmr.sharedMaterial;
        Material trim = Mat("Trim"), stone = Mat("Stone"), wood = Mat("Wood"), glass = Mat("Glass"), dark = Mat("Tyre"), roofM = Mat("Roof");

        var sides = new[] { 0f, 90f, 180f, 270f };
        var ops = new Dictionary<float, List<(float a0, float a1, float y0, float y1, bool door)>>();
        foreach (var s in sides) ops[s] = new List<(float, float, float, float, bool)>();
        Transform awning = null, roofT = null;
        foreach (Transform c in b)
        {
            if (c.name == "Window" || c.name == "Door")
            {
                float yaw = Mathf.Round(c.localEulerAngles.y / 90f) * 90f % 360f;
                var rot = Quaternion.Euler(0, yaw, 0);
                var n = rot * Vector3.forward; var u = rot * Vector3.right;
                float ext = (yaw == 0 || yaw == 180) ? d : w;
                var fc = new Vector3(wp.x, 0, wp.z) + n * (ext / 2);
                float a = Vector3.Dot(c.localPosition - fc, u);
                ops[yaw].Add((a - c.localScale.x / 2, a + c.localScale.x / 2, c.localPosition.y - c.localScale.y / 2, c.localPosition.y + c.localScale.y / 2, c.name == "Door"));
            }
            else if (c.name == "Awning") awning = c;
            else if (c.name == "Roof") roofT = c;
        }
        bool pitched = roofT != null;

        var k = new Kit();
        k.Box(wall, new Vector3(wp.x, h / 2, wp.z), new Vector3(w - 2 * t, h, d - 2 * t));
        foreach (var yaw in sides)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            var n = rot * Vector3.forward;
            float W = (yaw == 0 || yaw == 180) ? w : d;
            float ext = (yaw == 0 || yaw == 180) ? d : w;
            var fc = new Vector3(wp.x, 0, wp.z) + n * (ext / 2);
            Vector3 P(float a, float y, float off) => fc + rot * new Vector3(a, y, off);
            var so = ops[yaw];

            var xs = new SortedSet<float> { -W / 2, W / 2 }; var ys = new SortedSet<float> { 0, h };
            foreach (var o in so) { xs.Add(o.a0); xs.Add(o.a1); ys.Add(o.y0); ys.Add(o.y1); }
            var xa = xs.ToList(); var ya = ys.ToList();
            for (int i = 0; i < xa.Count - 1; i++)
            {
                float run = -1;
                for (int j = 0; j < ya.Count; j++)
                {
                    bool solid = false;
                    if (j < ya.Count - 1)
                    {
                        float mx = (xa[i] + xa[i + 1]) / 2, my = (ya[j] + ya[j + 1]) / 2;
                        solid = !so.Any(o => mx > o.a0 && mx < o.a1 && my > o.y0 && my < o.y1);
                    }
                    if (solid && run < 0) run = ya[j];
                    if (!solid && run >= 0)
                    {
                        k.Box(wall, P((xa[i] + xa[i + 1]) / 2, (run + ya[j]) / 2, -t / 2), new Vector3(xa[i + 1] - xa[i], ya[j] - run, t), rot);
                        run = -1;
                    }
                }
            }
            var segs = new List<(float a, float b)> { (-W / 2 - 0.06f, W / 2 + 0.06f) };
            foreach (var o in so.Where(o => o.door))
            {
                var next = new List<(float a, float b)>();
                foreach (var sg in segs)
                {
                    if (o.a1 <= sg.a || o.a0 >= sg.b) { next.Add(sg); continue; }
                    if (o.a0 > sg.a) next.Add((sg.a, o.a0));
                    if (o.a1 < sg.b) next.Add((o.a1, sg.b));
                }
                segs = next;
            }
            foreach (var sg in segs) k.Box(stone, P((sg.a + sg.b) / 2, 0.25f, 0.03f), new Vector3(sg.b - sg.a, 0.5f, 0.12f), rot);
            foreach (float pa in new[] { -W / 2 + 0.2f, W / 2 - 0.2f })
                k.Box(trim, P(pa, h / 2, 0.04f), new Vector3(0.4f, h, 0.08f), rot);

            foreach (var o in so)
            {
                float ow = o.a1 - o.a0, oh = o.y1 - o.y0, mx = (o.a0 + o.a1) / 2, my = (o.y0 + o.y1) / 2;
                const float fw = 0.1f;
                k.Box(dark, P(mx, my, -0.46f), new Vector3(ow, oh, 0.04f), rot);
                k.Box(trim, P(o.a0 + fw / 2, my, -0.04f), new Vector3(fw, oh, 0.16f), rot);
                k.Box(trim, P(o.a1 - fw / 2, my, -0.04f), new Vector3(fw, oh, 0.16f), rot);
                k.Box(trim, P(mx, o.y1 - fw / 2, -0.04f), new Vector3(ow - 2 * fw, fw, 0.16f), rot);
                if (!o.door)
                {
                    k.Box(trim, P(mx, o.y0 + fw / 2, -0.04f), new Vector3(ow - 2 * fw, fw, 0.16f), rot);
                    k.Box(stone, P(mx, o.y0 - 0.035f, 0.08f), new Vector3(ow + 0.24f, 0.07f, 0.34f), rot);
                    k.Box(stone, P(mx, o.y1 + 0.08f, 0.03f), new Vector3(ow + 0.24f, 0.16f, 0.12f), rot);
                    k.Box(glass, P(mx, my, -0.25f), new Vector3(ow - 2 * fw, oh - 2 * fw, 0.03f), rot);
                    k.Box(trim, P(mx, my, -0.22f), new Vector3(0.05f, oh - 2 * fw, 0.06f), rot);
                    k.Box(trim, P(mx, o.y0 + oh * 0.55f, -0.22f), new Vector3(ow - 2 * fw, 0.05f, 0.06f), rot);
                }
                else
                {
                    float lw = ow - 2 * fw, lh = oh - fw;
                    k.Box(wood, P(mx, lh / 2, -0.25f), new Vector3(lw, lh, 0.07f), rot);
                    k.Box(glass, P(mx, lh * 0.66f, -0.21f), new Vector3(lw * 0.62f, lh * 0.42f, 0.02f), rot);
                    k.Box(trim, P(mx, lh * 0.66f, -0.19f), new Vector3(lw * 0.62f + 0.08f, lh * 0.42f + 0.08f, 0.02f), rot);
                    k.Box(trim, P(mx + lw * 0.36f, lh * 0.45f, -0.18f), new Vector3(0.05f, 0.18f, 0.06f), rot);
                    k.Box(stone, P(mx, 0.05f, 0.3f), new Vector3(ow + 0.3f, 0.1f, 0.64f), rot);
                }
            }
        }

        // String courses between storeys (from the window rows).
        var rows = b.Cast<Transform>().Where(c => c.name == "Window").Select(c => Mathf.Round(c.localPosition.y * 10) / 10f).Distinct().OrderBy(y => y).ToList();
        for (int i = 0; i < rows.Count - 1; i++)
            k.Box(trim, new Vector3(wp.x, (rows[i] + rows[i + 1]) / 2 + 0.0f, wp.z), new Vector3(w + 0.14f, 0.14f, d + 0.14f));

        if (!pitched)
        {
            k.Box(roofM, new Vector3(wp.x, h + 0.05f, wp.z), new Vector3(w, 0.1f, d));
            k.Box(trim, new Vector3(wp.x, h - 0.1f, wp.z), new Vector3(w + 0.24f, 0.2f, d + 0.24f));
            k.Box(trim, new Vector3(wp.x, h - 0.27f, wp.z), new Vector3(w + 0.12f, 0.14f, d + 0.12f));
            float pth = 0.5f, pt = 0.26f, py = h + 0.1f + pth / 2, cy = h + 0.1f + pth + 0.035f;
            k.Box(wall, new Vector3(wp.x, py, wp.z + d / 2 - pt / 2 + 0.05f), new Vector3(w + 0.1f, pth, pt));
            k.Box(wall, new Vector3(wp.x, py, wp.z - d / 2 + pt / 2 - 0.05f), new Vector3(w + 0.1f, pth, pt));
            k.Box(wall, new Vector3(wp.x - w / 2 + pt / 2 - 0.05f, py, wp.z), new Vector3(pt, pth, d - 2 * pt + 0.1f));
            k.Box(wall, new Vector3(wp.x + w / 2 - pt / 2 + 0.05f, py, wp.z), new Vector3(pt, pth, d - 2 * pt + 0.1f));
            k.Box(stone, new Vector3(wp.x, cy, wp.z + d / 2 - pt / 2 + 0.05f), new Vector3(w + 0.26f, 0.07f, pt + 0.08f));
            k.Box(stone, new Vector3(wp.x, cy, wp.z - d / 2 + pt / 2 - 0.05f), new Vector3(w + 0.26f, 0.07f, pt + 0.08f));
            k.Box(stone, new Vector3(wp.x - w / 2 + pt / 2 - 0.05f, cy, wp.z), new Vector3(pt + 0.08f, 0.07f, d - 2 * pt + 0.1f));
            k.Box(stone, new Vector3(wp.x + w / 2 - pt / 2 + 0.05f, cy, wp.z), new Vector3(pt + 0.08f, 0.07f, d - 2 * pt + 0.1f));
        }
        else
        {
            var rp = roofT.localPosition; var rs = roofT.localScale;
            float bw = rs.x, bd = rs.z, rh = rs.y, by = rp.y;
            k.Box(trim, new Vector3(wp.x, h - 0.08f, wp.z), new Vector3(w + 0.1f, 0.16f, d + 0.1f)); // wall-head course
            k.Gable(roofM, rp.x, rp.z, by, bw, bd, rh);
            float ang = Mathf.Atan2(rh, bd / 2) * Mathf.Rad2Deg, sl = Mathf.Sqrt(rh * rh + bd * bd / 4);
            foreach (int sgn in new[] { -1, 1 })
            {
                // eave fascia
                k.Box(trim, new Vector3(rp.x, by + 0.02f, rp.z + sgn * bd / 2), new Vector3(bw + 0.1f, 0.16f, 0.08f));
                // barge boards on both gable ends
                foreach (int gx in new[] { -1, 1 })
                    k.Box(trim, new Vector3(rp.x + gx * (bw / 2 + 0.02f), by + rh / 2 + 0.06f, rp.z + sgn * bd / 4), new Vector3(0.08f, 0.14f, sl + 0.1f), Quaternion.Euler(sgn * ang * -1f * -1f, 0, 0));
            }
            k.Box(trim, new Vector3(rp.x, by + rh + 0.03f, rp.z), new Vector3(bw + 0.1f, 0.1f, 0.2f)); // ridge cap
            // chimney
            float chx = rp.x + bw * 0.25f, chz = rp.z - bd * 0.22f, top = by + rh + 0.9f;
            k.Box(stone, new Vector3(chx, (by - 0.2f + top) / 2, chz), new Vector3(0.7f, top - by + 0.2f, 0.7f));
            k.Box(trim, new Vector3(chx, top + 0.05f, chz), new Vector3(0.9f, 0.1f, 0.9f));
            k.Box(dark, new Vector3(chx, top + 0.11f, chz), new Vector3(0.5f, 0.04f, 0.5f));
        }

        if (awning)
        {
            var am = awning.GetComponent<MeshRenderer>().sharedMaterial;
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

        Emit(b, k);
        wmr.enabled = false;
        foreach (Transform c in b)
        {
            if (c.name == "Kit") continue;
            if (new[] { "Door", "Window", "Awning", "Ledge", "RoofSlab", "Parapet" }.Contains(c.name)) c.gameObject.SetActive(false);
            if (c.name == "Roof") { var mr = c.GetComponent<MeshRenderer>(); if (mr) mr.enabled = false; }
        }
        return $"{path}: {k.pieces.Count} pieces, pitched={pitched}";
    }

    // ---- Street furniture -------------------------------------------------------------
    public static string Furniture()
    {
        var st = GameObject.Find("/Streets").transform;
        int lamps = 0, benches = 0, bins = 0, trees = 0;
        foreach (Transform o in st.Cast<Transform>().ToList())
        {
            if (o.Find("Kit")) continue;
            switch (o.name)
            {
                case "StreetLamp": Lamp(o); lamps++; break;
                case "Bench": Bench(o); benches++; break;
                case "Bin": Bin(o); bins++; break;
                case "Tree": Tree(o); trees++; break;
            }
        }
        return $"lamps={lamps} benches={benches} bins={bins} trees={trees}";
    }

    static void Hide(Transform o, params string[] names)
    {
        foreach (Transform c in o)
        {
            if (!names.Contains(c.name)) continue;
            if (c.GetComponent<Collider>()) { var mr = c.GetComponent<MeshRenderer>(); if (mr) mr.enabled = false; }
            else c.gameObject.SetActive(false);
        }
    }

    static void Lamp(Transform o)
    {
        Material m = Mat("StreetMetal"), dark = Mat("Tyre");
        var k = new Kit();
        k.Cyl(m, new Vector3(0, 0.06f, 0), 0.19f, 0.12f);
        k.Cyl(m, new Vector3(0, 0.3f, 0), 0.14f, 0.36f);
        k.Cyl(m, new Vector3(0, 0.5f, 0), 0.1f, 0.06f);
        k.Cyl(m, new Vector3(0, 2.25f, 0), 0.065f, 3.5f);
        k.Cyl(m, new Vector3(0, 3.98f, 0), 0.09f, 0.1f);
        k.Cyl(m, new Vector3(0, 3.95f, 0.38f), 0.04f, 0.8f, 8, Quaternion.Euler(90, 0, 0));
        float ang = Mathf.Atan2(0.4f, 0.45f) * Mathf.Rad2Deg;
        k.Box(m, new Vector3(0, 3.7f, 0.225f), new Vector3(0.05f, 0.04f, 0.6f), Quaternion.Euler(-ang, 0, 0));
        k.Box(m, new Vector3(0, 3.97f, 0.7f), new Vector3(0.52f, 0.06f, 0.52f));
        k.Box(m, new Vector3(0, 4.02f, 0.7f), new Vector3(0.38f, 0.05f, 0.38f));
        k.Box(m, new Vector3(0, 4.07f, 0.7f), new Vector3(0.2f, 0.05f, 0.2f));
        k.Box(m, new Vector3(0, 3.72f, 0.7f), new Vector3(0.42f, 0.04f, 0.42f));
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            k.Box(m, new Vector3(sx * 0.19f, 3.84f, 0.7f + sz * 0.19f), new Vector3(0.03f, 0.24f, 0.03f));
        Emit(o, k);
        Hide(o, "Pole", "Arm");
    }

    static void Bench(Transform o)
    {
        Material wood = Mat("Wood"), m = Mat("StreetMetal");
        var k = new Kit();
        for (int i = 0; i < 4; i++) k.Box(wood, new Vector3(0, 0.47f, -0.18f + i * 0.12f), new Vector3(1.8f, 0.04f, 0.1f));
        for (int i = 0; i < 3; i++) k.Box(wood, new Vector3(0, 0.62f + i * 0.13f, -0.24f), new Vector3(1.8f, 0.08f, 0.03f));
        foreach (float sx in new[] { -0.78f, 0.78f })
        {
            k.Box(m, new Vector3(sx, 0.22f, 0.2f), new Vector3(0.06f, 0.44f, 0.06f));
            k.Box(m, new Vector3(sx, 0.47f, -0.24f), new Vector3(0.06f, 0.94f, 0.06f));
            k.Box(m, new Vector3(sx, 0.43f, -0.02f), new Vector3(0.06f, 0.06f, 0.48f));
            k.Box(m, new Vector3(sx, 0.66f, 0.1f), new Vector3(0.06f, 0.04f, 0.36f));
            k.Box(m, new Vector3(sx, 0.55f, 0.2f), new Vector3(0.05f, 0.24f, 0.05f));
            k.Box(m, new Vector3(sx, 0.02f, 0.2f), new Vector3(0.1f, 0.04f, 0.14f));
            k.Box(m, new Vector3(sx, 0.02f, -0.24f), new Vector3(0.1f, 0.04f, 0.14f));
        }
        k.Box(m, new Vector3(0, 0.2f, 0.2f), new Vector3(1.5f, 0.04f, 0.04f));
        Emit(o, k);
        Hide(o, "Seat", "Back", "Leg");
    }

    static void Bin(Transform o)
    {
        Material m = Mat("StreetMetal"), dark = Mat("Tyre");
        var k = new Kit();
        k.Cyl(dark, new Vector3(0, 0.02f, 0), 0.2f, 0.04f);
        k.Cyl(m, new Vector3(0, 0.47f, 0), 0.23f, 0.86f, 14);
        foreach (float y in new[] { 0.12f, 0.45f, 0.78f }) k.Cyl(dark, new Vector3(0, y, 0), 0.24f, 0.04f, 14);
        k.Cyl(m, new Vector3(0, 0.89f, 0), 0.26f, 0.05f, 14);
        k.Cyl(dark, new Vector3(0, 0.94f, 0), 0.25f, 0.06f, 14);
        k.Cyl(dark, new Vector3(0, 1.0f, 0), 0.05f, 0.06f, 8);
        Emit(o, k);
        Hide(o, "Body", "Lid");
    }

    static void Tree(Transform o)
    {
        Material wood = Mat("Wood"), leaves = Mat("Leaves");
        var rnd = new System.Random((int)(o.position.x * 73856 + o.position.z * 19349));
        float R() => (float)rnd.NextDouble();
        var k = new Kit();
        k.Cyl(wood, new Vector3(0, 0.15f, 0), 0.23f, 0.3f, 10);
        k.Cyl(wood, new Vector3(0, 1.2f, 0), 0.14f, 2.4f, 10);
        int nb = 3 + rnd.Next(2);
        float a0 = R() * 6.28f;
        for (int i = 0; i < nb; i++)
        {
            float a = a0 + i * 6.28f / nb;
            var dir = new Vector3(Mathf.Cos(a) * 0.55f, 0.85f, Mathf.Sin(a) * 0.55f).normalized;
            var bs = new Vector3(0, 2.0f + R() * 0.3f, 0);
            k.Cyl(wood, bs + dir * 0.6f, 0.055f, 1.2f, 6, Quaternion.FromToRotation(Vector3.up, dir));
            k.Ball(leaves, bs + dir * 1.25f + Vector3.up * 0.55f, 0.75f + R() * 0.25f);
        }
        k.Ball(leaves, new Vector3(0, 3.3f + R() * 0.2f, 0), 1.0f + R() * 0.2f);
        k.Ball(leaves, new Vector3(0, 4.0f, 0) + new Vector3(R() - 0.5f, 0, R() - 0.5f) * 0.4f, 0.65f);
        Emit(o, k);
        Hide(o, "Trunk", "Crown");
    }

    // Fish Shop exterior: an additive facade mesh. Walls, colliders, wings and interior objects stay as they are.
    public static string FishShopFacade()
    {
        var b = GameObject.Find("/Town/Fish Shop").transform;
        Material trim = Mat("Trim"), stone = Mat("Stone"), dark = Mat("Tyre");
        var k = new Kit();
        const float fz = 7.0f; // outer face of the front wall
        // Plinth, broken at the doorway.
        foreach (var (a, c) in new[] { (-6.06f, -1.1f), (1.1f, 6.06f) })
            k.Box(stone, new Vector3((a + c) / 2, 0.25f, fz + 0.03f), new Vector3(c - a, 0.5f, 0.12f));
        foreach (float px in new[] { -5.8f, 5.8f }) k.Box(trim, new Vector3(px, 2.25f, fz + 0.04f), new Vector3(0.4f, 4.5f, 0.08f));
        // Door surround and step.
        foreach (float sx in new[] { -1f, 1f }) k.Box(trim, new Vector3(sx * 1.17f, 1.4f, fz + 0.04f), new Vector3(0.14f, 2.8f, 0.16f));
        k.Box(trim, new Vector3(0, 2.87f, fz + 0.04f), new Vector3(2.48f, 0.14f, 0.16f));
        k.Box(stone, new Vector3(0, 0.05f, fz + 0.3f), new Vector3(2.6f, 0.1f, 0.64f));
        // Window frames (glass planes stay).
        foreach (float wx in new[] { -3.55f, 3.55f })
        {
            const float ww = 1.4f, wh = 1.2f, wy = 1.5f, fw = 0.1f;
            k.Box(trim, new Vector3(wx - ww / 2 - fw / 2, wy, fz + 0.04f), new Vector3(fw, wh + 2 * fw, 0.16f));
            k.Box(trim, new Vector3(wx + ww / 2 + fw / 2, wy, fz + 0.04f), new Vector3(fw, wh + 2 * fw, 0.16f));
            k.Box(trim, new Vector3(wx, wy + wh / 2 + fw / 2, fz + 0.04f), new Vector3(ww, fw, 0.16f));
            k.Box(trim, new Vector3(wx, wy - wh / 2 - fw / 2, fz + 0.04f), new Vector3(ww, fw, 0.16f));
            k.Box(stone, new Vector3(wx, wy - wh / 2 - fw - 0.035f, fz + 0.1f), new Vector3(ww + 0.44f, 0.07f, 0.34f));
            k.Box(stone, new Vector3(wx, wy + wh / 2 + fw + 0.08f, fz + 0.05f), new Vector3(ww + 0.44f, 0.16f, 0.12f));
            k.Box(trim, new Vector3(wx, wy, fz + 0.06f), new Vector3(0.05f, wh, 0.05f));
            k.Box(trim, new Vector3(wx, wy + 0.1f, fz + 0.06f), new Vector3(ww, 0.05f, 0.05f));
        }
        // Awnings: canopy, valance, side panels, brackets (replaces the plain boxes, which are hidden).
        var hide = new List<GameObject>();
        foreach (Transform c in b)
        {
            if (c.name == "Awning")
            {
                var am = c.GetComponent<MeshRenderer>().sharedMaterial;
                var ar = Quaternion.Euler(c.localEulerAngles); var ap = c.localPosition; var asz = c.localScale;
                k.Box(am, ap, new Vector3(asz.x, 0.07f, asz.z), ar);
                k.Box(am, ap + ar * new Vector3(0, -0.07f, asz.z / 2), new Vector3(asz.x, 0.2f, 0.04f), ar);
                foreach (float sx in new[] { -1f, 1f })
                {
                    k.Box(am, ap + ar * new Vector3(sx * (asz.x / 2 - 0.02f), -0.05f, 0), new Vector3(0.04f, 0.14f, asz.z), ar);
                    k.Box(dark, ap + ar * new Vector3(sx * (asz.x / 2 - 0.3f), -0.12f, -0.1f), new Vector3(0.05f, 0.05f, asz.z - 0.1f), ar);
                }
                hide.Add(c.gameObject);
            }
            else if (c.name == "SignBoard")
            {
                var sp = c.localPosition; var ss = c.localScale; float f = 0.07f;
                k.Box(trim, sp + new Vector3(0, ss.y / 2 + f / 2, 0.01f), new Vector3(ss.x + 2 * f, f, ss.z + 0.04f));
                k.Box(trim, sp + new Vector3(0, -ss.y / 2 - f / 2, 0.01f), new Vector3(ss.x + 2 * f, f, ss.z + 0.04f));
                k.Box(trim, sp + new Vector3(-ss.x / 2 - f / 2, 0, 0.01f), new Vector3(f, ss.y, ss.z + 0.04f));
                k.Box(trim, sp + new Vector3(ss.x / 2 + f / 2, 0, 0.01f), new Vector3(f, ss.y, ss.z + 0.04f));
            }
        }
        // Front cornice and coping over the parapet.
        k.Box(trim, new Vector3(0, 4.4f, fz + 0.06f), new Vector3(12.24f, 0.2f, 0.16f));
        k.Box(trim, new Vector3(0, 4.25f, fz + 0.03f), new Vector3(12.12f, 0.14f, 0.1f));
        k.Box(stone, new Vector3(0, 5.0f, 6.9f), new Vector3(12.3f, 0.07f, 0.4f));
        foreach (float sx in new[] { -1f, 1f }) k.Box(stone, new Vector3(sx * 5.9f, 5.0f, 0), new Vector3(0.4f, 0.07f, 14.1f));
        Emit(b, k);
        foreach (var g in hide) g.SetActive(false);
        return $"Fish Shop facade: {k.pieces.Count} pieces";
    }

    // Clear glass for the Fish Shop windows only; the other buildings keep the opaque tinted Glass.
    static Material ShopGlass()
    {
        string path = MatDir + "ShopGlass.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "ShopGlass" };
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetShaderPassEnabled("ShadowCaster", false);
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetColor("_BaseColor", new Color(0.65f, 0.85f, 0.95f, 0.16f));
        m.SetFloat("_Smoothness", 0.92f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Fish Shop interior: a visual-only extra mesh. Existing walls, colliders, wings, gate parts and fittings stay.
    public static string FishShopInterior()
    {
        var fs = GameObject.Find("/Town/Fish Shop").transform;
        Material trim = Mat("Trim"), stone = Mat("Stone"), wood = Mat("Wood"), dark = Mat("Tyre"), paint = Mat("RoadPaint"), counter = Mat("Counter");
        var k = new Kit();
        const float inner = 5.755f, front = 6.755f, back = -6.755f, floorTop = 0.04f;

        // Rooms: the three floors. A wall face is dressed only if the room is on its side.
        var floors = fs.Cast<Transform>().Where(c => c.name == "Floor")
            .Select(c => (cx: c.localPosition.x, cz: c.localPosition.z, hx: c.localScale.x / 2, hz: c.localScale.z / 2)).ToList();
        bool Interior(float x, float z) => floors.Any(f => Mathf.Abs(x - f.cx) <= f.hx && Mathf.Abs(z - f.cz) <= f.hz);
        // The windows (glass panes), in shop coordinates.
        var windows = fs.GetComponentsInChildren<Transform>(true).Where(t => t != fs && t.name == "Window")
            .Select(t => { var q = fs.InverseTransformPoint(t.position); return (t, x: q.x, y: q.y, z: q.z, w: t.localScale.x, h: t.localScale.y); }).ToList();

        // Skirting, dado and crown on the room faces of one wall, in shop coordinates minus origin.
        void Dress(Transform w, Kit kit, Vector3 origin)
        {
            Vector3 c = w.localPosition, sc = w.localScale;
            bool alongX = sc.x > sc.z;
            float thick = alongX ? sc.z : sc.x, len = alongX ? sc.x : sc.z, mid = alongX ? c.x : c.z;
            float a0 = mid - len / 2, a1 = mid + len / 2;
            bool lintel = w.name == "Lintel";
            var gaps = alongX
                ? windows.Where(o => Mathf.Abs(o.z - c.z) < 0.4f && o.x >= a0 && o.x <= a1).Select(o => (o.x - o.w / 2 - 0.12f, o.x + o.w / 2 + 0.12f)).ToList()
                : new List<(float, float)>();
            void Put(Material m, float b0, float b1, float y0, float h, float face, float inward, float depth)
            {
                if (b1 - b0 < 0.01f) return;
                float m0 = (b0 + b1) / 2, cy = y0 + h / 2, off = face + inward * depth / 2;
                Vector3 centre = alongX ? new Vector3(m0, cy, off) : new Vector3(off, cy, m0);
                Vector3 size = alongX ? new Vector3(b1 - b0, h, depth) : new Vector3(depth, h, b1 - b0);
                kit.Box(m, centre - origin, size);
            }
            foreach (int sign in new[] { -1, 1 })
            {
                Vector3 n = alongX ? new Vector3(0, 0, sign) : new Vector3(sign, 0, 0);
                Vector3 face = c + n * (thick / 2), probe = face + n * 0.3f;
                if (!Interior(probe.x, probe.z)) continue;
                float f = alongX ? face.z : face.x;
                if (!lintel)
                {
                    Put(trim, a0, a1, floorTop, 0.14f, f, sign, 0.035f);
                    float cursor = a0;
                    foreach (var g in gaps.OrderBy(g => g.Item1).Concat(new[] { (a1, a1) }))
                    {
                        Put(trim, cursor, Mathf.Min(g.Item1, a1), 1.05f, 0.07f, f, sign, 0.04f);
                        Put(trim, cursor, Mathf.Min(g.Item1, a1), 1.12f, 0.03f, f, sign, 0.055f);
                        cursor = Mathf.Max(cursor, g.Item2);
                    }
                }
                Put(trim, a0, a1, 4.36f, 0.14f, f, sign, 0.1f);
                Put(trim, a0, a1, 4.30f, 0.06f, f, sign, 0.06f);
            }
        }

        // Which walls the upgrades remove: their trim lives on the wall itself and goes with it.
        var gated = new List<GameObject>();
        var gate = fs.GetComponent<UpgradeGate>();
        if (gate != null) gate.GetBarriers(gated);
        foreach (Transform w in fs.Cast<Transform>().ToList())
        {
            if (w.name != "Wall" && w.name != "BackWall" && w.name != "Lintel") continue;
            if (gated.Contains(w.gameObject))
            {
                var own = new Kit();
                Dress(w, own, w.localPosition);
                var oldDressing = w.Find("Dressing");
                if (oldDressing) Object.DestroyImmediate(oldDressing.gameObject);
                if (own.pieces.Count > 0) Emit(w, own, "Dressing");
                continue;
            }
            Dress(w, k, Vector3.zero);

            // Real openings where the walls have windows: the wall is redrawn with holes (its collider stays, so the glass blocks).
            if (w.name != "Wall" || w.localScale.x <= w.localScale.z) continue;
            var here = windows.Where(o => Mathf.Abs(o.z - w.localPosition.z) < 0.4f
                && o.x - o.w / 2 >= w.localPosition.x - w.localScale.x / 2 && o.x + o.w / 2 <= w.localPosition.x + w.localScale.x / 2).ToList();
            if (here.Count == 0) continue;
            Material wallMat = w.GetComponent<MeshRenderer>().sharedMaterial;
            float wx0 = w.localPosition.x - w.localScale.x / 2, wx1 = w.localPosition.x + w.localScale.x / 2;
            float wy0 = w.localPosition.y - w.localScale.y / 2, wy1 = w.localPosition.y + w.localScale.y / 2, wz = w.localPosition.z, wt = w.localScale.z;
            var xs = new SortedSet<float> { wx0, wx1 }; var ys = new SortedSet<float> { wy0, wy1 };
            foreach (var o in here) { xs.Add(o.x - o.w / 2); xs.Add(o.x + o.w / 2); ys.Add(o.y - o.h / 2); ys.Add(o.y + o.h / 2); }
            var xa = xs.ToList(); var ya = ys.ToList();
            for (int i = 0; i < xa.Count - 1; i++)
            {
                float run = float.NaN;
                for (int j = 0; j < ya.Count; j++)
                {
                    bool solid = false;
                    if (j < ya.Count - 1)
                    {
                        float mx = (xa[i] + xa[i + 1]) / 2, my = (ya[j] + ya[j + 1]) / 2;
                        solid = !here.Any(o => mx > o.x - o.w / 2 && mx < o.x + o.w / 2 && my > o.y - o.h / 2 && my < o.y + o.h / 2);
                    }
                    if (solid && float.IsNaN(run)) run = ya[j];
                    if (!solid && !float.IsNaN(run))
                    {
                        k.Box(wallMat, new Vector3((xa[i] + xa[i + 1]) / 2, (run + ya[j]) / 2, wz), new Vector3(xa[i + 1] - xa[i], ya[j] - run, wt));
                        run = float.NaN;
                    }
                }
            }
            w.GetComponent<MeshRenderer>().enabled = false;
            // Which side the room is on, for the trim round each opening.
            float into = Interior(w.localPosition.x, wz - wt / 2 - 0.3f) ? -1f : 1f;
            float inFace = wz + into * wt / 2;
            foreach (var o in here)
            {
                float ox0 = o.x - o.w / 2, ox1 = o.x + o.w / 2, oy0 = o.y - o.h / 2, oy1 = o.y + o.h / 2;
                float tz = inFace + into * 0.015f;
                k.Box(trim, new Vector3(ox0 - 0.04f, (oy0 + oy1) / 2, tz), new Vector3(0.08f, o.h + 0.16f, 0.03f));
                k.Box(trim, new Vector3(ox1 + 0.04f, (oy0 + oy1) / 2, tz), new Vector3(0.08f, o.h + 0.16f, 0.03f));
                k.Box(trim, new Vector3(o.x, oy1 + 0.04f, tz), new Vector3(o.w + 0.16f, 0.08f, 0.03f));
                k.Box(stone, new Vector3(o.x, oy0 - 0.02f, inFace), new Vector3(o.w + 0.24f, 0.04f, 0.2f)); // sill, half in the wall
                k.Box(trim, new Vector3(o.x, oy0 - 0.12f, tz), new Vector3(o.w + 0.1f, 0.14f, 0.03f)); // apron
                // The pane sits mid-wall, so there is a reveal on both sides.
                o.t.position = fs.TransformPoint(new Vector3(o.x, o.y, wz));
                var pane = o.t.GetComponent<MeshRenderer>();
                pane.sharedMaterial = ShopGlass();
                pane.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        // Door surround, inside.
        foreach (float sx in new[] { -1.15f, 1.15f }) k.Box(trim, new Vector3(sx, floorTop + 1.4f, front - 0.02f), new Vector3(0.1f, 2.8f, 0.04f));
        k.Box(trim, new Vector3(0, 2.85f, front - 0.02f), new Vector3(2.4f, 0.1f, 0.04f));
        k.Box(stone, new Vector3(0, floorTop + 0.01f, front - 0.15f), new Vector3(2.2f, 0.02f, 0.4f)); // threshold

        // Floor boards: seams and staggered joints on the main floor and both wings.
        var rnd = new System.Random(7);
        void Boards(float x0, float x1, float z0, float z1)
        {
            for (float x = x0 + 0.3f; x < x1 - 0.05f; x += 0.3f)
                k.Box(dark, new Vector3(x, floorTop + 0.006f, (z0 + z1) / 2), new Vector3(0.012f, 0.012f, z1 - z0));
            int row = 0;
            for (float x = x0; x < x1 - 0.1f; x += 0.3f, row++)
                foreach (int j in new[] { 0, 1 })
                {
                    float z = z0 + (z1 - z0) * (0.1f + 0.8f * (float)rnd.NextDouble());
                    k.Box(dark, new Vector3(x + 0.15f, floorTop + 0.006f, z), new Vector3(0.3f, 0.012f, 0.012f));
                }
        }
        Boards(-inner, inner, back, front);
        Boards(-11.755f, -6.0f, -2.875f, front);
        Boards(6.0f, 14.755f, -6.755f, front);

        // Ceiling beams across the shop, and the pendant fittings round the two lamps.
        // They run on through the upgrade walls (hidden inside them while they stand), so a wing opens onto the same beams.
        foreach (float z in new[] { -4.2f, -1.5f, 0.4f, 3.5f, 5.6f })
        {
            float from = z > -2.875f ? -11.755f : -inner, to = 14.755f;
            k.Box(wood, new Vector3((from + to) / 2, 4.39f, z), new Vector3(to - from, 0.22f, 0.18f));
        }
        foreach (Transform c in fs)
        {
            if (c.name != "Lamp") continue;
            Vector3 p = c.localPosition;
            k.Cyl(trim, new Vector3(p.x, 4.47f, p.z), 0.2f, 0.06f, 14);
            k.Cyl(dark, new Vector3(p.x, 4.27f, p.z), 0.02f, 0.36f, 6);
            k.Cyl(dark, new Vector3(p.x, 4.06f, p.z), 0.2f, 0.04f, 14);
            k.Cyl(trim, new Vector3(p.x, 4.02f, p.z), 0.13f, 0.04f, 14);
        }

        // Delivery bay markings on the backroom floor.
        float bx0 = -5.65f, bx1 = -2.45f, bz0 = -6.75f, bz1 = -5.15f, ly = floorTop + 0.007f;
        k.Box(paint, new Vector3((bx0 + bx1) / 2, ly, bz1), new Vector3(bx1 - bx0, 0.014f, 0.07f));
        k.Box(paint, new Vector3(bx0, ly, (bz0 + bz1) / 2), new Vector3(0.07f, 0.014f, bz1 - bz0));
        k.Box(paint, new Vector3(bx1, ly, (bz0 + bz1) / 2), new Vector3(0.07f, 0.014f, bz1 - bz0));

        // Fixtures keep their own transforms: pieces are placed in each one's frame.
        Vector3 L(Transform o, Vector3 v) => fs.InverseTransformPoint(o.TransformPoint(v));
        Quaternion R(Transform o) => Quaternion.Inverse(fs.rotation) * o.rotation;
        var desk = fs.Find("OrderDesk"); var rod = fs.Find("RodRack"); var crates = fs.Find("CrateRack");
        if (desk)
        {
            k.Box(wood, L(desk, new Vector3(0, 0.4f, -0.3f)), new Vector3(1.34f, 0.62f, 0.03f), R(desk));
            k.Box(counter, L(desk, new Vector3(-0.45f, 0.4f, 0.0f)), new Vector3(0.52f, 0.62f, 0.5f), R(desk));
            for (int i = 0; i < 3; i++)
            {
                k.Box(wood, L(desk, new Vector3(-0.45f, 0.18f + i * 0.2f, 0.26f)), new Vector3(0.46f, 0.16f, 0.02f), R(desk));
                k.Box(dark, L(desk, new Vector3(-0.45f, 0.18f + i * 0.2f, 0.285f)), new Vector3(0.14f, 0.025f, 0.025f), R(desk));
            }
            k.Box(wood, L(desk, new Vector3(0, 0.82f, 0.0f)), new Vector3(1.56f, 0.025f, 0.76f), R(desk)); // overhanging edge
        }
        if (rod)
        {
            k.Box(wood, L(rod, new Vector3(0, 0.65f, 0.012f)), new Vector3(2.3f, 1.3f, 0.024f), R(rod));
            foreach (float x in new[] { -1.12f, 1.12f }) k.Box(trim, L(rod, new Vector3(x, 0.65f, 0.03f)), new Vector3(0.06f, 1.3f, 0.05f), R(rod));
            k.Box(trim, L(rod, new Vector3(0, 1.32f, 0.03f)), new Vector3(2.3f, 0.06f, 0.06f), R(rod));
            for (int i = 0; i < 6; i++)
                k.Box(dark, L(rod, new Vector3(-0.88f + i * 0.352f, 0.95f, 0.07f)), new Vector3(0.04f, 0.04f, 0.1f), R(rod));
        }
        if (crates)
        {
            foreach (float y in new[] { 0.025f, 0.525f, 1.025f })
                foreach (float z in new[] { -0.2f, 0.2f })
                    k.Box(wood, L(crates, new Vector3(2.1f, y, z)), new Vector3(4.26f, 0.05f, 0.04f), R(crates));
            foreach (float z in new[] { -0.2f, 0.2f })
                k.Box(trim, L(crates, new Vector3(2.1f, 1.14f, z)), new Vector3(4.32f, 0.04f, 0.05f), R(crates));
            foreach (float x in new[] { -0.03f, 4.23f })
                k.Box(stone, L(crates, new Vector3(x, 0.01f, 0)), new Vector3(0.2f, 0.02f, 0.56f), R(crates));
        }

        Emit(fs, k, "InteriorKit");
        return $"Fish Shop interior: {k.pieces.Count} pieces";
    }

    static void Emit(Transform b, Kit k, string name = "Kit")
    {
        var old = b.Find(name);
        if (old) Object.DestroyImmediate(old.gameObject);
        // Built beside the parent, so a scaled parent (a wall cube) does not distort the pieces.
        var root = new GameObject("KitTemp").transform;
        root.SetPositionAndRotation(b.position, b.rotation);
        var meshes = new List<ProBuilderMesh>();
        var anchor = ShapeGenerator.GenerateCube(PivotLocation.Center, Vector3.one * 0.01f);
        anchor.transform.SetParent(root, false);
        anchor.GetComponent<MeshRenderer>().sharedMaterial = k.pieces[0].mat;
        meshes.Add(anchor);
        foreach (var p in k.pieces)
        {
            if (p.prism)
            {
                var faces = new List<Face>(); int idx = 0;
                foreach (int n in new[] { 4, 4, 3, 3, 4 })
                {
                    var loop = p.pv.Skip(idx).Take(n).ToArray();
                    var cen = loop.Aggregate(Vector3.zero, (a, v) => a + v) / n;
                    var nrm = Vector3.Cross(loop[1] - loop[0], loop[2] - loop[0]).normalized;
                    bool flip = Vector3.Dot(nrm, cen - p.c) < 0; // clockwise front face: cross product points outward
                    var ids = n == 4 ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 1, 2 };
                    if (flip) ids = ids.Reverse().ToArray();
                    faces.Add(new Face(ids.Select(i => i + idx).ToArray()));
                    idx += n;
                }
                var pm = ProBuilderMesh.Create(p.pv, faces);
                pm.transform.SetParent(root, false);
                pm.GetComponent<MeshRenderer>().sharedMaterial = p.mat;
                meshes.Add(pm);
                continue;
            }
            var m = p.shape == 1 ? ShapeGenerator.GenerateCylinder(PivotLocation.Center, (int)p.s.z, p.s.x, p.s.y, 0)
                  : p.shape == 2 ? ShapeGenerator.GenerateIcosahedron(PivotLocation.Center, p.s.x, 1)
                  : ShapeGenerator.GenerateCube(PivotLocation.Center, p.s);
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
        anchor.gameObject.name = name;
        // the anchor lives at Kit/<anchor>; collapse: reparent anchor to building and drop root
        anchor.transform.SetParent(b, false);
        anchor.transform.localPosition = Vector3.zero;
        anchor.transform.localRotation = Quaternion.identity;
        var ps = b.localScale;
        anchor.transform.localScale = new Vector3(1f / ps.x, 1f / ps.y, 1f / ps.z);
        Object.DestroyImmediate(root.gameObject);
        GameObjectUtility.SetStaticEditorFlags(anchor.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        var rend = anchor.GetComponent<MeshRenderer>();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
    }
}
}
