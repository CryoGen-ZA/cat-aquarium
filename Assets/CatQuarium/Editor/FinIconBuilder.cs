using CatQuarium.Economy;
using UnityEngine;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Draws the Fin: a cat treat shaped like a fish, made of gold.
    internal static class FinIconBuilder
    {
        private const float RimWidth = 0.09f;

        private static readonly Color Rim = new Color(0.62f, 0.38f, 0.04f);
        private static readonly Color Low = new Color(0.9f, 0.62f, 0.08f);
        private static readonly Color High = new Color(1f, 0.87f, 0.28f);
        private static readonly Color Shine = new Color(1f, 0.98f, 0.8f);

        /// Fills the config's icon slot if empty. Real art assigned by hand is left alone.
        internal static void Assign(EconomySO config)
        {
            Sprite icon = IconBuilder.Draw("IconFin", 128, Shade);
            if (config.FinIcon == null)
            {
                Set(config, "finIcon", icon);
            }
        }

        private static Color Shade(Vector2 point)
        {
            if (!Inside(point)) return Color.clear;

            if (!Inside(point + Vector2.up * RimWidth) || !Inside(point + Vector2.down * RimWidth)
                || !Inside(point + Vector2.left * RimWidth) || !Inside(point + Vector2.right * RimWidth))
            {
                return Rim;
            }

            // Eye, with a glint.
            Vector2 eye = point - new Vector2(-0.52f, 0.12f);
            if ((eye - new Vector2(0.03f, 0.03f)).magnitude < 0.035f) return Shine;
            if (eye.magnitude < 0.1f) return Rim;

            // Pressed into the treat: the gill, and three crumbs along the side.
            if (point.x > -0.42f && Mathf.Abs((point - new Vector2(-0.62f, 0f)).magnitude - 0.38f) < 0.03f) return Rim;
            if ((point - new Vector2(0f, 0.1f)).magnitude < 0.05f || (point - new Vector2(0.2f, -0.08f)).magnitude < 0.05f
                || (point - new Vector2(-0.05f, -0.18f)).magnitude < 0.05f)
            {
                return Rim;
            }

            Vector2 shine = point - new Vector2(-0.18f, 0.27f);
            if (new Vector2(shine.x / 0.28f, shine.y / 0.07f).magnitude < 1f) return Shine;

            return Color.Lerp(Low, High, Mathf.InverseLerp(-0.4f, 0.35f, point.y));
        }

        // A plump body facing left, and a forked tail.
        private static bool Inside(Vector2 point)
        {
            Vector2 body = point - new Vector2(-0.18f, 0f);
            if (new Vector2(body.x / 0.72f, body.y / 0.52f).magnitude < 1f) return true;
            if (point.x < 0.4f || point.x > 0.94f) return false;

            float height = Mathf.Abs(point.y);
            float spread = Mathf.Lerp(0.14f, 0.56f, Mathf.InverseLerp(0.4f, 0.9f, point.x));
            float notch = 0.72f + height * 0.5f;
            return height < spread && point.x < notch;
        }
    }
}
