using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Editor.Water;
using CatQuarium.Environment.World;
using CatQuarium.Player;
using UnityEditor;
using UnityEngine;

/// Play Mode checks of the reserve with the real CharacterController and the real physics scene. They only move the
/// player and read things: no config asset is touched. Entries: ReservePlay.Walk(route), ReservePlay.Casts(), ReservePlay.Trees()
public static class ReservePlay
{
    private const string Scratch = "/tmp/claude-1000/s/299732456749/scratchpad/";
    private const float Speed = 4.5f;
    private const float Dt = 0.02f;

    private static FirstPersonController Player()
    {
        return UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
    }

    private static int Mask(UnityEngine.Object o, string field)
    {
        return new SerializedObject(o).FindProperty(field).FindPropertyRelative("m_Bits").intValue;
    }

    private static float Ground(float x, float z)
    {
        return Terrain.activeTerrain.SampleHeight(new Vector3(x, 0f, z));
    }

    private static List<Vector3> Poly(string name, int every)
    {
        foreach (string line in File.ReadAllLines(Scratch + "trails.txt"))
        {
            string[] head = line.Trim().Split('|');
            if (head[0] != name)
            {
                continue;
            }

            var pts = new List<Vector3>();
            string[] pairs = head[2].Split(';');
            for (int i = 0; i < pairs.Length; i += every)
            {
                string[] xz = pairs[i].Split(',');
                float x = float.Parse(xz[0]), z = float.Parse(xz[1]);
                pts.Add(new Vector3(x, Ground(x, z), z));
            }

            string[] last = pairs[pairs.Length - 1].Split(',');
            pts.Add(new Vector3(float.Parse(last[0]), Ground(float.Parse(last[0]), float.Parse(last[1])), float.Parse(last[1])));
            return pts;
        }

        throw new InvalidOperationException("no trail " + name);
    }

    private static List<Vector3> Cells(ReserveWalkability w, List<Vector2Int> path, int every)
    {
        var pts = new List<Vector3>();
        for (int i = 0; i < path.Count; i += every)
        {
            Vector2 p = w.WorldOf(path[i]);
            pts.Add(new Vector3(p.x, Ground(p.x, p.y), p.y));
        }

        Vector2 e = w.WorldOf(path[path.Count - 1]);
        pts.Add(new Vector3(e.x, Ground(e.x, e.y), e.y));
        return pts;
    }

    private static List<Vector3> Free(ReserveWalkability w, float ax, float az, float bx, float bz, Func<Vector2Int, bool> allow = null)
    {
        if (!w.TryNearestWalkable(ax, az, 12f, out Vector2Int a, allow) || !w.TryNearestWalkable(bx, bz, 12f, out Vector2Int b, allow))
        {
            throw new InvalidOperationException("no walkable cell near the ends of the free route");
        }

        List<Vector2Int> path = w.FindPath(a, b, allow);
        if (path == null)
        {
            throw new InvalidOperationException("model finds no free route " + ax + "," + az + " -> " + bx + "," + bz);
        }

        return Cells(w, path, 2);
    }

    // walks the real CharacterController along the points; returns a one-line report
    private static string Leg(string name, FirstPersonController fpc, List<Vector3> pts, int groundMask, int waterMask, bool teleport)
    {
        var cc = fpc.GetComponent<CharacterController>();
        if (teleport)
        {
            cc.enabled = false;
            fpc.transform.position = pts[0] + Vector3.up * 0.15f;
            cc.enabled = true;
            Physics.SyncTransforms();
        }

        float vy = 0f, maxDepth = 0f, dist = 0f, depthAt = 0f;
        int wp = 1, steps = 0, still = 0;
        Vector3 lastCheck = fpc.transform.position;
        Vector3 pos = fpc.transform.position;
        while (wp < pts.Count && steps < 150000)
        {
            Vector3 to = pts[wp] - pos;
            to.y = 0f;
            if (to.magnitude < 1.0f)
            {
                wp++;
                continue;
            }

            Vector3 dir = to.normalized;
            vy = cc.isGrounded ? -2f : vy - 20f * Dt;
            Vector3 before = pos;
            cc.Move((dir * Speed + Vector3.up * vy) * Dt);
            pos = fpc.transform.position;
            dist += Vector3.Distance(new Vector3(before.x, 0, before.z), new Vector3(pos.x, 0, pos.z));
            steps++;
            if (steps % 10 == 0)
            {
                float d = WaterProbe.Depth(pos, groundMask, waterMask);
                if (d > maxDepth)
                {
                    maxDepth = d;
                    depthAt = pos.x * 1000f + pos.z;
                }
            }

            if (steps % 100 == 0)
            {
                float moved = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(lastCheck.x, lastCheck.z));
                lastCheck = pos;
                still = moved < 1.0f ? still + 1 : 0;
                if (still >= 3)
                {
                    string blocker = "?";
                    if (Physics.SphereCast(pos + Vector3.up * 0.9f, 0.3f, dir, out RaycastHit hit, 1.5f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        blocker = hit.collider.name + " (" + hit.collider.GetType().Name + ") at y " + hit.point.y.ToString("F1") + " ground " + Ground(hit.point.x, hit.point.z).ToString("F1");
                    }

                    return name + ": STUCK at (" + pos.x.ToString("F0") + "," + pos.z.ToString("F0") + ") waypoint " + wp + "/" + pts.Count + " target (" + pts[wp].x.ToString("F0") + "," + pts[wp].z.ToString("F0") + ") blocker " + blocker;
                }
            }
        }

        bool ok = wp >= pts.Count;
        return name + ": " + (ok ? "reached" : "NOT REACHED") + " end (" + pos.x.ToString("F0") + "," + pos.z.ToString("F0") + ") in " + (steps * Dt).ToString("F0") + " s, " + dist.ToString("F0") + " m, deepest water " + maxDepth.ToString("F2") + " m";
    }

    /// Walks the named route: pass, river, coast or free
    public static string Walk(string route)
    {
        var w = ReserveWalkability.Load();
        FirstPersonController fpc = Player();
        if (fpc == null)
        {
            return "no player: host a game first";
        }

        int groundMask = Mask(fpc, "groundMask"), waterMask = Mask(fpc, "waterMask");
        bool wasEnabled = fpc.enabled;
        fpc.enabled = false;
        var sb = new StringBuilder();
        try
        {
            if (route == "pass")
            {
                List<Vector3> pass = Poly("pass", 3);
                sb.AppendLine(Leg("pass trail gate->east abutment", fpc, pass, groundMask, waterMask, true));
                Func<Vector2Int, bool> band = c => { Vector2 p = w.WorldOf(c); return p.y >= 248f && p.y <= 272f && p.x >= 140f && p.x <= 262f; };
                sb.AppendLine(Leg("dam crest east->west (through the spillway)", fpc, Free(w, 252f, 254f, 160f, 259f, band), groundMask, waterMask, true));
            }
            else if (route == "river")
            {
                sb.AppendLine(Leg("river trail gate->ford east bank", fpc, Poly("river", 3), groundMask, waterMask, true));
                var bridge = new List<Vector3> { new Vector3(212f, 0, 143f), new Vector3(205f, 0, 143f), new Vector3(198f, 0, 143f), new Vector3(190f, 0, 143f), new Vector3(187f, 0, 143f) };
                sb.AppendLine(Leg("footbridge east->west (deck at 143)", fpc, bridge.ConvertAll(p => new Vector3(p.x, Ground(p.x, p.z) + 0.1f, p.z)), groundMask, waterMask, true));
                sb.AppendLine(Leg("west bank trail ford->(150,215)", fpc, Poly("westbank", 3), groundMask, waterMask, true));
                var wade = new List<Vector3> { new Vector3(188f, 0, 150f), new Vector3(200.8f, 0, 150f), new Vector3(214f, 0, 150f) };
                sb.AppendLine(Leg("wade across the river at z=150 (not at the ford)", fpc, wade.ConvertAll(p => new Vector3(p.x, Ground(p.x, p.z) + 0.1f, p.z)), groundMask, waterMask, true));
            }
            else if (route == "coast")
            {
                sb.AppendLine(Leg("coast trail gate->beach", fpc, Poly("coast", 3), groundMask, waterMask, true));
                sb.AppendLine(Leg("beach trail east->river mouth", fpc, Poly("beach", 3), groundMask, waterMask, true));
                bool[,] strip = w.Shore(ReserveWalkability.Body.Ocean, 30f);
                Func<Vector2Int, bool> beach = c => strip[c.x, c.y] && w.Ground(c) > 11f;
                sb.AppendLine(Leg("across the river mouth to the west beach", fpc, Free(w, 212f, 118f, 150f, 104f, beach), groundMask, waterMask, true));
                sb.AppendLine(Leg("west beach to the far end", fpc, Free(w, 150f, 104f, 40f, 106f, beach), groundMask, waterMask, true));
            }
            else
            {
                // no trail at all: the shortest walk the rules allow, from the gate
                Vector2 gate = new Vector2(399f, 236f);
                sb.AppendLine(Leg("free: gate -> dam crest east end", fpc, Free(w, gate.x, gate.y, 214f, 259.5f), groundMask, waterMask, true));
                sb.AppendLine(Leg("free: gate -> reservoir north-east arm", fpc, Free(w, gate.x, gate.y, 237f, 333f), groundMask, waterMask, true));
                sb.AppendLine(Leg("free: gate -> beach far west", fpc, Free(w, gate.x, gate.y, 40f, 106f), groundMask, waterMask, true));
                sb.AppendLine(Leg("free: gate -> estuary west bank", fpc, Free(w, gate.x, gate.y, 170f, 101f), groundMask, waterMask, true));
                bool[,] rs = w.Shore(ReserveWalkability.Body.River, 8f);
                Func<Vector2Int, bool> east = c => rs[c.x, c.y] && w.Depth(c, ReserveWalkability.Body.River) <= 0.02f && w.WorldOf(c).y >= 112f && w.WorldOf(c).y <= 262f;
                sb.AppendLine(Leg("free: east river bank dam -> sea", fpc, Free(w, 207f, 250f, 204f, 114f, east), groundMask, waterMask, true));
            }
        }
        finally
        {
            fpc.enabled = wasEnabled;
        }

        return sb.ToString();
    }

    /// Casts from points along each shore with the controller's own bobber flight, and says what the bobber hits first
    public static string Casts()
    {
        var w = ReserveWalkability.Load();
        FishingController fishing = UnityEngine.Object.FindAnyObjectByType<FishingController>();
        if (fishing == null)
        {
            return "no fishing controller: host a game first";
        }

        var so = new SerializedObject(fishing);
        int castMask = so.FindProperty("castMask").FindPropertyRelative("m_Bits").intValue;
        var config = (FishingSO)so.FindProperty("config").objectReferenceValue;
        Terrain terrain = Terrain.activeTerrain;
        var sb = new StringBuilder("gravity " + config.CastGravity + " lift " + config.CastLift + " speeds " + config.MinCastSpeed + ".." + config.MaxCastSpeed + "\n");
        Physics.SyncTransforms();

        foreach (ReserveWalkability.Body body in new[] { ReserveWalkability.Body.Reservoir, ReserveWalkability.Body.River, ReserveWalkability.Body.Ocean })
        {
            int total = 0, landedRight = 0, landedOther = 0, ground = 0, obstruction = 0, sampled = 0;
            var examples = new List<string>();
            var rng = new System.Random(5);
            for (int j = 2; j < w.Size - 2; j++)
            {
                for (int i = 2; i < w.Size - 2; i++)
                {
                    var c = new Vector2Int(i, j);
                    if (!w.IsWalkable(c) || w.Depth(c) > 0.05f || rng.NextDouble() > 0.02)
                    {
                        continue;
                    }

                    // a standing place within a few metres of this body's deeper water
                    Vector2 here = w.WorldOf(c);
                    Vector2 best = Vector2.zero;
                    float bd = 99f;
                    for (int dj = -9; dj <= 9; dj++)
                    {
                        for (int di = -9; di <= 9; di++)
                        {
                            var n = new Vector2Int(i + di, j + dj);
                            if (n.x < 0 || n.y < 0 || n.x >= w.Size || n.y >= w.Size || w.Depth(n, body) < 0.4f)
                            {
                                continue;
                            }

                            float d = Vector2.Distance(here, w.WorldOf(n));
                            if (d < bd)
                            {
                                bd = d;
                                best = w.WorldOf(n);
                            }
                        }
                    }

                    if (bd > 8f || bd < 1f)
                    {
                        continue;
                    }

                    sampled++;
                    Vector2 dir2 = (best - here).normalized;
                    Vector3 flat = new Vector3(dir2.x, 0f, dir2.y);
                    float eye = terrain.SampleHeight(new Vector3(here.x, 0, here.y)) + 1.5f;
                    foreach (float pitch in new[] { 0f, 12f })
                    {
                        foreach (float speed in new[] { 8f, 12f, 17f })
                        {
                            total++;
                            Vector3 pos = new Vector3(here.x, eye, here.y) + flat * 0.7f;
                            Vector3 aim = Quaternion.AngleAxis(-pitch, Vector3.Cross(Vector3.up, flat)) * flat;
                            Vector3 vel = aim * speed + Vector3.up * config.CastLift;
                            string result = "none";
                            for (int step = 0; step < 600; step++)
                            {
                                Vector3 to = pos + vel * 0.02f;
                                vel.y -= config.CastGravity * 0.02f;
                                if (Physics.Linecast(pos, to, out RaycastHit hit, castMask))
                                {
                                    if (hit.collider.TryGetComponent(out WaterBody wb))
                                    {
                                        result = "water:" + wb.Type;
                                    }
                                    else if (hit.collider is TerrainCollider)
                                    {
                                        float g = terrain.SampleHeight(new Vector3(hit.point.x, 0, hit.point.z));
                                        result = hit.point.y > g + 0.5f ? "OBJECT(tree/rock on terrain)@" + hit.point.ToString("F0") : "ground";
                                    }
                                    else
                                    {
                                        result = "OBJECT:" + hit.collider.name + "@" + hit.point.ToString("F0");
                                    }

                                    break;
                                }

                                pos = to;
                                if (pos.y < -20f)
                                {
                                    break;
                                }
                            }

                            string want = "water:" + (body == ReserveWalkability.Body.Reservoir ? WaterType.Lake : body == ReserveWalkability.Body.River ? WaterType.River : WaterType.Ocean);
                            if (result == want)
                            {
                                landedRight++;
                            }
                            else if (result.StartsWith("water:"))
                            {
                                landedOther++;
                            }
                            else if (result == "ground")
                            {
                                ground++;
                            }
                            else
                            {
                                obstruction++;
                                if (examples.Count < 6)
                                {
                                    examples.Add(result + " from " + here.ToString("F0") + " v" + speed + " pitch " + pitch);
                                }
                            }
                        }
                    }
                }
            }

            sb.AppendLine(body + ": " + sampled + " shore spots, " + total + " casts: " + landedRight + " landed in " + body + " water, " + landedOther + " in another water type, " + ground + " hit bare ground first, " + obstruction + " hit a tree/rock/object");
            foreach (string e in examples)
            {
                sb.AppendLine("    " + e);
            }
        }

        return sb.ToString();
    }

    /// Checks that terrain trees and rocks are solid in the physics scene
    public static string Trees()
    {
        Terrain t = Terrain.activeTerrain;
        TerrainData td = t.terrainData;
        var sb = new StringBuilder();
        Physics.SyncTransforms();
        var seen = new HashSet<int>();
        int solid = 0, tested = 0;
        foreach (TreeInstance ti in td.treeInstances)
        {
            if (!seen.Add(ti.prototypeIndex))
            {
                continue;
            }

            GameObject prefab = td.treePrototypes[ti.prototypeIndex].prefab;
            var cap = prefab.GetComponent<CapsuleCollider>();
            if (cap == null)
            {
                sb.AppendLine(prefab.name + ": no collider (bush or small rock) - walks through, by design");
                continue;
            }

            tested++;
            Vector3 p = Vector3.Scale(ti.position, td.size) + t.transform.position;
            float scale = Mathf.Max(ti.widthScale, ti.heightScale);
            Vector3 from = p + new Vector3(-3f, cap.center.y * ti.heightScale, 0f);
            bool hit = Physics.Raycast(from, Vector3.right, out RaycastHit h, 6f, ~0, QueryTriggerInteraction.Ignore);
            float expected = 3f - cap.radius * scale;
            bool ok = hit && Mathf.Abs(h.distance - expected) < 0.35f + cap.radius * scale * 0.5f;
            solid += ok ? 1 : 0;
            sb.AppendLine(prefab.name + ": " + (ok ? "solid" : "NOT SOLID") + (hit ? " hit at " + h.distance.ToString("F2") + " expected ~" + expected.ToString("F2") : " no hit"));
        }

        sb.AppendLine("solid prototypes " + solid + "/" + tested);
        return sb.ToString();
    }
}
