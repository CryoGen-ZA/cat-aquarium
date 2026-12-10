using UnityEngine;

namespace CatQuarium.Environment.Vehicles
{
    /// Tuning for bicycles: how they drive, stay upright, lean and are filmed.
    [CreateAssetMenu(menuName = "Cat-Quarium/Bicycle", fileName = "Bicycle")]
    public class BicycleSO : ScriptableObject
    {
        [Header("Speed")]
        [Tooltip("Metres per second at which pedalling stops adding speed.")]
        [SerializeField] private float topSpeed = 8f;
        [Tooltip("Top speed while holding sprint.")]
        [SerializeField] private float sprintSpeed = 11f;
        [SerializeField] private float reverseSpeed = 1.5f;
        [Tooltip("Drive force on the rear wheel (N).")]
        [SerializeField] private float pedalForce = 320f;
        [Tooltip("Share of a hill's pull cancelled while pedalling up it.")]
        [Range(0f, 1f)]
        [SerializeField] private float hillAssist = 0.8f;
        [Tooltip("Metres per second squared at full brake.")]
        [SerializeField] private float brakeDeceleration = 9f;
        [Tooltip("Air and rolling resistance; slows a bicycle that is not being pedalled.")]
        [SerializeField] private float drag = 0.15f;
        [Tooltip("Share of the brake held when nobody is driving, so it stops and does not roll off.")]
        [Range(0f, 1f)]
        [SerializeField] private float parkingBrake = 1f;

        [Header("Steering")]
        [Tooltip("How fast the front wheel turns and recentres (radians per second).")]
        [SerializeField] private float turnSpeed = 2f;
        [Tooltip("Front wheel angle at a standstill (degrees).")]
        [SerializeField] private float maxTurnDegrees = 25f;
        [Tooltip("Sideways grip (m/s²). The front wheel turns less at speed to stay within it.")]
        [SerializeField] private float cornerGrip = 14f;
        [Tooltip("Front wheel angle always allowed, even at top speed (degrees).")]
        [SerializeField] private float minTurnDegrees = 4f;

        [Header("Body and suspension")]
        [SerializeField] private float mass = 90f;
        [SerializeField] private float springStrength = 10000f;
        [SerializeField] private float compressionDamping = 600f;
        [SerializeField] private float reboundDamping = 900f;
        [SerializeField] private float wheelRadius = 0.32f;
        [Tooltip("How far below a wheel's axle the ground is looked for.")]
        [SerializeField] private float rayLength = 1f;
        [Tooltip("How fast it rights itself (Hz).")]
        [SerializeField] private float uprightFrequency = 2f;
        [Tooltip("1 returns upright without wobbling.")]
        [SerializeField] private float uprightDamping = 1f;
        [Tooltip("Centre of mass while airborne; low keeps a jumping bicycle level.")]
        [SerializeField] private Vector3 airborneCentreOfMass = new Vector3(0f, -1f, 0f);

        [Header("Lean (visual only)")]
        [SerializeField] private float maxLeanAngle = 40f;
        [SerializeField] private float leanSmoothTime = 0.3f;
        [SerializeField] private float maxLeanRate = 90f;
        [SerializeField] private float recoverSmoothTime = 0.15f;
        [SerializeField] private float maxRecoverRate = 160f;
        [SerializeField] private float minLeanSpeed = 1f;
        [SerializeField] private float fullLeanSpeed = 8f;

        [Header("Camera")]
        [SerializeField] private float cameraDistance = 3.5f;
        [SerializeField] private float cameraHeight = 2.2f;
        [Tooltip("Added to the downward angle after aiming at the bicycle; negative tilts up.")]
        [SerializeField] private float cameraTilt = -17.5f;
        [SerializeField] private float passengerCameraDistance = 3.5f;
        [SerializeField] private float passengerCameraHeight = 1.4f;
        [Tooltip("How far a passenger can look up (negative) and down (degrees).")]
        [SerializeField] private Vector2 passengerPitchLimits = new Vector2(-10f, 60f);

        [Header("Limits")]
        [Tooltip("Deepest water the bicycle can be ridden into.")]
        [SerializeField] private float maxWadeDepth = 0.15f;

        public float TopSpeed => topSpeed;
        public float SprintSpeed => sprintSpeed;
        public float ReverseSpeed => reverseSpeed;
        public float PedalForce => pedalForce;
        public float HillAssist => hillAssist;
        public float BrakeDeceleration => brakeDeceleration;
        public float Drag => drag;
        public float ParkingBrake => parkingBrake;
        public float TurnSpeed => turnSpeed;
        public float MaxTurnDegrees => maxTurnDegrees;
        public float CornerGrip => cornerGrip;
        public float MinTurnDegrees => minTurnDegrees;
        public float Mass => mass;
        public float SpringStrength => springStrength;
        public float CompressionDamping => compressionDamping;
        public float ReboundDamping => reboundDamping;
        public float WheelRadius => wheelRadius;
        public float RayLength => rayLength;
        public float UprightFrequency => uprightFrequency;
        public float UprightDamping => uprightDamping;
        public Vector3 AirborneCentreOfMass => airborneCentreOfMass;
        public float MaxLeanAngle => maxLeanAngle;
        public float LeanSmoothTime => leanSmoothTime;
        public float MaxLeanRate => maxLeanRate;
        public float RecoverSmoothTime => recoverSmoothTime;
        public float MaxRecoverRate => maxRecoverRate;
        public float MinLeanSpeed => minLeanSpeed;
        public float FullLeanSpeed => fullLeanSpeed;
        public float CameraDistance => cameraDistance;
        public float CameraHeight => cameraHeight;
        public float CameraTilt => cameraTilt;
        public float PassengerCameraDistance => passengerCameraDistance;
        public float PassengerCameraHeight => passengerCameraHeight;
        public Vector2 PassengerPitchLimits => passengerPitchLimits;
        public float MaxWadeDepth => maxWadeDepth;

        private void OnValidate()
        {
            if (topSpeed <= 0f || sprintSpeed < topSpeed || reverseSpeed < 0f || pedalForce <= 0f
                || brakeDeceleration <= 0f)
            {
                Debug.LogError($"{name}: speeds and forces must be positive, and sprint at least the top speed.", this);
            }

            if (mass <= 0f || wheelRadius <= 0f || rayLength <= wheelRadius || springStrength <= 0f
                || maxTurnDegrees < minTurnDegrees || turnSpeed <= 0f)
            {
                Debug.LogError($"{name}: check the mass, wheel, ray, spring and steering values.", this);
            }
        }
    }
}
