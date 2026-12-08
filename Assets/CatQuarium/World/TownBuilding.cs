using System;
using UnityEngine;

namespace CatQuarium.World
{
    /// A building in the town, positioned relative to the town centre.
    [Serializable]
    public struct TownBuilding
    {
        [Tooltip("Shown on a sign over the door. Leave empty for no sign.")]
        [SerializeField] private string signText;
        [SerializeField] private Vector2 offset;
        [Tooltip("Width, wall height and depth.")]
        [SerializeField] private Vector3 size;
        [SerializeField] private Color wallColour;
        [Tooltip("Has an open doorway and a floor where things can be placed.")]
        [SerializeField] private bool enterable;
        [Tooltip("Part of an enterable building's depth walled off at the back for storage.")]
        [SerializeField] private float backroomDepth;
        [SerializeField] private TownBuildingKind kind;
        [SerializeField] private TownFacing facing;

        public TownBuilding(string signText, TownBuildingKind kind, TownFacing facing, Vector2 offset, Vector3 size,
            Color wallColour, bool enterable = false, float backroomDepth = 0f)
        {
            this.kind = kind;
            this.facing = facing;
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

        public TownBuildingKind Kind => kind;

        /// Direction the front door looks.
        public Vector2 Facing => facing switch
        {
            TownFacing.North => Vector2.up,
            TownFacing.South => Vector2.down,
            TownFacing.East => Vector2.right,
            _ => Vector2.left
        };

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
