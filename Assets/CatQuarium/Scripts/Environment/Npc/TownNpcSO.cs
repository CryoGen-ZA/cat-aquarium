using UnityEngine;

namespace CatQuarium.Environment.Npc
{
    /// The townsfolk and how they wander. Distances are in metres.
    [CreateAssetMenu(menuName = "Cat-Quarium/Town NPCs", fileName = "TownNpc")]
    public class TownNpcSO : ScriptableObject
    {
        [SerializeField] private float walkSpeed = 1.8f;
        [Tooltip("Shortest and longest stop between walks, in seconds.")]
        [SerializeField] private Vector2 pauseSeconds = new Vector2(2f, 6f);
        [Tooltip("How far from the middle of the town they walk.")]
        [SerializeField] private float wanderRadius = 62f;

        public float WalkSpeed => walkSpeed;
        public Vector2 PauseSeconds => pauseSeconds;
        public float WanderRadius => wanderRadius;

        private void OnValidate()
        {
            if (walkSpeed <= 0f || wanderRadius <= 0f)
            {
                Debug.LogError($"{name}: speed and radius must be positive.", this);
            }

            if (pauseSeconds.x < 0f || pauseSeconds.y < pauseSeconds.x)
            {
                Debug.LogError($"{name}: pauses must run from a shortest of 0 or more to a longest.", this);
            }
        }
    }
}
