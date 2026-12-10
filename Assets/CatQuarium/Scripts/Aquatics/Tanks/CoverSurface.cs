using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// Shows the moss and grass painted on a substrate: a skin just above the ground, with a texture that is clear
    /// wherever nothing is painted.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class CoverSurface : MonoBehaviour
    {
        // Metres of floor to one pixel.
        private const float PixelSize = 0.005f;
        private const float Lift = 0.0015f;
        // Pixels across a clump, which is what gives painted edges their ragged shape.
        private const float ClumpSize = 3.5f;
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        private Mesh _mesh;
        private Texture2D _texture;
        private Color32[] _pixels;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _properties;

        private void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _renderer.enabled = false;
        }

        private void OnDestroy()
        {
            Destroy(_mesh);
            Destroy(_texture);
        }

        /// Follows the shape of the ground.
        public void Shape(SubstrateField field)
        {
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "Substrate Cover" };
                _mesh.MarkDynamic();
                GetComponent<MeshFilter>().sharedMesh = _mesh;
            }

            SubstrateMesh.BuildSurface(field, _mesh, Lift);
        }

        /// Redraws what is painted.
        public void Paint(SubstrateField field, SubstrateCover cover, AquascapeCatalogSO catalog)
        {
            _renderer.enabled = !cover.IsBare;
            if (!_renderer.enabled) return;

            if (_texture == null)
            {
                int width = Mathf.RoundToInt(field.Size.x / PixelSize);
                int height = Mathf.RoundToInt(field.Size.y / PixelSize);
                _texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    name = "Substrate Cover",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Point
                };
                _pixels = new Color32[width * height];
                _properties = new MaterialPropertyBlock();
                _properties.SetTexture(BaseMap, _texture);
            }

            for (int y = 0; y < _texture.height; y++)
            {
                for (int x = 0; x < _texture.width; x++)
                {
                    Vector2 point = new Vector2(((x + 0.5f) / _texture.width - 0.5f) * field.Size.x,
                        ((y + 0.5f) / _texture.height - 0.5f) * field.Size.y);
                    _pixels[y * _texture.width + x] = Pixel(x, y, point, cover, catalog);
                }
            }

            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
            _renderer.SetPropertyBlock(_properties);
        }

        private static Color32 Pixel(int x, int y, Vector2 point, SubstrateCover cover, AquascapeCatalogSO catalog)
        {
            float moss = cover.AmountAt(point, CoverKind.Moss);
            float grass = cover.AmountAt(point, CoverKind.Grass);
            bool isGrass = grass > moss;
            float amount = Mathf.Max(moss, grass);
            // The noise is fixed to the floor, so paint does not crawl as more is added.
            float threshold = Mathf.Lerp(Mathf.PerlinNoise(x / ClumpSize, y / ClumpSize), Hash(x, y), 0.35f);
            if (amount <= Mathf.Lerp(0.08f, 0.8f, threshold)) return default;

            // Moss is mottled in round clumps; grass in short streaks.
            float shade = isGrass
                ? Mathf.Lerp(0.65f, 1.3f, Hash(x, y / 4 + 977))
                : Mathf.Lerp(0.7f, 1.25f, Hash(x / 2 + 331, y / 2));
            Color colour = (isGrass ? catalog.GrassColour : catalog.MossColour) * shade;
            colour.a = 1f;
            return colour;
        }

        // A number from 0 to 1 that is always the same for the same pixel.
        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint mixed = (uint)(x * 374761393 + y * 668265263);
                mixed = (mixed ^ (mixed >> 13)) * 1274126177u;
                return (mixed ^ (mixed >> 16)) % 1000u / 999f;
            }
        }
    }
}
