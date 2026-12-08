using System.Collections.Generic;
using CatQuarium.Equipment;
using UnityEngine;

namespace CatQuarium.Cleaning
{
    /// How customers dirty the shop floor, how it is cleaned and what dirt does.
    [CreateAssetMenu(menuName = "Cat-Quarium/Dirt", fileName = "Dirt")]
    public class DirtSO : ScriptableObject
    {
        [Header("Tracking in")]
        [Tooltip("Metres a customer walks indoors between chances to leave dirt.")]
        [SerializeField, Min(0.1f)] private float stepMetres = 2f;
        [SerializeField, Range(0f, 1f)] private float spotChance = 0.2f;
        [Tooltip("Dirt landing this close to a patch adds to it instead.")]
        [SerializeField, Min(0f)] private float mergeDistance = 0.5f;
        [SerializeField, Min(1)] private int mostPerSpot = 3;
        [SerializeField, Min(1)] private int mostSpots = 40;
        [SerializeField] private Color colour = new Color(0.24f, 0.18f, 0.1f, 0.9f);

        [Header("Effects (total dirt, counting layers in the same patch)")]
        [SerializeField, Min(1)] private int dirtyAt = 10;
        [SerializeField, Min(1)] private int filthyAt = 20;
        [Tooltip("What is left of a customer's patience in a dirty shop.")]
        [SerializeField, Range(0.1f, 1f)] private float dirtyPatience = 0.6f;

        [Header("Cleaning")]
        [SerializeField, Min(0.1f)] private float mopSeconds = 1.5f;
        [Tooltip("The tool that cleans. Assigned by the scene builder.")]
        [SerializeField] private EquipmentSO mop;

        public float StepMetres => stepMetres;
        public float SpotChance => spotChance;
        public float MergeDistance => mergeDistance;
        public int MostPerSpot => mostPerSpot;
        public int MostSpots => mostSpots;
        public Color Colour => colour;
        public float DirtyPatience => dirtyPatience;
        public float MopSeconds => mopSeconds;
        public EquipmentSO Mop => mop;

        /// How dirty a floor with this much on it is.
        public DirtLevel LevelOf(int total)
        {
            if (total >= filthyAt) return DirtLevel.Filthy;

            return total >= dirtyAt ? DirtLevel.Dirty : DirtLevel.Clean;
        }

        /// The first patch within a distance of a point, or -1.
        public static int IndexNear(IReadOnlyList<DirtSpotData> spots, Vector3 point, float distance)
        {
            for (int i = 0; i < spots.Count; i++)
            {
                if ((spots[i].Position - point).sqrMagnitude <= distance * distance) return i;
            }

            return -1;
        }

        /// <summary>
        /// Whether a point on the floor lies under something standing there.
        /// </summary>
        /// <param name="point">The point.</param>
        /// <param name="size">Width, height and depth of the thing.</param>
        /// <param name="position">The middle of its base.</param>
        /// <param name="rotation">How it is turned.</param>
        public static bool IsUnder(Vector3 point, Vector3 size, Vector3 position, Quaternion rotation)
        {
            Vector3 local = Quaternion.Inverse(rotation) * (point - position);
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f;
        }

        private void OnValidate()
        {
            if (filthyAt <= dirtyAt)
            {
                Debug.LogError($"{name}: filthy must take more dirt than dirty.", this);
            }
        }
    }
}
