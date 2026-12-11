using UnityEngine;
using UnityEngine.Rendering;

namespace CatQuarium.Aquatics.Fishing
{
    /// <summary>
    /// Makes a stand-in fish look like a species. The stand-in is a few plain shapes, which are tinted, or swapped for
    /// the species' own model if it has one.
    /// </summary>
    public static class FishLook
    {
        /// The child holding a species' model, once one has been shown.
        public const string ModelName = "Model";
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");

        /// <summary>
        /// Dresses a stand-in.
        /// </summary>
        /// <param name="fish">The object holding the plain shapes as its children.</param>
        /// <param name="species">What it should look like.</param>
        /// <param name="mutated">Whether it has the rare colour.</param>
        /// <param name="modelLength">How long to make a model, in the stand-in's own units.</param>
        /// <param name="block">Scratch space for the tint.</param>
        public static void Dress(Transform fish, FishSO species, bool mutated, float modelLength,
            MaterialPropertyBlock block)
        {
            bool modelled = species.HasModel;
            Transform model = fish.Find(ModelName);
            if (model == null && modelled)
            {
                model = CreateModel(fish);
            }

            foreach (Transform part in fish)
            {
                part.gameObject.SetActive((part == model) == modelled);
            }

            if (modelled)
            {
                model.localScale = Vector3.one * modelLength;
                model.GetComponent<MeshFilter>().sharedMesh = species.Model;
                model.GetComponent<MeshRenderer>().sharedMaterial = species.ModelMaterial;
            }

            // A model has its colours painted on, so only a mutant is tinted.
            Color plain = modelled ? Color.white : species.Colour;
            block.SetColor(BaseColour, mutated ? species.MutantColour : plain);
            foreach (Renderer part in fish.GetComponentsInChildren<Renderer>(true))
            {
                part.SetPropertyBlock(block);
            }
        }

        private static Transform CreateModel(Transform fish)
        {
            GameObject model = new GameObject(ModelName, typeof(MeshFilter), typeof(MeshRenderer));
            model.layer = fish.gameObject.layer;
            model.transform.SetParent(fish, false);
            model.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return model.transform;
        }
    }
}
