using UnityEngine;

namespace CatQuarium.Environment.Vehicles
{
    /// <summary>
    /// A raycast wheel, ported from Delivery Mayhem. Its object is a fixed anchor on the body at the axle; steering is
    /// applied in maths, and only the visuals turn.
    /// </summary>
    public class ArcadeWheel : MonoBehaviour
    {
        [SerializeField] private bool steer;
        [SerializeField] private bool power;
        [Tooltip("Turned by the steering (visual only).")]
        [SerializeField] private Transform steerPivot;
        [Tooltip("Moves with the suspension and spins with speed (visual only).")]
        [SerializeField] private Transform wheelMesh;

        private RaycastHit _hit;

        public bool Steers => steer;
        public bool Powered => power;
        public Transform SteerPivot => steerPivot;
        public Transform Mesh => wheelMesh;

        /// Current steer angle in radians, positive to the right.
        public float SteerAngle { get; set; }

        /// Height of the wheel's centre relative to the anchor, set by the suspension.
        public float Offset { get; set; }

        public bool IsGrounded { get; private set; }
        public Vector3 GroundPoint => _hit.point;
        public Vector3 GroundNormal => _hit.normal;

        private Quaternion SteerRotation => transform.rotation * Quaternion.Euler(0f, SteerAngle * Mathf.Rad2Deg, 0f);
        public Vector3 Forward => SteerRotation * Vector3.forward;
        public Vector3 Right => SteerRotation * Vector3.right;
        public Vector3 Up => transform.up;

        /// Looks for the ground below the anchor.
        public void Probe(float rayLength, int mask)
        {
            IsGrounded = Physics.Raycast(transform.position, -transform.up, out _hit, rayLength, mask,
                QueryTriggerInteraction.Ignore);
        }
    }
}
