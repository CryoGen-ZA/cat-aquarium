using System;
using UnityEngine;

namespace CatQuarium.Environment.Day
{
    /// A named moment in the day.
    [Serializable]
    public struct DayTimedEvent
    {
        [SerializeField] private string name;
        [SerializeField] private DayPhase phase;
        [Tooltip("How far through that part of the day: 0 is its start, 1 its end.")]
        [Range(0f, 1f)]
        [SerializeField] private float at;
        [Tooltip("Optional. Shown on the day's timeline at this time.")]
        [SerializeField] private Sprite icon;

        public DayTimedEvent(string name, DayPhase phase, float at, Sprite icon = null)
        {
            this.name = name;
            this.phase = phase;
            this.at = at;
            this.icon = icon;
        }

        public string Name => name;
        public DayPhase Phase => phase;
        public float At => at;
        public Sprite Icon => icon;
    }
}
