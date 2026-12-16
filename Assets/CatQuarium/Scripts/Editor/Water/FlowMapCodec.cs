using UnityEngine;

namespace CatQuarium.Editor.Water
{
    /// The flow map's pixel format, shared by the baker, the painter and the shader.
    /// R,G = world-space flow direction (x, z) times speed (0..1), stored as 0.5 + v / 2. B = painted foam. A = 255.
    public static class FlowMapCodec
    {
        /// Resolution of the flow map; it covers the whole terrain square.
        public const int Resolution = 1024;

        /// World size covered by the map (m).
        public const float WorldSize = 600f;

        public static Color32 Encode(Vector2 flow, float foam)
        {
            flow = Vector2.ClampMagnitude(flow, 1f);
            return new Color32(ToByte(flow.x * 0.5f + 0.5f), ToByte(flow.y * 0.5f + 0.5f), ToByte(foam), 255);
        }

        public static Vector2 DecodeFlow(Color32 c)
        {
            return new Vector2(c.r / 255f * 2f - 1f, c.g / 255f * 2f - 1f);
        }

        public static float DecodeFoam(Color32 c)
        {
            return c.b / 255f;
        }

        /// A map with no flow and no foam.
        public static Color32[] Blank()
        {
            var px = new Color32[Resolution * Resolution];
            var still = Encode(Vector2.zero, 0f);
            for (int i = 0; i < px.Length; i++)
            {
                px[i] = still;
            }

            return px;
        }

        public static Vector2 PixelToWorld(int x, int y)
        {
            return new Vector2((x + 0.5f) / Resolution * WorldSize, (y + 0.5f) / Resolution * WorldSize);
        }

        public static Vector2 WorldToPixel(Vector2 world)
        {
            return new Vector2(world.x / WorldSize * Resolution - 0.5f, world.y / WorldSize * Resolution - 0.5f);
        }

        private static byte ToByte(float v)
        {
            return (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
        }
    }
}
