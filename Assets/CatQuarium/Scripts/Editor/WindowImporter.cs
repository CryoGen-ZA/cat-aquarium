using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Editor
{
    /// Gives each opaque window a single lighting choice, even on models without texture coordinates.
    internal sealed class WindowImporter : AssetPostprocessor
    {
        private const string Buildings = "Assets/CatQuarium/Content/Environment/World/Buildings/";

        // The widest divider on the doors is 22 cm. Neighbouring windows are further apart.
        private const float FrameGap = 0.25f;

        private void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.StartsWith(Buildings, System.StringComparison.Ordinal)) return;

            foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (!material || !material.HasProperty("_Finish") || material.GetFloat("_Finish") != 5f) continue;

                    EncodeWindows(mesh, i, renderer.localToWorldMatrix);
                }
            }
        }

        private static void EncodeWindows(Mesh mesh, int submesh, Matrix4x4 toMetres)
        {
            Vector3[] positions = mesh.vertices;
            int[] indices = mesh.GetTriangles(submesh);
            var windows = new List<(Bounds Bounds, List<int> Vertices)>();

            // Group neighbouring panes across frame dividers, including sidelights and garage doors.
            // Bounds also join the front and sides of a pane when hard normals split its vertices.
            for (int i = 0; i < indices.Length; i += 3)
            {
                var bounds = new Bounds(toMetres.MultiplyPoint3x4(positions[indices[i]]), Vector3.zero);
                bounds.Encapsulate(toMetres.MultiplyPoint3x4(positions[indices[i + 1]]));
                bounds.Encapsulate(toMetres.MultiplyPoint3x4(positions[indices[i + 2]]));
                bounds.Expand(FrameGap);
                int first = -1;
                for (int j = 0; j < windows.Count; j++)
                {
                    if (!windows[j].Bounds.Intersects(bounds)) continue;

                    bounds.Encapsulate(windows[j].Bounds);
                    if (first < 0)
                    {
                        first = j;
                        continue;
                    }

                    windows[first].Vertices.AddRange(windows[j].Vertices);
                    windows.RemoveAt(j--);
                }

                if (first < 0)
                {
                    first = windows.Count;
                    windows.Add((bounds, new List<int>()));
                }
                var vertices = windows[first].Vertices;
                vertices.Add(indices[i]);
                vertices.Add(indices[i + 1]);
                vertices.Add(indices[i + 2]);
                windows[first] = (bounds, vertices);
            }

            Vector2[] uv = mesh.uv;
            if (uv.Length == 0)
            {
                uv = new Vector2[mesh.vertexCount];
            }
            for (int i = 0; i < windows.Count; i++)
            {
                var (bounds, vertices) = windows[i];
                bounds.Expand(-FrameGap);
                foreach (int index in vertices)
                {
                    float height = toMetres.MultiplyPoint3x4(positions[index]).y;
                    uv[index] = new Vector2(i + 1, Mathf.InverseLerp(bounds.min.y, bounds.max.y, height));
                }
            }
            mesh.uv = uv;
        }
    }
}
