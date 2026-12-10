using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatQuarium.Shop.Building
{
    /// <summary>
    /// A see-through copy of what is about to be placed, coloured by whether it may go there, with an arrow along its
    /// forward direction.
    /// </summary>
    /// <remarks>Only the meshes of an item's prefab are copied: no colliders, scripts or networking.</remarks>
    public class PlacementPreview : MonoBehaviour
    {
        private const float ArrowGap = 0.35f;
        private const float ArrowLift = 0.02f;

        [SerializeField] private Material allowedMaterial;
        [SerializeField] private Material refusedMaterial;
        [SerializeField] private MeshRenderer arrow;

        private readonly Dictionary<PlaceableSO, Ghost> _ghosts = new Dictionary<PlaceableSO, Ghost>();
        private Ghost _shown;

        /// <summary>
        /// Shows an item where it would go.
        /// </summary>
        /// <param name="item">What would be placed.</param>
        /// <param name="position">Where the middle of its base would be.</param>
        /// <param name="rotation">How it would be turned.</param>
        /// <param name="allowed">Whether it may go there.</param>
        /// <param name="showArrow">Whether to point out which way it faces.</param>
        public void Show(PlaceableSO item, Vector3 position, Quaternion rotation, bool allowed, bool showArrow)
        {
            if (!_ghosts.TryGetValue(item, out Ghost ghost))
            {
                ghost = new Ghost(item.Prefab.transform, transform);
                _ghosts.Add(item, ghost);
            }

            if (ghost != _shown)
            {
                _shown?.Root.SetActive(false);
                ghost.Root.SetActive(true);
                _shown = ghost;
            }

            Material material = allowed ? allowedMaterial : refusedMaterial;
            ghost.Paint(material);
            arrow.sharedMaterial = material;
            arrow.transform.localPosition = new Vector3(0f, ArrowLift, item.Size.z * 0.5f + ArrowGap);
            arrow.gameObject.SetActive(showArrow);

            transform.SetPositionAndRotation(position, rotation);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private class Ghost
        {
            private readonly List<MeshRenderer> _renderers = new List<MeshRenderer>();
            private Material _material;

            public Ghost(Transform prefab, Transform parent)
            {
                Root = Copy(prefab, parent).gameObject;
                Root.transform.localPosition = Vector3.zero;
                Root.transform.localRotation = Quaternion.identity;
                Root.SetActive(false);
            }

            public GameObject Root { get; }

            public void Paint(Material material)
            {
                if (material == _material) return;

                _material = material;
                foreach (MeshRenderer part in _renderers)
                {
                    Material[] materials = part.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materials[i] = material;
                    }

                    part.sharedMaterials = materials;
                }
            }

            // Parts the prefab keeps switched off are left out.
            private Transform Copy(Transform source, Transform parent)
            {
                Transform copy = new GameObject(source.name).transform;
                copy.SetParent(parent, false);
                copy.localPosition = source.localPosition;
                copy.localRotation = source.localRotation;
                copy.localScale = source.localScale;

                if (source.TryGetComponent(out MeshFilter mesh) && source.TryGetComponent(out MeshRenderer original))
                {
                    copy.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                    MeshRenderer part = copy.gameObject.AddComponent<MeshRenderer>();
                    part.sharedMaterials = original.sharedMaterials;
                    part.shadowCastingMode = ShadowCastingMode.Off;
                    _renderers.Add(part);
                }

                foreach (Transform child in source)
                {
                    if (child.gameObject.activeSelf)
                    {
                        Copy(child, copy);
                    }
                }

                return copy;
            }
        }
    }
}
