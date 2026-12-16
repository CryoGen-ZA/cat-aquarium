using System;
using System.IO;
using UnityEngine;

/// Writes the terrain's heightmap and splat map to raw files so the reserve builder can always start from the same
/// original data. Refuses to overwrite an existing snapshot.
public static class ReserveSnapshot
{
    private const string Dir = "/tmp/claude-1000/s/299732456749/scratchpad/snap/";

    public static string Run()
    {
        Directory.CreateDirectory(Dir);
        if (File.Exists(Dir + "heights.f32"))
        {
            return "snapshot already exists";
        }

        var td = Terrain.activeTerrain.terrainData;
        int res = td.heightmapResolution;
        var h = td.GetHeights(0, 0, res, res);
        var hb = new byte[res * res * 4];
        Buffer.BlockCopy(h, 0, hb, 0, hb.Length);
        File.WriteAllBytes(Dir + "heights.f32", hb);

        int a = td.alphamapResolution;
        var s = td.GetAlphamaps(0, 0, a, a);
        var sb = new byte[a * a * td.alphamapLayers * 4];
        Buffer.BlockCopy(s, 0, sb, 0, sb.Length);
        File.WriteAllBytes(Dir + "alpha.f32", sb);
        File.WriteAllText(Dir + "info.txt", res + " " + a + " " + td.alphamapLayers + " " + td.size);
        return "saved " + res + " " + a + " layers " + td.alphamapLayers;
    }
}
