using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Environment.Day
{
    /// <summary>
    /// How long a day lasts, what happens during it and how it is lit.
    /// Lighting runs from 0 to 1 over the day: morning is the first third, afternoon the second, night the last.
    /// </summary>
    [CreateAssetMenu(menuName = "Cat-Quarium/Day", fileName = "Day")]
    public class DaySO : ScriptableObject
    {
        [Header("Lengths in seconds")]
        [SerializeField] private float morningLength = 300f;
        [SerializeField] private float afternoonLength = 300f;
        [Tooltip("How long dusk takes. After it, night lasts until the day is ended.")]
        [SerializeField] private float nightLength = 120f;

        [Header("Timeline icons")]
        [SerializeField] private Sprite morningIcon;
        [SerializeField] private Sprite afternoonIcon;
        [SerializeField] private Sprite nightIcon;

        [Header("Events")]
        [SerializeField] private DayTimedEvent[] events = Array.Empty<DayTimedEvent>();

        [Header("Sun")]
        [Tooltip("Degrees above the horizon.")]
        [SerializeField] private AnimationCurve sunPitch = Curve((0f, 12f), (0.33f, 55f), (0.66f, 30f),
            (0.85f, 0f), (1f, -25f));
        [SerializeField] private float sunriseYaw = -90f;
        [SerializeField] private float sunsetYaw = 60f;
        [SerializeField] private Gradient sunColour = Colours((0f, new Color(1f, 0.8f, 0.6f)),
            (0.33f, new Color(1f, 0.95f, 0.85f)), (0.66f, new Color(1f, 0.9f, 0.75f)),
            (0.8f, new Color(1f, 0.55f, 0.3f)), (1f, new Color(0.35f, 0.45f, 0.75f)));
        [SerializeField] private AnimationCurve sunIntensity = Curve((0f, 0.8f), (0.33f, 1.2f), (0.66f, 1.05f),
            (0.85f, 0.25f), (1f, 0f));

        [Header("Moon (rises as the sun sets)")]
        [SerializeField] private Color moonColour = new Color(0.55f, 0.68f, 1f);
        [SerializeField, Min(0f)] private float moonIntensity = 0.6f;
        [Tooltip("Degrees above the horizon once fully up.")]
        [SerializeField, Range(5f, 80f)] private float moonHeight = 35f;
        [Tooltip("The compass direction its light travels in; it appears in the opposite one.")]
        [SerializeField] private float moonYaw = -120f;
        [Tooltip("Brightness of the sky at night, where the daytime sky is about 1.3.")]
        [SerializeField, Min(0f)] private float nightSkyExposure = 0.2f;

        [Header("Ambient light")]
        [Tooltip("Multiplies the scene's ambient colours.")]
        [SerializeField] private AnimationCurve ambientBrightness = Curve((0f, 0.85f), (0.33f, 1f), (0.66f, 0.95f),
            (0.85f, 0.55f), (1f, 0.3f));

        public IReadOnlyList<DayTimedEvent> Events => events;
        public float SunriseYaw => sunriseYaw;
        public float SunsetYaw => sunsetYaw;
        public AnimationCurve SunPitch => sunPitch;
        public Gradient SunColour => sunColour;
        public AnimationCurve SunIntensity => sunIntensity;
        public AnimationCurve AmbientBrightness => ambientBrightness;
        public Color MoonColour => moonColour;
        public float MoonIntensity => moonIntensity;
        public float MoonHeight => moonHeight;
        public float MoonYaw => moonYaw;
        public float NightSkyExposure => nightSkyExposure;

        public DayTimeline CreateTimeline()
        {
            return new DayTimeline(morningLength, afternoonLength, nightLength, events);
        }

        public Sprite IconFor(DayPhase phase)
        {
            if (phase == DayPhase.Morning) return morningIcon;
            return phase == DayPhase.Afternoon ? afternoonIcon : nightIcon;
        }

        private void OnValidate()
        {
            if (morningLength <= 0f || afternoonLength <= 0f || nightLength <= 0f)
            {
                Debug.LogError($"{name}: every part of the day needs a positive length.", this);
            }

            foreach (DayTimedEvent timed in events)
            {
                if (string.IsNullOrWhiteSpace(timed.Name) || timed.At < 0f || timed.At > 1f)
                {
                    Debug.LogError($"{name}: every event needs a name and a time from 0 to 1.", this);
                }
            }
        }

        private static AnimationCurve Curve(params (float Time, float Value)[] points)
        {
            AnimationCurve curve = new AnimationCurve();
            foreach ((float time, float value) in points)
            {
                curve.AddKey(time, value);
            }

            return curve;
        }

        private static Gradient Colours(params (float Time, Color Colour)[] points)
        {
            GradientColorKey[] keys = new GradientColorKey[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                keys[i] = new GradientColorKey(points[i].Colour, points[i].Time);
            }

            Gradient gradient = new Gradient();
            gradient.colorKeys = keys;
            return gradient;
        }
    }
}
