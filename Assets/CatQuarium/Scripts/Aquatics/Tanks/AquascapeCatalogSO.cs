using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// Which tab of the decorating screen a piece is listed under.
    public enum AquaPieceKind
    {
        Hardscape,
        Plant
    }

    /// A kind of ground.
    [Serializable]
    public class SubstrateChoice
    {
        [Tooltip("Saves refer to it by this, so do not change it.")]
        public string id;
        public string displayName;
        public Material material;
    }

    /// A rock, piece of wood or plant.
    [Serializable]
    public class AquaPieceChoice
    {
        [Tooltip("Saves refer to it by this, so do not change it.")]
        public string id;
        public string displayName;
        public AquaPieceKind kind;
        [Tooltip("Pivot at its base, with no colliders.")]
        public GameObject prefab;
        [Tooltip("Other looks to cycle through, besides the prefab.")]
        public List<GameObject> variants = new List<GameObject>();

        public int VariantCount => 1 + (variants?.Count ?? 0);

        /// The prefab for one of its looks; 0 is the main one.
        public GameObject Look(int variant)
        {
            return variant > 0 && variant < VariantCount ? variants[variant - 1] : prefab;
        }
    }

    /// A colour for the tank's lamp.
    [Serializable]
    public class AquaLightChoice
    {
        [Tooltip("Saves refer to it by this, so do not change it.")]
        public string id;
        public string displayName;
        public Color colour = Color.white;
        [Min(0f)] public float intensity = 1f;
    }

    /// Everything a display tank can be decorated with, and the limits on doing so.
    [CreateAssetMenu(menuName = "Cat-Quarium/Aquascape Catalog", fileName = "Aquascape")]
    public class AquascapeCatalogSO : ScriptableObject
    {
        [Header("Choices. The first of each is what a new tank has.")]
        [SerializeField] private List<SubstrateChoice> substrates = new List<SubstrateChoice>();
        [SerializeField] private List<AquaPieceChoice> pieces = new List<AquaPieceChoice>();
        [SerializeField] private List<AquaLightChoice> lights = new List<AquaLightChoice>();

        [Header("Pieces")]
        [SerializeField, Min(1)] private int maxPieces = 40;
        [SerializeField, Min(0.1f)] private float minPieceSize = 0.5f;
        [SerializeField, Min(0.1f)] private float maxPieceSize = 1.6f;

        [Header("Ground, in metres")]
        [Tooltip("Roughly how far apart the grid points are.")]
        [SerializeField, Min(0.01f)] private float cellSize = 0.03f;
        [SerializeField, Min(0f)] private float minHeight = 0.01f;
        [SerializeField] private float maxHeight = 0.3f;
        [SerializeField] private float startHeight = 0.06f;

        [Header("Paint")]
        [SerializeField] private Color mossColour = new Color(0.24f, 0.42f, 0.08f);
        [SerializeField] private Color grassColour = new Color(0.36f, 0.68f, 0.16f);

        [Header("Selection")]
        [Tooltip("Marks the pixels the selected piece covers.")]
        [SerializeField] private Material outlineMask;
        [Tooltip("Draws the line around them.")]
        [SerializeField] private Material outlineLine;
        [SerializeField] private Color outlineColour = new Color32(236, 168, 52, 255);
        [Tooltip("Pixels.")]
        [SerializeField, Min(1f)] private float outlineWidth = 2f;

        [Header("Brush")]
        [SerializeField, Min(0.01f)] private float minBrushRadius = 0.05f;
        [SerializeField] private float maxBrushRadius = 0.3f;
        [Tooltip("Seconds between strokes while the button is held.")]
        [SerializeField, Min(0.02f)] private float strokeSeconds = 0.067f;
        [Tooltip("Metres one stroke raises or lowers the middle of the brush.")]
        [SerializeField, Min(0.001f)] private float strokeLift = 0.009f;
        [Tooltip("Share of the way one stroke smooths, levels, paints or erases.")]
        [SerializeField, Range(0.05f, 1f)] private float strokeBlend = 0.4f;

        public IReadOnlyList<SubstrateChoice> Substrates => substrates;
        public IReadOnlyList<AquaPieceChoice> Pieces => pieces;
        public IReadOnlyList<AquaLightChoice> Lights => lights;
        public int MaxPieces => maxPieces;
        public float MinPieceSize => minPieceSize;
        public float MaxPieceSize => maxPieceSize;
        public Color MossColour => mossColour;
        public Color GrassColour => grassColour;

        public Material OutlineMask => outlineMask;

        public Material OutlineLine => outlineLine;

        public Color OutlineColour => outlineColour;

        public float OutlineWidth => outlineWidth;

        public float MinBrushRadius => minBrushRadius;
        public float MaxBrushRadius => maxBrushRadius;
        public float StrokeSeconds => strokeSeconds;
        public float StrokeLift => strokeLift;
        public float StrokeBlend => strokeBlend;

        /// Level ground for a tank floor of this size.
        public SubstrateField CreateField(Vector2 floor)
        {
            return new SubstrateField(floor, Mathf.RoundToInt(floor.x / cellSize) + 1,
                Mathf.RoundToInt(floor.y / cellSize) + 1, minHeight, maxHeight, startHeight);
        }

        public int IndexOfSubstrate(string id)
        {
            return substrates.FindIndex(choice => choice.id == id);
        }

        public int IndexOfPiece(string id)
        {
            return pieces.FindIndex(choice => choice.id == id);
        }

        public int IndexOfLight(string id)
        {
            return lights.FindIndex(choice => choice.id == id);
        }

        private void OnValidate()
        {
            if (maxHeight <= minHeight || maxPieceSize < minPieceSize || maxBrushRadius < minBrushRadius)
            {
                Debug.LogError($"{name}: each maximum must be above its minimum.", this);
            }
        }
    }
}
