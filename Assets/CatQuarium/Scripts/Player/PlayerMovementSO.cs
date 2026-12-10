using UnityEngine;

namespace CatQuarium.Player
{
    /// Tuning for the first-person controller.
    [CreateAssetMenu(menuName = "Cat-Quarium/Player Movement", fileName = "PlayerMovement")]
    public class PlayerMovementSO : ScriptableObject
    {
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField] private float sprintSpeed = 7.5f;
        [SerializeField] private float jumpHeight = 1f;
        [SerializeField] private float gravity = 20f;
        [Tooltip("Degrees per pixel of mouse movement.")]
        [SerializeField] private float mouseSensitivity = 0.1f;
        [Tooltip("Degrees per second at full stick tilt.")]
        [SerializeField] private float stickSensitivity = 150f;
        [SerializeField] private float pitchLimit = 85f;
        [Tooltip("Deepest water the player can walk into.")]
        [SerializeField] private float maxWadeDepth = 0.8f;

        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public float JumpHeight => jumpHeight;
        public float Gravity => gravity;
        public float MouseSensitivity => mouseSensitivity;
        public float StickSensitivity => stickSensitivity;
        public float PitchLimit => pitchLimit;
        public float MaxWadeDepth => maxWadeDepth;

        private void OnValidate()
        {
            if (walkSpeed <= 0f || sprintSpeed < walkSpeed || gravity <= 0f || jumpHeight < 0f)
            {
                Debug.LogError($"{name}: speeds and gravity must be positive, and sprint at least walk speed.", this);
            }

            if (pitchLimit <= 0f || pitchLimit > 90f || maxWadeDepth < 0f)
            {
                Debug.LogError($"{name}: pitch limit must be 0-90 and wade depth not negative.", this);
            }
        }
    }
}
