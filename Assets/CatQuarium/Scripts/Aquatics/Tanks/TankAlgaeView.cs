using UnityEngine;
using UnityEngine.Rendering;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// The green film that grows over a tank's glass: even all over, and stronger the dirtier the tank. It is on both
    /// long sides, each seen only from outside. While someone here scrapes one side, that side shows what is left.
    /// </summary>
    public class TankAlgaeView : MonoBehaviour
    {
        // How solid the film is on a filthy tank.
        private const float Strength = 0.6f;
        // In front of the water, so that the two do not flicker.
        private const float GlassGap = 0.008f;
        private static readonly Color Film = new Color(0.27f, 0.36f, 0.09f);
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        /// One side of the glass, in the world, as seen by someone facing it.
        public readonly struct Pane
        {
            /// The bottom left corner.
            public readonly Vector3 Corner;
            /// Along the bottom and up the side, one unit long.
            public readonly Vector3 Right;
            public readonly Vector3 Up;
            /// Out of the glass, towards the viewer.
            public readonly Vector3 Out;
            public readonly Vector2 Size;
            internal readonly int Side;

            /// <summary>
            /// Where a camera must be to see the whole pane, filling this share of the screen, face on.
            /// </summary>
            /// <param name="headroom">Metres above the pane to keep in view with it.</param>
            public Pose ViewFrom(Camera view, float fill, float headroom = 0f)
            {
                float halfHeight = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float halfWidth = halfHeight * view.aspect;
                float distance = Mathf.Max(Size.x * 0.5f / halfWidth, (Size.y + headroom) * 0.5f / halfHeight) / fill;
                Vector3 focus = Corner + (Right * Size.x + Up * (Size.y + headroom)) * 0.5f;
                return new Pose(focus + Out * distance, Quaternion.LookRotation(-Out, Up));
            }

            internal Pane(Vector3 corner, Vector3 right, Vector3 up, Vector3 outwards, int side)
            {
                Corner = corner;
                Right = right.normalized;
                Up = up.normalized;
                Out = outwards;
                Size = new Vector2(right.magnitude, up.magnitude);
                Side = side;
            }
        }

        [SerializeField] private FishTank tank;
        [Tooltip("The box of water, whose long sides are where the glass is.")]
        [SerializeField] private Renderer water;
        [Tooltip("See-through, unlit and one-sided.")]
        [SerializeField] private Material material;

        private readonly MeshRenderer[] _films = new MeshRenderer[2];
        private MaterialPropertyBlock _properties;
        private AlgaeSheet _sheet;
        private int _scrapedSide = -1;
        private Texture2D _mask;
        private Color32[] _pixels;

        private void OnEnable()
        {
            tank.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            tank.Changed -= Refresh;
        }

        private void OnDestroy()
        {
            StopScraping();
            foreach (MeshRenderer film in _films)
            {
                if (film != null)
                {
                    Destroy(film.GetComponent<MeshFilter>().sharedMesh);
                }
            }
        }

        /// The middle of the water's surface.
        public Vector3 SurfaceMiddle
        {
            get
            {
                Bounds bounds = water.localBounds;
                return water.transform.TransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            }
        }

        /// The side of the glass facing a point.
        public Pane Facing(Vector3 viewer)
        {
            Transform box = water.transform;
            Vector3 middle = box.TransformPoint(water.localBounds.center);
            int side = Vector3.Dot(viewer - middle, box.forward) >= 0f ? 0 : 1;
            Vector3[] corners = Corners(side);
            Vector3 corner = box.TransformPoint(corners[0]);
            return new Pane(corner, box.TransformPoint(corners[3]) - corner, box.TransformPoint(corners[1]) - corner,
                side == 0 ? box.forward : -box.forward, side);
        }

        /// Shows only what is left of a sheet on one side, until <see cref="StopScraping"/>.
        public void Scrape(Pane pane, AlgaeSheet sheet)
        {
            StopScraping();
            _sheet = sheet;
            _scrapedSide = pane.Side;
            _mask = new Texture2D(sheet.Columns, sheet.Rows, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            _pixels = new Color32[sheet.Columns * sheet.Rows];
            Repaint();
        }

        /// Call after the sheet being scraped changes.
        public void Repaint()
        {
            if (_sheet == null) return;

            for (int y = 0; y < _sheet.Rows; y++)
            {
                for (int x = 0; x < _sheet.Columns; x++)
                {
                    _pixels[y * _sheet.Columns + x] = new Color32(255, 255, 255, (byte)(_sheet.At(x, y) * 255f));
                }
            }

            _mask.SetPixels32(_pixels);
            _mask.Apply();
            Refresh();
        }

        /// Makes the film even again.
        public void StopScraping()
        {
            if (_sheet == null) return;

            _sheet = null;
            _scrapedSide = -1;
            Destroy(_mask);
            Refresh();
        }

        private void Refresh()
        {
            float alpha = tank.Dirt * Strength;
            // Not made until needed, so a tank that has never been dirty has nothing extra.
            if (_films[0] == null)
            {
                if (alpha <= 0f) return;

                _films[0] = Build(0);
                _films[1] = Build(1);
            }

            _properties ??= new MaterialPropertyBlock();
            for (int side = 0; side < _films.Length; side++)
            {
                if (_films[side] == null) continue;

                _films[side].enabled = alpha > 0f;
                _properties.SetColor(BaseColour, new Color(Film.r, Film.g, Film.b, alpha));
                _properties.SetTexture(BaseMap, side == _scrapedSide ? _mask : Texture2D.whiteTexture);
                _films[side].SetPropertyBlock(_properties);
            }
        }

        // Bottom left, top left, top right and bottom right in the water's own space, as seen from outside that side.
        private Vector3[] Corners(int side)
        {
            Bounds bounds = water.localBounds;
            float facing = side == 0 ? 1f : -1f;
            float gap = GlassGap / Mathf.Abs(water.transform.lossyScale.z);
            float z = bounds.center.z + facing * (bounds.extents.z + gap);
            float left = bounds.center.x + facing * bounds.extents.x;
            float right = bounds.center.x - facing * bounds.extents.x;
            return new[]
            {
                new Vector3(left, bounds.min.y, z), new Vector3(left, bounds.max.y, z),
                new Vector3(right, bounds.max.y, z), new Vector3(right, bounds.min.y, z)
            };
        }

        private MeshRenderer Build(int side)
        {
            GameObject film = new GameObject("Algae", typeof(MeshFilter), typeof(MeshRenderer));
            film.layer = water.gameObject.layer;
            film.transform.SetParent(water.transform, false);
            film.GetComponent<MeshFilter>().sharedMesh = new Mesh
            {
                vertices = Corners(side),
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            MeshRenderer drawn = film.GetComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            return drawn;
        }
    }
}
