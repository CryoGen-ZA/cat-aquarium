using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Editor
{
    public static class MeshLodAudit
    {
        [MenuItem("Cat-Quarium/Audit Imported Mesh LODs")]
        public static void Run()
        {
            var report = new StringBuilder("Model\tMesh\tGeneration enabled\tTriangles per level (nearest first)\n");
            int total = 0, reduced = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(asset is Mesh mesh)) continue;
                    report.Append($"{path}\t{mesh.name}\t{importer.generateMeshLods}");
                    long original = 0;
                    for (int level = 0; level < mesh.lodCount; level++)
                    {
                        long indices = 0;
                        for (int part = 0; part < mesh.subMeshCount; part++)
                            indices += mesh.GetIndexCount(part, level);
                        report.Append($"\t{indices / 3}");
                        if (level == 0) original = indices;
                        else if (level == mesh.lodCount - 1 && indices > 0 && indices < original) reduced++;
                    }
                    report.AppendLine();
                    total++;
                }
            }
            const string output = "Library/ImportedMeshLODs.tsv";
            File.WriteAllText(output, report.ToString());
            Debug.Log($"Found {reduced} of {total} meshes with reduced internal LODs. Separate prefab LODGroups are excluded from the reduced count. See {output}.");
        }
    }
}
