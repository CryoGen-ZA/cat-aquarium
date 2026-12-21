using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("CatQuarium.Tests.EditMode")]

namespace CatQuarium.Core.UI
{
    internal enum Occlusion { Off, Half, Full }

    [Serializable]
    internal struct Fidelity
    {
        public int scale;
        public int details;
        public int trees;
        public int shadows;
        public int shadowMap;
        public int cascades;
        public Occlusion occlusion;
        public float lodBias;
        public bool cloudsDisabled;

        // Keep individual fields in saved preferences, including combinations from the original controls.
        internal (int distance, int resolution, int cascades) Shadows
        {
            get => (shadows, shadowMap, cascades);
            set => (shadows, shadowMap, cascades) = value;
        }

        internal (int details, int trees) Vegetation
        {
            get => (details, trees);
            set => (details, trees) = value;
        }

        internal bool Valid => scale >= 50 && scale <= 100 && details >= 20 && details <= 250
            && trees >= 50 && trees <= 1000 && shadows >= 0 && shadows <= 200
            && (shadowMap == 512 || shadowMap == 1024 || shadowMap == 2048 || shadowMap == 4096)
            && cascades >= 1 && cascades <= 4 && lodBias >= 0.5f && lodBias <= 4f
            && Enum.IsDefined(typeof(Occlusion), occlusion);
    }

    /// The first entry is the default. Changing a preset leaves display preferences alone.
    internal sealed class GraphicsPresetsSO : ScriptableObject
    {
        [Serializable]
        internal struct Preset
        {
            public string name;
            public Fidelity quality;
        }

        [Serializable]
        internal struct View
        {
            public Vector3 eye;
            public Vector3 target;
        }

        [SerializeField] private View title;
        [SerializeField] private View town;
        [SerializeField] private View reserve;
        [SerializeField] private Preset[] presets;
        internal View Title => title;
        internal View Town => town;
        internal View Reserve => reserve;
        internal IReadOnlyList<Preset> Presets => presets;

        internal int Match<T>(Fidelity quality, Func<Fidelity, T> select)
        {
            T value = select(quality);
            for (int i = 0; i < presets.Length; i++)
            {
                if (EqualityComparer<T>.Default.Equals(select(presets[i].quality), value)) return i;
            }

            return -1;
        }

        private void OnValidate()
        {
            if (presets == null || presets.Length == 0)
            {
                Debug.LogError("Graphics presets need at least one default.", this);
                return;
            }

            foreach (Preset preset in presets)
            {
                if (string.IsNullOrWhiteSpace(preset.name) || !preset.quality.Valid)
                {
                    Debug.LogError($"Invalid graphics preset {preset.name}.", this);
                }
            }
        }
    }

    [Serializable]
    internal struct VideoOptions
    {
        internal const string Key = "CatQuarium.Video.v1";
        internal static readonly int[] FrameRates = { 0, 30, 40, 45, 60, 75, 90, 120, 144, 165, 240 };

        public Fidelity quality;
        public int fps;
        public int brightness;
        public int contrast;
        public Vector2Int resolution;

        internal bool Grading => brightness != 0 || contrast != 0;

        internal static VideoOptions Load(VideoOptions defaults, List<Vector2Int> sizes)
        {
            return Parse(PlayerPrefs.GetString(Key), defaults, sizes);
        }

        internal static VideoOptions Parse(string json, VideoOptions defaults, List<Vector2Int> sizes)
        {
            if (string.IsNullOrWhiteSpace(json)) return defaults;

            try
            {
                VideoOptions saved = JsonUtility.FromJson<VideoOptions>(json);
                if (!saved.quality.Valid) return defaults;
                if (!sizes.Contains(saved.resolution))
                {
                    saved.resolution = defaults.resolution;
                }

                saved.brightness = Mathf.Clamp(saved.brightness, -50, 50);
                saved.contrast = Mathf.Clamp(saved.contrast, -50, 50);
                if (Array.IndexOf(FrameRates, saved.fps) < 0)
                {
                    saved.fps = 0;
                }

                return saved;
            }
            catch (ArgumentException)
            {
                return defaults;
            }
        }

        internal void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
