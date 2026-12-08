using System;
using UnityEngine;

namespace CatQuarium.World
{
    /// A straight street running east-west or north-south, positioned relative to the town centre.
    [Serializable]
    public struct TownStreet
    {
        [Tooltip("The western or southern end.")]
        [SerializeField] private Vector2 start;
        [Tooltip("The eastern or northern end. Level with the start in one of the two directions.")]
        [SerializeField] private Vector2 end;
        [Tooltip("Width of the road, without its pavements.")]
        [SerializeField] private float roadWidth;

        public TownStreet(Vector2 start, Vector2 end, float roadWidth)
        {
            this.start = start;
            this.end = end;
            this.roadWidth = roadWidth;
        }

        public Vector2 Start => start;
        public Vector2 End => end;
        public float RoadWidth => roadWidth;

        public bool RunsEastWest => Mathf.Approximately(start.y, end.y);

        /// Whether the ends are in order and the street runs along one of the axes.
        public bool IsValid => roadWidth > 0f && (RunsEastWest
            ? end.x > start.x
            : Mathf.Approximately(start.x, end.x) && end.y > start.y);

        /// Where it begins and ends along its own direction.
        public float From => RunsEastWest ? start.x : start.y;
        public float To => RunsEastWest ? end.x : end.y;

        /// Where its centre line lies across its direction.
        public float Line => RunsEastWest ? start.y : start.x;

        /// The ground covered, widened on each side by a margin such as the pavement.
        public Rect Area(float margin)
        {
            float half = roadWidth * 0.5f + margin;
            return RunsEastWest
                ? Rect.MinMaxRect(start.x, start.y - half, end.x, end.y + half)
                : Rect.MinMaxRect(start.x - half, start.y, end.x + half, end.y);
        }
    }
}
