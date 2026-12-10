using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// Shows what is in a display tank: its ground and the paint on it, its pieces and the colour of its lamp.
    public class AquascapeView : MonoBehaviour
    {
        // How far past the ground's surface something still counts as showing.
        private const float GroundSlack = 0.005f;

        [SerializeField] private Aquascape aquascape;
        [SerializeField] private MeshFilter ground;
        [SerializeField] private MeshRenderer groundRenderer;
        [SerializeField] private Light lamp;
        [SerializeField] private CoverSurface cover;

        private readonly List<(AquaPiece data, Transform piece)> _pieces = new List<(AquaPiece, Transform)>();
        // A piece being moved or turned by this player, shown ahead of the host agreeing. Id 0 for none.
        private AquaPiece _held;
        private Mesh _mesh;
        private bool _groundStale;
        private bool _paintStale;

        private void OnEnable()
        {
            aquascape.LooksChanged += ShowLooks;
            aquascape.GroundChanged += OnGroundChanged;
            aquascape.PiecesChanged += ShowPieces;
            aquascape.CoverChanged += OnCoverChanged;
            ShowLooks();
            ShowPieces();
            _groundStale = true;
            _paintStale = true;
        }

        // Once a frame, however many changes arrived.
        private void LateUpdate()
        {
            if (_paintStale)
            {
                _paintStale = false;
                cover.Paint(aquascape.Field, aquascape.Cover, aquascape.Catalog);
            }

            if (!_groundStale) return;

            _groundStale = false;
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "Substrate" };
                _mesh.MarkDynamic();
                ground.sharedMesh = _mesh;
            }

            SubstrateMesh.Build(aquascape.Field, _mesh);
            cover.Shape(aquascape.Field);
            Seat();
        }

        private void OnDisable()
        {
            aquascape.LooksChanged -= ShowLooks;
            aquascape.GroundChanged -= OnGroundChanged;
            aquascape.PiecesChanged -= ShowPieces;
            aquascape.CoverChanged -= OnCoverChanged;
        }

        private void OnDestroy()
        {
            Destroy(_mesh);
        }

        /// <summary>
        /// The piece seen where a ray points: the nearest whose surface it meets, ignoring whatever the ground hides.
        /// Plants are thin, so where no surface is met, the box around a plant will do.
        /// </summary>
        public bool TryPick(Ray ray, out int id)
        {
            Transform floor = aquascape.Floor;
            Ray local = new Ray(floor.InverseTransformPoint(ray.origin), floor.InverseTransformDirection(ray.direction));
            float ground = aquascape.Field.Raycast(local, out Vector3 hit)
                ? Vector3.Distance(local.origin, hit) + GroundSlack
                : float.MaxValue;

            id = 0;
            float nearest = ground;
            int plant = 0;
            float nearestPlant = ground;
            foreach ((AquaPiece data, Transform piece) in _pieces)
            {
                bool isPlant = aquascape.Catalog.Pieces[data.Item].kind == AquaPieceKind.Plant;
                foreach (MeshFilter part in piece.GetComponentsInChildren<MeshFilter>())
                {
                    if (!part.TryGetComponent(out Renderer shape) || !shape.bounds.IntersectRay(ray, out float box))
                    {
                        continue;
                    }

                    if (MeshPick.Raycast(part.sharedMesh, part.transform, ray, out float distance) && distance < nearest)
                    {
                        nearest = distance;
                        id = data.Id;
                    }

                    if (isPlant && box < nearestPlant)
                    {
                        nearestPlant = box;
                        plant = data.Id;
                    }
                }
            }

            if (id == 0)
            {
                id = plant;
            }

            return id != 0;
        }

        /// <summary>
        /// The object that shows a placed piece.
        /// </summary>
        /// <returns>False if it is no longer in the tank.</returns>
        public bool TryGetShape(int id, out Transform shape)
        {
            foreach ((AquaPiece each, Transform piece) in _pieces)
            {
                if (each.Id != id) continue;

                shape = piece;
                return true;
            }

            shape = null;
            return false;
        }

        /// <summary>
        /// A placed piece as it is shown, with the middle it turns about and how far it reaches from there.
        /// </summary>
        /// <returns>False if it is no longer in the tank.</returns>
        public bool TryGet(int id, out AquaPiece data, out Vector3 centre, out float radius)
        {
            foreach ((AquaPiece each, Transform piece) in _pieces)
            {
                if (each.Id != id) continue;

                data = AsShown(each);
                Bounds shape = ShapeOf(piece);
                float height = aquascape.Field.HeightAt(new Vector2(data.X, data.Z)) + shape.center.y * data.Size;
                centre = aquascape.Floor.TransformPoint(new Vector3(data.X, height, data.Z));
                radius = shape.extents.magnitude * data.Size;
                return true;
            }

            data = default;
            centre = default;
            radius = 0f;
            return false;
        }

        /// Shows a piece where and how this player has it, until <see cref="LetGo"/>.
        public void Hold(AquaPiece piece)
        {
            _held = piece;
            Seat();
        }

        public void LetGo()
        {
            if (_held.Id == 0) return;

            _held = default;
            Seat();
        }

        private AquaPiece AsShown(AquaPiece piece)
        {
            return piece.Id == _held.Id ? _held : piece;
        }

        /// <summary>
        /// Stands a piece on the ground, turned about the point halfway up its shape, so that tipping it over leaves it
        /// where it was.
        /// </summary>
        /// <param name="piece">A child of the tank's floor.</param>
        /// <param name="point">Where on the floor.</param>
        /// <param name="ground">The height of the ground there.</param>
        /// <param name="rotation">How it is turned.</param>
        /// <param name="size">Its scale.</param>
        public static void Stand(Transform piece, Vector2 point, float ground, Quaternion rotation, float size)
        {
            Vector3 middle = new Vector3(0f, ShapeOf(piece).center.y * size, 0f);
            piece.localRotation = rotation;
            piece.localScale = Vector3.one * size;
            piece.localPosition = new Vector3(point.x, ground, point.y) + middle - rotation * middle;
        }

        private static Bounds ShapeOf(Transform piece)
        {
            MeshFilter shape = piece.GetComponentInChildren<MeshFilter>(true);
            return shape != null ? shape.sharedMesh.bounds : default;
        }

        private void OnGroundChanged()
        {
            _groundStale = true;
        }

        private void OnCoverChanged()
        {
            _paintStale = true;
        }

        private void ShowLooks()
        {
            AquascapeCatalogSO catalog = aquascape.Catalog;
            groundRenderer.sharedMaterial = catalog.Substrates[aquascape.Substrate].material;
            AquaLightChoice choice = catalog.Lights[aquascape.Lamp];
            lamp.color = choice.colour;
            lamp.intensity = choice.intensity;
            lamp.enabled = choice.intensity > 0f;
        }

        // Pieces already shown are kept, as one being turned changes many times a second.
        private void ShowPieces()
        {
            List<(AquaPiece data, Transform piece)> before = new List<(AquaPiece, Transform)>(_pieces);
            _pieces.Clear();
            for (int i = 0; i < aquascape.PieceCount; i++)
            {
                AquaPiece data = aquascape.GetPiece(i);
                int old = before.FindIndex(each => each.data.Id == data.Id && each.data.Item == data.Item
                    && each.data.Variant == data.Variant);
                Transform shown;
                if (old >= 0)
                {
                    shown = before[old].piece;
                    before.RemoveAt(old);
                }
                else
                {
                    GameObject look = aquascape.Catalog.Pieces[data.Item].Look(data.Variant);
                    shown = Instantiate(look, aquascape.Floor).transform;
                }

                _pieces.Add((data, shown));
            }

            foreach ((_, Transform piece) in before)
            {
                // Hidden at once: destroying waits for the end of the frame.
                piece.gameObject.SetActive(false);
                Destroy(piece.gameObject);
            }

            Seat();
        }

        // Stands every piece on the ground under it.
        private void Seat()
        {
            foreach ((AquaPiece synced, Transform piece) in _pieces)
            {
                AquaPiece data = AsShown(synced);
                Vector2 point = new Vector2(data.X, data.Z);
                Stand(piece, point, aquascape.Field.HeightAt(point), data.Rotation, data.Size);
            }
        }
    }
}
