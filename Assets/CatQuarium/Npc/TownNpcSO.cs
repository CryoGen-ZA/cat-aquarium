using UnityEngine;

namespace CatQuarium.Npc
{
    /// The townsfolk and how they wander. Distances are in metres.
    [CreateAssetMenu(menuName = "Cat-Quarium/Town NPCs", fileName = "TownNpc")]
    public class TownNpcSO : ScriptableObject
    {
        [Tooltip("Rebuild the scene after changing.")]
        [SerializeField] private int count = 16;
        [Tooltip("Rebuild the scene after changing.")]
        [SerializeField] private Color furColour = new Color(0.55f, 0.55f, 0.6f);
        [SerializeField] private float walkSpeed = 1.8f;
        [Tooltip("Shortest and longest stop between walks, in seconds.")]
        [SerializeField] private Vector2 pauseSeconds = new Vector2(2f, 6f);
        [Tooltip("How far from the middle of the town they walk.")]
        [SerializeField] private float wanderRadius = 62f;
        [Tooltip("How often a walk ends on the shop floor, from 0 to 1.")]
        [SerializeField, Range(0f, 1f)] private float shopVisitChance = 0.2f;

        public int Count => count;
        public Color FurColour => furColour;
        public float WalkSpeed => walkSpeed;
        public Vector2 PauseSeconds => pauseSeconds;
        public float WanderRadius => wanderRadius;
        public float ShopVisitChance => shopVisitChance;

        private void OnValidate()
        {
            if (count < 0 || walkSpeed <= 0f || wanderRadius <= 0f)
            {
                Debug.LogError($"{name}: the count cannot be negative, and speed and radius must be positive.", this);
            }

            if (pauseSeconds.x < 0f || pauseSeconds.y < pauseSeconds.x)
            {
                Debug.LogError($"{name}: pauses must run from a shortest of 0 or more to a longest.", this);
            }
        }
    }
}
