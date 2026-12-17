using System.Collections.Generic;
using System.Linq;
using CatQuarium.Environment.World;
using Unity.AI.Navigation;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Splines;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Splines;

namespace CatQuarium.Editor
{
    /// Makes roads' meshes, and remakes them as their splines or settings change. All of them are remade together, as
    /// each is cut where the others cross it.
    [CustomEditor(typeof(Road))]
    internal class RoadEditor : UnityEditor.Editor
    {
        private const string PartsName = "RoadParts";
        private const string AreaName = "Road";
        private const float PointSpacing = 1f;

        private static bool _queued;

        [InitializeOnLoadMethod]
        private static void Watch()
        {
            Spline.Changed += (spline, knot, change) => QueueRebuild();
            Undo.undoRedoPerformed += QueueRebuild;
        }

        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck())
            {
                QueueRebuild();
            }

            if (GUILayout.Button("Edit spline"))
            {
                UnityEditor.EditorTools.ToolManager.SetActiveContext<SplineToolContext>();
            }

            if (GUILayout.Button("Rebuild all roads"))
            {
                RebuildAll();
            }
        }

        private void OnSceneGUI()
        {
            Transform road = ((Road)target).transform;
            if (!road.hasChanged) return;

            road.hasChanged = false;
            QueueRebuild();
        }

        [MenuItem("GameObject/Cat-Quarium/Road", false, 10)]
        private static void CreateRoad() => Create(RoadKind.Road, "Road", 7f, "Asphalt");

        [MenuItem("GameObject/Cat-Quarium/Path", false, 11)]
        private static void CreatePath() => Create(RoadKind.Path, "Path", 4f, "DirtPath");

        // Starts as a short straight spline in the middle of the Scene view, ready to be dragged out.
        private static void Create(RoadKind kind, string name, float width, string material)
        {
            GameObject created = new GameObject(name, typeof(SplineContainer));
            SceneView view = SceneView.lastActiveSceneView;
            Vector3 position = view != null ? view.pivot : Vector3.zero;
            position.y = GroundAt(position, position.y);
            created.transform.position = position;
            Spline spline = created.GetComponent<SplineContainer>().Spline;
            spline.Add(new BezierKnot(new float3(-10f, 0f, 0f)), TangentMode.AutoSmooth);
            spline.Add(new BezierKnot(new float3(10f, 0f, 0f)), TangentMode.AutoSmooth);

            Road road = created.AddComponent<Road>();
            SerializedObject serialized = new SerializedObject(road);
            serialized.FindProperty("kind").intValue = (int)kind;
            serialized.FindProperty("width").floatValue = width;
            serialized.FindProperty("surface").objectReferenceValue = Load(material);
            serialized.FindProperty("pavement").objectReferenceValue = Load("Pavement");
            serialized.FindProperty("paint").objectReferenceValue = Load("RoadPaint");
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Undo.RegisterCreatedObjectUndo(created, "Create " + name);
            Selection.activeGameObject = created;
            RebuildAll();
        }

        private static Material Load(string name)
        {
            return ContentAssets.Find<Material>(name);
        }

        private static void QueueRebuild()
        {
            if (_queued || EditorApplication.isPlayingOrWillChangePlaymode) return;

            _queued = true;
            EditorApplication.delayCall += () =>
            {
                _queued = false;
                RebuildAll();
            };
        }

        internal static void RebuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Road[] roads = FindObjectsByType<Road>();
            Material kerbTrim = Load("Trim");
            Dictionary<Road, List<RoadLine>> lines = roads.ToDictionary(road => road, Lines);
            foreach (Road road in roads)
            {
                List<RoadLine> others = roads
                    .Where(other => other != road && other.Kind == RoadKind.Road)
                    .SelectMany(other => lines[other])
                    .ToList();
                Rebuild(road, lines[road], others, kerbTrim);
                EditorSceneManager.MarkSceneDirty(road.gameObject.scene);
            }
        }

        private static List<RoadLine> Lines(Road road)
        {
            SplineContainer container = road.GetComponent<SplineContainer>();
            List<RoadLine> lines = new List<RoadLine>();
            foreach (Spline spline in container.Splines)
            {
                if (spline.Count < 2) continue;

                float length = spline.GetLength();
                int count = Mathf.Max(2, Mathf.CeilToInt(length / PointSpacing) + 1);
                Vector3[] points = new Vector3[count];
                for (int i = 0; i < count; i++)
                {
                    float t = spline.ConvertIndexUnit(length * i / (count - 1f), PathIndexUnit.Distance,
                        PathIndexUnit.Normalized);
                    points[i] = road.transform.TransformPoint(spline.EvaluatePosition(t));
                }

                lines.Add(new RoadLine(points, road.Width));
            }

            return lines;
        }

        private static float GroundAt(Vector3 point, float fallback)
        {
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                Vector3 local = point - terrain.transform.position;
                Vector3 size = terrain.terrainData.size;
                if (local.x >= 0f && local.z >= 0f && local.x <= size.x && local.z <= size.z)
                {
                    return terrain.SampleHeight(point) + terrain.transform.position.y;
                }
            }

            return fallback;
        }

        private static void Rebuild(Road road, List<RoadLine> lines, List<RoadLine> others, Material kerbTrim)
        {
            Transform parts = Child(road.transform, PartsName);
            // Strips are worked out in world space, so the holder sits at the origin whatever the road's own transform.
            parts.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Vector3 scale = road.transform.lossyScale;
            parts.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

            float lift = road.HeightOffset;
            System.Func<Vector3, float> ground = road.FollowTerrain
                ? point => GroundAt(point, point.y) + lift
                : point => point.y + lift;
            List<RoadMesh> meshes = new List<RoadMesh>();
            for (int i = 0; i < lines.Count; i++)
            {
                float[] crossings = road.Kind == RoadKind.Road && i == 0 ? road.Crossings : new float[0];
                RoadMesh mesh = new RoadMesh(lines[i], others, ground);
                mesh.AddSurface(road.Kind == RoadKind.Path);
                mesh.AddPavements(road.PavementWidth, road.PavementHeight);
                if (road.Kind == RoadKind.Road)
                {
                    mesh.AddMarkings(road.CentreLine, crossings);
                    mesh.AddRoadAreas(crossings);
                }

                meshes.Add(mesh);
            }

            Fill(road, parts, "Surface", meshes.Select(mesh => mesh.Surface), road.Surface, true);
            Fill(road, parts, "Pavements", meshes.SelectMany(mesh => new[] { mesh.Pavements, mesh.Kerbs }), road.Pavement,
                true);
            Fill(road, parts, "KerbTrim", meshes.Select(mesh => mesh.KerbTrim), kerbTrim, false);
            Fill(road, parts, "Markings", meshes.Select(mesh => mesh.Markings), road.Paint, false);
            PlaceAreas(parts, meshes.SelectMany(mesh => mesh.RoadAreas).ToList(), road.Width);
        }

        private static Transform Child(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) return child;

            child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static void Fill(Road road, Transform parts, string name, IEnumerable<RoadMesh.Strips> strips,
            Material material, bool solid)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            foreach (RoadMesh.Strips strip in strips)
            {
                int first = vertices.Count;
                vertices.AddRange(strip.Vertices);
                uvs.AddRange(strip.Uvs.Count == strip.Vertices.Count
                    ? strip.Uvs
                    : strip.Vertices.Select(vertex => new Vector2(vertex.x, vertex.z)));
                triangles.AddRange(strip.Triangles.Select(index => index + first));
            }

            Transform part = parts.Find(name);
            if (vertices.Count == 0)
            {
                if (part != null)
                {
                    DestroyImmediate(part.gameObject);
                }

                return;
            }

            if (part == null)
            {
                part = Child(parts, name);
                part.gameObject.AddComponent<MeshFilter>();
                part.gameObject.AddComponent<MeshRenderer>();
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
                if (solid)
                {
                    part.gameObject.AddComponent<MeshCollider>();
                }
            }

            MeshFilter filter = part.GetComponent<MeshFilter>();
            // Named for its road, so that a copy of a road gets a mesh of its own instead of redrawing the original's.
            string meshName = $"{name} {road.GetEntityId()}";
            Mesh mesh = filter.sharedMesh;
            if (mesh == null || mesh.name != meshName)
            {
                mesh = new Mesh { name = meshName };
            }

            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (solid)
            {
                MeshCollider collider = part.GetComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
            }
        }

        // Boxes that make the road costly to walk when the NavMesh is baked.
        private static void PlaceAreas(Transform parts, List<(Vector3 From, Vector3 To)> areas, float width)
        {
            NavMeshModifierVolume[] volumes = parts.GetComponentsInChildren<NavMeshModifierVolume>();
            for (int i = areas.Count; i < volumes.Length; i++)
            {
                DestroyImmediate(volumes[i].gameObject);
            }

            int area = NavMesh.GetAreaFromName(AreaName);
            if (areas.Count > 0 && area < 0)
            {
                Debug.LogError($"Add a NavMesh area called {AreaName} in Window > AI > Navigation.");
                return;
            }

            for (int i = 0; i < areas.Count; i++)
            {
                NavMeshModifierVolume volume = i < volumes.Length
                    ? volumes[i]
                    : new GameObject("RoadArea").AddComponent<NavMeshModifierVolume>();
                volume.transform.SetParent(parts, false);
                (Vector3 from, Vector3 to) = areas[i];
                volume.transform.SetPositionAndRotation((from + to) * 0.5f, Quaternion.LookRotation(to - from));
                volume.center = Vector3.zero;
                volume.size = new Vector3(width, 1f, Vector3.Distance(from, to));
                volume.area = area;
            }
        }
    }
}
