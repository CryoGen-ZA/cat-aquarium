using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// Rings around a thing in the world, one for each axis it can be turned on. Drawn on the screen, so nothing in the
    /// tank hides them.
    /// </summary>
    public class Gimbal : VisualElement
    {
        private const int SpinRing = 1;
        private const int Points = 64;
        private const float LineWidth = 3f;
        private const float HeldLineWidth = 6f;
        // How much further off the far half of a ring counts as being, so the near half wins where they overlap.
        private const float FarPenalty = 5f;
        // Red tips forwards and back, green spins, blue rolls sideways.
        private static readonly Color[] Colours =
        {
            new Color(0.95f, 0.28f, 0.25f), new Color(0.35f, 0.85f, 0.3f), new Color(0.3f, 0.6f, 1f)
        };

        private readonly Vector2[,] _rings = new Vector2[3, Points];
        private readonly bool[,] _far = new bool[3, Points];
        private bool _shown;
        private bool _spinOnly;
        private int _held = -1;

        public Gimbal()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0f;
            style.top = 0f;
            style.right = 0f;
            style.bottom = 0f;
            generateVisualContent += Draw;
        }

        /// The axis a ring turns around: 0 for x, 1 for y, 2 for z.
        public static Vector3 Axis(int ring)
        {
            return ring == 0 ? Vector3.right : ring == 1 ? Vector3.up : Vector3.forward;
        }

        /// <summary>
        /// How far a drag turns a ring: only movement along the ring, where it was grabbed, counts.
        /// </summary>
        /// <param name="drag">How far the pointer has moved.</param>
        /// <param name="along">Which way the grabbed point moves on screen as the angle grows.</param>
        /// <param name="degreesPerUnit">Degrees for each unit of movement.</param>
        public static float Angle(Vector2 drag, Vector2 along, float degreesPerUnit)
        {
            return Vector2.Dot(drag, along.normalized) * degreesPerUnit;
        }

        /// <summary>
        /// Puts the rings around a point in the world.
        /// </summary>
        /// <param name="view">The camera looking at it.</param>
        /// <param name="centre">The middle of the rings.</param>
        /// <param name="radius">Their size in metres.</param>
        /// <param name="frame">Which way the axes point.</param>
        /// <param name="held">The ring being dragged, -1 for none.</param>
        /// <param name="spinOnly">Only the ring that spins it, for a thing that has to stay upright.</param>
        public void Show(Camera view, Vector3 centre, float radius, Quaternion frame, int held, bool spinOnly = false)
        {
            if (panel == null) return;

            float depth = view.WorldToViewportPoint(centre).z;
            for (int ring = 0; ring < 3; ring++)
            {
                Vector3 axis = Axis(ring);
                Vector3 start = Axis((ring + 1) % 3) * radius;
                for (int i = 0; i < Points; i++)
                {
                    Vector3 point = centre + frame * (Quaternion.AngleAxis(i * 360f / Points, axis) * start);
                    Vector3 screen = view.WorldToScreenPoint(point);
                    _rings[ring, i] = RuntimePanelUtils.ScreenToPanel(panel,
                        new Vector2(screen.x, Screen.height - screen.y));
                    _far[ring, i] = screen.z > depth + radius * 0.05f;
                }
            }

            _shown = true;
            _held = held;
            _spinOnly = spinOnly;
            MarkDirtyRepaint();
        }

        public void Hide()
        {
            if (!_shown) return;

            _shown = false;
            MarkDirtyRepaint();
        }

        /// <summary>
        /// The ring under a point of the panel.
        /// </summary>
        /// <param name="point">Where the pointer is.</param>
        /// <param name="reach">How near a ring it has to be.</param>
        /// <param name="along">Which way the ring runs there, towards growing angles.</param>
        /// <returns>The ring, or -1 if none is near enough.</returns>
        public int Find(Vector2 point, float reach, out Vector2 along)
        {
            along = default;
            if (!_shown) return -1;

            int found = -1;
            float nearest = float.MaxValue;
            for (int ring = 0; ring < 3; ring++)
            {
                if (!Offers(ring)) continue;

                for (int i = 0; i < Points; i++)
                {
                    float distance = Vector2.Distance(point, _rings[ring, i]);
                    if (distance > reach) continue;

                    float score = distance + (_far[ring, i] ? FarPenalty : 0f);
                    if (score >= nearest) continue;

                    nearest = score;
                    found = ring;
                    along = _rings[ring, (i + 1) % Points] - _rings[ring, (i + Points - 1) % Points];
                }
            }

            return found;
        }

        private bool Offers(int ring)
        {
            return !_spinOnly || ring == SpinRing;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_shown) return;

            Painter2D painter = context.painter2D;
            for (int ring = 0; ring < 3; ring++)
            {
                if (!Offers(ring)) continue;

                painter.lineWidth = ring == _held ? HeldLineWidth : LineWidth;
                for (int i = 0; i < Points; i++)
                {
                    Color colour = Colours[ring];
                    colour.a = _far[ring, i] ? 0.35f : 1f;
                    painter.strokeColor = colour;
                    painter.BeginPath();
                    painter.MoveTo(_rings[ring, i]);
                    painter.LineTo(_rings[ring, (i + 1) % Points]);
                    painter.Stroke();
                }
            }
        }
    }
}
