using UnityEngine;
using UnityEngine.Rendering;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// A thin line around something, seen by one camera for one frame. Nothing is added to the thing outlined.
    /// </summary>
    public static class SelectionOutline
    {
        private const int Directions = 8;

        private static readonly int ColourId = Shader.PropertyToID("_Colour");
        private static readonly int OffsetId = Shader.PropertyToID("_Offset");
        private static MaterialPropertyBlock _properties;

        /// <summary>
        /// Outlines every mesh under a transform as one shape. Call each frame the line should show.
        /// </summary>
        public static void Draw(Transform target, AquascapeCatalogSO catalog, Camera camera)
        {
            _properties ??= new MaterialPropertyBlock();
            _properties.SetColor(ColourId, catalog.OutlineColour);
            MeshFilter[] parts = target.GetComponentsInChildren<MeshFilter>();

            // Every part is marked before any line is drawn, so that no line crosses another part.
            _properties.SetVector(OffsetId, Vector4.zero);
            Render(parts, catalog.OutlineMask, camera);
            for (int i = 0; i < Directions; i++)
            {
                float angle = i * Mathf.PI * 2f / Directions;
                _properties.SetVector(OffsetId,
                    new Vector4(Mathf.Cos(angle), Mathf.Sin(angle)) * catalog.OutlineWidth);
                Render(parts, catalog.OutlineLine, camera);
            }
        }

        private static void Render(MeshFilter[] parts, Material material, Camera camera)
        {
            RenderParams settings = new RenderParams(material)
            {
                camera = camera,
                matProps = _properties,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false
            };
            foreach (MeshFilter part in parts)
            {
                Mesh mesh = part.sharedMesh;
                for (int i = 0; i < mesh.subMeshCount; i++)
                {
                    Graphics.RenderMesh(settings, mesh, i, part.transform.localToWorldMatrix);
                }
            }
        }
    }
}
