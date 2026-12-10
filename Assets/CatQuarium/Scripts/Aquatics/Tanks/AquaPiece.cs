using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// A rock or plant standing in a display tank. Its height comes from the ground under it.
    public struct AquaPiece
    {
        /// Tells pieces apart while others come and go. Unique within its tank.
        public int Id;
        /// Position in the catalog's pieces.
        public int Item;
        /// Which of the item's looks it has.
        public int Variant;
        /// Metres from the middle of the floor, across.
        public float X;
        /// Metres from the middle of the floor, front to back.
        public float Z;
        public Quaternion Rotation;
        public float Size;

        /// <summary>
        /// A piece as it would be placed: kept inside the glass, with its size within limits and a rotation its kind
        /// allows.
        /// </summary>
        /// <returns>False if there is no such item, the tank is full or a number is not a number.</returns>
        public static bool TryMake(AquascapeCatalogSO catalog, Vector2 floor, int count, int item, int variant,
            Vector2 point, Quaternion rotation, float size, out AquaPiece piece)
        {
            piece = default;
            if (item < 0 || item >= catalog.Pieces.Count || count >= catalog.MaxPieces) return false;
            if (!IsNumber(point.x) || !IsNumber(point.y) || !IsNumber(size) || !IsRotation(rotation)) return false;

            AquaPieceChoice choice = catalog.Pieces[item];
            int looks = choice.VariantCount;
            piece = new AquaPiece
            {
                Item = item,
                Variant = (variant % looks + looks) % looks,
                X = Inside(point, floor).x,
                Z = Inside(point, floor).y,
                Rotation = Allowed(choice.kind, rotation),
                Size = Mathf.Clamp(size, catalog.MinPieceSize, catalog.MaxPieceSize)
            };
            return true;
        }

        /// The nearest place to a point that is inside the glass.
        public static Vector2 Inside(Vector2 point, Vector2 floor)
        {
            return new Vector2(Mathf.Clamp(point.x, floor.x * -0.5f, floor.x * 0.5f),
                Mathf.Clamp(point.y, floor.y * -0.5f, floor.y * 0.5f));
        }

        /// A rotation as a kind of piece can take it: hardscape any way up, plants only turned.
        public static Quaternion Allowed(AquaPieceKind kind, Quaternion rotation)
        {
            return kind == AquaPieceKind.Plant
                ? Quaternion.Euler(0f, rotation.eulerAngles.y, 0f)
                : rotation.normalized;
        }

        /// Whether a value describes a rotation at all.
        public static bool IsRotation(Quaternion value)
        {
            float length = value.x * value.x + value.y * value.y + value.z * value.z + value.w * value.w;
            return IsNumber(length) && length > 0.5f && length < 1.5f;
        }

        private static bool IsNumber(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
