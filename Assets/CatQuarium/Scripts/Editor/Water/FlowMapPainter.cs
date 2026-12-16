using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Editor.Water
{
    /// Scene-view brush for the reserve flow map. Drag over the water to push the current in the direction of the
    /// stroke, or switch the brush to change speed, add and remove foam, smooth or clear the flow. The water materials
    /// update live; the PNG is written when the mouse is released.
    public class FlowMapPainter : EditorWindow
    {
        private enum Brush
        {
            Direction,
            Speed,
            FoamAdd,
            FoamRemove,
            Smooth,
            Clear
        }

        private const int MaxUndo = 12;

        private Brush _brush = Brush.Direction;
        private float _radius = 8f;
        private float _strength = 0.5f;
        private float _speed = 0.5f;
        private bool _showArrows = true;
        private Color32[] _pixels;
        private Texture2D _texture;
        private readonly List<Color32[]> _undo = new List<Color32[]>();
        private bool _stroking;
        private bool _dirty;
        private Vector2 _lastWorld;
        private Vector2 _strokeDir;

        [MenuItem("Cat-Quarium/Water/Flow Map Painter")]
        private static void Open()
        {
            var w = GetWindow<FlowMapPainter>("Flow Map Painter");
            w.minSize = new Vector2(280f, 260f);
        }

        private void OnEnable()
        {
            SceneView.duringSceneGui += OnScene;
            Reload();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnScene;
            if (_dirty)
            {
                Save();
            }
        }

        private void Reload()
        {
            _pixels = FlowMapAsset.Load();
            _texture = AssetDatabase.LoadAssetAtPath<Texture2D>(FlowMapAsset.Path);
            _undo.Clear();
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Hold the left mouse button over the water in the Scene view and drag. Alt orbits as usual.", MessageType.Info);
            if (_texture == null)
            {
                EditorGUILayout.HelpBox("There is no flow map yet. Bake one from the flow splines first.", MessageType.Warning);
            }

            _brush = (Brush)EditorGUILayout.EnumPopup("Brush", _brush);
            _radius = EditorGUILayout.Slider("Radius (m)", _radius, 1f, 40f);
            _strength = EditorGUILayout.Slider("Strength", _strength, 0.02f, 1f);
            if (_brush == Brush.Direction || _brush == Brush.Speed)
            {
                _speed = EditorGUILayout.Slider("Speed", _speed, 0f, 1f);
            }

            _showArrows = EditorGUILayout.Toggle("Show flow arrows", _showArrows);
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Undo stroke") && _undo.Count > 0)
                {
                    _pixels = _undo[_undo.Count - 1];
                    _undo.RemoveAt(_undo.Count - 1);
                    Apply(true);
                }

                if (GUILayout.Button("Reload from disk"))
                {
                    Reload();
                    SceneView.RepaintAll();
                }
            }

            if (GUILayout.Button("Rebake from splines (discards painting)"))
            {
                FlowMapBaker.Bake();
                Reload();
                SceneView.RepaintAll();
            }
        }

        private void OnScene(SceneView view)
        {
            if (_pixels == null || _texture == null)
            {
                return;
            }

            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            if (_showArrows)
            {
                DrawArrows(view);
            }

            if (!RaycastWorld(e.mousePosition, out Vector3 hit))
            {
                return;
            }

            Handles.color = new Color(0.2f, 0.9f, 1f, 0.9f);
            Handles.DrawWireDisc(hit, Vector3.up, _radius);
            if (_brush == Brush.Direction && _strokeDir.sqrMagnitude > 0.01f)
            {
                Handles.DrawLine(hit, hit + new Vector3(_strokeDir.x, 0f, _strokeDir.y) * _radius);
            }

            if (e.alt || e.button != 0)
            {
                return;
            }

            switch (e.type)
            {
                case EventType.Layout:
                    HandleUtility.AddDefaultControl(id);
                    break;
                case EventType.MouseDown:
                    _stroking = true;
                    _undo.Add((Color32[])_pixels.Clone());
                    if (_undo.Count > MaxUndo)
                    {
                        _undo.RemoveAt(0);
                    }

                    _lastWorld = new Vector2(hit.x, hit.z);
                    _strokeDir = Vector2.zero;
                    Paint(_lastWorld, Vector2.zero);
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (_stroking)
                    {
                        var now = new Vector2(hit.x, hit.z);
                        Vector2 delta = now - _lastWorld;
                        if (delta.magnitude > 0.5f)
                        {
                            _strokeDir = Vector2.Lerp(_strokeDir, delta.normalized, _strokeDir == Vector2.zero ? 1f : 0.35f).normalized;
                            Paint(now, _strokeDir);
                            _lastWorld = now;
                        }

                        e.Use();
                    }

                    break;
                case EventType.MouseUp:
                    if (_stroking)
                    {
                        _stroking = false;
                        Save();
                        e.Use();
                    }

                    break;
            }

            view.Repaint();
        }

        private static bool RaycastWorld(Vector2 mouse, out Vector3 hit)
        {
            var ray = HandleUtility.GUIPointToWorldRay(mouse);
            if (Physics.Raycast(ray, out var h, 2000f, ~0, QueryTriggerInteraction.Ignore))
            {
                hit = h.point;
                return true;
            }

            var plane = new Plane(Vector3.up, new Vector3(0f, 14f, 0f));
            if (plane.Raycast(ray, out float dist))
            {
                hit = ray.GetPoint(dist);
                return true;
            }

            hit = default;
            return false;
        }

        private void Paint(Vector2 world, Vector2 dir)
        {
            int res = FlowMapCodec.Resolution;
            float pxSize = FlowMapCodec.WorldSize / res;
            int r = Mathf.CeilToInt(_radius / pxSize);
            Vector2 c = FlowMapCodec.WorldToPixel(world);
            int cx = Mathf.RoundToInt(c.x), cy = Mathf.RoundToInt(c.y);
            Color32[] source = _brush == Brush.Smooth ? (Color32[])_pixels.Clone() : _pixels;
            for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(res - 1, cy + r); y++)
            {
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(res - 1, cx + r); x++)
                {
                    Vector2 w = FlowMapCodec.PixelToWorld(x, y);
                    float d = (w - world).magnitude / _radius;
                    if (d >= 1f)
                    {
                        continue;
                    }

                    float k = (1f - d * d) * (1f - d * d) * _strength;
                    int i = y * res + x;
                    Vector2 f = FlowMapCodec.DecodeFlow(_pixels[i]);
                    float foam = FlowMapCodec.DecodeFoam(_pixels[i]);
                    switch (_brush)
                    {
                        case Brush.Direction:
                            if (dir != Vector2.zero)
                            {
                                f = Vector2.Lerp(f, dir * _speed, k);
                            }

                            break;
                        case Brush.Speed:
                            if (f.sqrMagnitude > 1e-4f)
                            {
                                f = Vector2.Lerp(f, f.normalized * _speed, k);
                            }

                            break;
                        case Brush.FoamAdd:
                            foam = Mathf.Clamp01(foam + k * 0.6f);
                            break;
                        case Brush.FoamRemove:
                            foam = Mathf.Clamp01(foam - k * 0.6f);
                            break;
                        case Brush.Smooth:
                            Vector2 avg = Vector2.zero;
                            float favg = 0f;
                            int cnt = 0;
                            for (int oy = -2; oy <= 2; oy++)
                            {
                                for (int ox = -2; ox <= 2; ox++)
                                {
                                    int xx = Mathf.Clamp(x + ox, 0, res - 1), yy = Mathf.Clamp(y + oy, 0, res - 1);
                                    avg += FlowMapCodec.DecodeFlow(source[yy * res + xx]);
                                    favg += FlowMapCodec.DecodeFoam(source[yy * res + xx]);
                                    cnt++;
                                }
                            }

                            f = Vector2.Lerp(f, avg / cnt, k);
                            foam = Mathf.Lerp(foam, favg / cnt, k);
                            break;
                        case Brush.Clear:
                            f = Vector2.Lerp(f, Vector2.zero, k);
                            break;
                    }

                    _pixels[i] = FlowMapCodec.Encode(f, foam);
                }
            }

            Apply(false);
        }

        private void Apply(bool save)
        {
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
            _dirty = !save;
            if (save)
            {
                Save();
            }

            SceneView.RepaintAll();
        }

        private void Save()
        {
            if (_pixels == null)
            {
                return;
            }

            _texture = FlowMapAsset.Save(_pixels);
            _dirty = false;
        }

        private void DrawArrows(SceneView view)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            Vector3 focus = view.pivot;
            const float spacing = 5f;
            const float range = 70f;
            int res = FlowMapCodec.Resolution;
            Handles.color = new Color(1f, 1f, 1f, 0.85f);
            for (float z = Mathf.Floor((focus.z - range) / spacing) * spacing; z <= focus.z + range; z += spacing)
            {
                for (float x = Mathf.Floor((focus.x - range) / spacing) * spacing; x <= focus.x + range; x += spacing)
                {
                    if (x < 0f || z < 0f || x >= FlowMapCodec.WorldSize || z >= FlowMapCodec.WorldSize)
                    {
                        continue;
                    }

                    Vector2 p = FlowMapCodec.WorldToPixel(new Vector2(x, z));
                    int ix = Mathf.Clamp(Mathf.RoundToInt(p.x), 0, res - 1), iy = Mathf.Clamp(Mathf.RoundToInt(p.y), 0, res - 1);
                    Vector2 f = FlowMapCodec.DecodeFlow(_pixels[iy * res + ix]);
                    if (f.sqrMagnitude < 0.0004f)
                    {
                        continue;
                    }

                    if (!Physics.Raycast(new Vector3(x, 100f, z), Vector3.down, out var hit, 200f, 1 << 4, QueryTriggerInteraction.Collide))
                    {
                        continue;
                    }

                    Vector3 a = hit.point + Vector3.up * 0.15f;
                    Vector3 d = new Vector3(f.x, 0f, f.y) * (spacing * 0.9f);
                    Vector3 b = a + d;
                    Vector3 side = Vector3.Cross(Vector3.up, d.normalized) * (d.magnitude * 0.22f);
                    Handles.DrawLine(a, b);
                    Handles.DrawLine(b, b - d * 0.3f + side);
                    Handles.DrawLine(b, b - d * 0.3f - side);
                }
            }
        }
    }
}
