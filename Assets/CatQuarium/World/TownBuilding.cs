using System;
using UnityEngine;

namespace CatQuarium.World
{
    /// A building in the town, positioned relative to the town centre.
    [Serializable]
    public struct TownBuilding
    {
        [Tooltip("Shown on a sign over the door. Leave empty for a house.")]
        [SerializeField] private string signText;
        [SerializeField] private Vector2 offset;
        [Tooltip("Width, wall height and depth.")]
        [SerializeField] private Vector3 size;
        [SerializeField] private Color wallColour;
        [Tooltip("Has an open doorway and a floor where things can be placed.")]
        [SerializeField] private bool enterable;
        [Tooltip("Part of an enterable building's depth walled off at the back for storage.")]
        [SerializeField] private float backroomDepth;

        public TownBuilding(string signText, Vector2 offset, Vector3 size, Color wallColour, bool enterable = false,
            float backroomDepth = 0f)
        {
            this.signText = signText;
            this.offset = offset;
            this.size = size;
            this.wallColour = wallColour;
            this.enterable = enterable;
            this.backroomDepth = backroomDepth;
        }

        public string SignText => signText;
        public Vector2 Offset => offset;
        public Vector3 Size => size;
        public Color WallColour => wallColour;
        public bool Enterable => enterable;
        public float BackroomDepth => backroomDepth;

        /// Axis-aligned direction of the front door, towards the town centre.
        public Vector2 Facing => Mathf.Abs(offset.x) > Mathf.Abs(offset.y)
            ? new Vector2(-Mathf.Sign(offset.x), 0f)
            : new Vector2(0f, -Mathf.Sign(offset.y));

        /// Ground area covered, relative to the town centre.
        public Rect Footprint
        {
            get
            {
                Vector2 extent = Facing.x != 0f ? new Vector2(size.z, size.x) : new Vector2(size.x, size.z);
                return new Rect(offset - extent * 0.5f, extent);
            }
        }
    }
}
