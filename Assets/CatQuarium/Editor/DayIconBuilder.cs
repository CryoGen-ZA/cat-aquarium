using System;
using CatQuarium.Day;
using UnityEngine;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Draws placeholder icons for the parts of the day.
    internal static class DayIconBuilder
    {
        /// Fills the config's empty icon slots. Real art assigned by hand is left alone.
        internal static void Assign(DaySO config)
        {
            Sprite sunrise = Draw("IconSunrise", new Color(1f, 0.6f, 0.25f), Sunrise);
            Sprite sun = Draw("IconSun", new Color(1f, 0.87f, 0.25f), Sun);
            Sprite moon = Draw("IconMoon", new Color(0.8f, 0.86f, 1f), Moon);

            SetIfEmpty(config, DayPhase.Morning, "morningIcon", sunrise);
            SetIfEmpty(config, DayPhase.Afternoon, "afternoonIcon", sun);
            SetIfEmpty(config, DayPhase.Night, "nightIcon", moon);
        }

        private static void SetIfEmpty(DaySO config, DayPhase phase, string field, Sprite icon)
        {
            if (config.IconFor(phase) == null)
            {
                Set(config, field, icon);
            }
        }

        private static Sprite Draw(string name, Color colour, Func<Vector2, bool> shape)
        {
            return IconBuilder.Draw(name, 64, point => shape(point) ? colour : Color.clear);
        }

        private static bool Sun(Vector2 point)
        {
            return point.magnitude < 0.45f || OnRay(point, 0f, 360f, 45f);
        }

        private static bool Sunrise(Vector2 point)
        {
            Vector2 fromHorizon = point - new Vector2(0f, -0.35f);
            if (Mathf.Abs(fromHorizon.y + 0.12f) < 0.08f) return Mathf.Abs(point.x) < 0.95f;
            if (fromHorizon.y < 0f) return false;
            return fromHorizon.magnitude < 0.5f || OnRay(fromHorizon, 30f, 180f, 30f);
        }

        private static bool Moon(Vector2 point)
        {
            return point.magnitude < 0.8f && (point - new Vector2(0.4f, 0.28f)).magnitude > 0.68f;
        }

        // Short strokes pointing out from the middle, one every few degrees.
        private static bool OnRay(Vector2 point, float from, float to, float step)
        {
            for (float angle = from; angle < to; angle += step)
            {
                Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                float along = Vector2.Dot(point, direction);
                if (along > 0.62f && along < 0.95f && (point - direction * along).magnitude < 0.08f) return true;
            }

            return false;
        }
    }
}
