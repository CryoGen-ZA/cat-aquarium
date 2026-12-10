using UnityEngine;

namespace CatQuarium.Environment.Vehicles
{
    /// <summary>
    /// Semi-arcade raycast vehicle simulation, ported from Delivery Mayhem's motorbike. <see cref="Bicycle"/> calls
    /// <see cref="Simulate"/> each physics step on the machine in control; elsewhere only the wheels are animated.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class BicycleMotor : MonoBehaviour
    {
        // The ground is on the Default layer; the bicycle's own body is never hit, as the rays start inside it.
        private const int GroundMask = 1 << 0;
        // Drive force fades to nothing over this much speed below the limit.
        private const float SpeedFade = 1f;
        // Braked below this speed, the tyres hold in every direction.
        private const float HoldSpeed = 0.5f;

        [SerializeField] private BicycleSO config;
        [SerializeField] private ArcadeWheel[] wheels;

        private Vector3 _lastVisualPosition;
        private float _remoteSteer;
        private float _wheelbase;

        public BicycleSO Config => config;
        public Rigidbody Body { get; private set; }
        public float Wheelbase => _wheelbase;

        /// False where the body is moved by the network rather than simulated.
        public bool IsSimulatedLocally { get; set; }

        /// Steer angle of the front wheel in radians, positive to the right.
        public float SteerAngle
        {
            get
            {
                foreach (ArcadeWheel wheel in wheels)
                {
                    if (wheel.Steers) return wheel.SteerAngle;
                }

                return 0f;
            }
        }

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.mass = config.Mass;
            Body.linearDamping = config.Drag;

            float rear = float.MaxValue;
            float front = float.MinValue;
            foreach (ArcadeWheel wheel in wheels)
            {
                float z = transform.InverseTransformPoint(wheel.transform.position).z;
                rear = Mathf.Min(rear, z);
                front = Mathf.Max(front, z);
            }

            _wheelbase = front - rear;
            _lastVisualPosition = transform.position;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f) return;

            Vector3 velocity = Body.linearVelocity;
            if (!IsSimulatedLocally)
            {
                velocity = (transform.position - _lastVisualPosition) / deltaTime;
                Spectate(deltaTime);
            }

            _lastVisualPosition = transform.position;
            foreach (ArcadeWheel wheel in wheels)
            {
                Animate(wheel, velocity, deltaTime);
            }
        }

        /// The steer angle received from whoever is driving.
        public void SetRemoteSteer(float radians)
        {
            _remoteSteer = radians;
        }

        /// <summary>
        /// The front wheel angle limit at a speed, in radians: v² · tan δ / wheelbase stays within the grip.
        /// </summary>
        public static float MaxSteer(BicycleSO bike, float speed, float wheelbase)
        {
            float full = bike.MaxTurnDegrees * Mathf.Deg2Rad;
            float floor = Mathf.Min(bike.MinTurnDegrees * Mathf.Deg2Rad, full);
            float squared = speed * speed;
            if (squared < 1e-4f) return full;
            return Mathf.Clamp(Mathf.Atan(bike.CornerGrip * wheelbase / squared), floor, full);
        }

        /// <summary>
        /// Share of the drive force left at a forward speed: full until close to the limit in the direction pedalled.
        /// <paramref name="boost"/> scales the forward limits.
        /// </summary>
        public static float DriveScale(BicycleSO bike, float speed, float throttle, bool sprint, float boost = 1f)
        {
            float room = throttle > 0f
                ? (sprint ? bike.SprintSpeed : bike.TopSpeed) * boost - speed
                : bike.ReverseSpeed + speed;
            return Mathf.Clamp01(room / SpeedFade);
        }

        /// <summary>
        /// Extra acceleration for pedalling towards <paramref name="direction"/> uphill; zero on the flat and downhill.
        /// </summary>
        public static float HillBoost(BicycleSO bike, Vector3 groundNormal, Vector3 direction)
        {
            Vector3 along = Vector3.ProjectOnPlane(direction, groundNormal).normalized;
            return Mathf.Max(0f, -Vector3.Dot(Physics.gravity, along)) * bike.HillAssist;
        }

        /// <summary>
        /// The up direction a bicycle is righted towards: level from side to side, but pitched with the ground.
        /// </summary>
        public static Vector3 TargetUp(Vector3 groundNormal, Vector3 forward)
        {
            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
            return Vector3.ProjectOnPlane(groundNormal, side).normalized;
        }

        /// <summary>
        /// Runs one physics step.
        /// </summary>
        /// <param name="throttle">-1 (backwards) to 1.</param>
        /// <param name="steer">-1 (left) to 1.</param>
        /// <param name="brake">0 to 1. Slows to a standstill without ever reversing.</param>
        /// <param name="boost">Scales the pedal force and forward speed limits.</param>
        public void Simulate(float throttle, float steer, float brake, bool sprint, float deltaTime, float boost = 1f)
        {
            float speed = Vector3.Dot(transform.forward, Body.linearVelocity);
            float maxSteer = MaxSteer(config, speed, _wheelbase);
            float driveScale = DriveScale(config, speed, throttle, sprint, boost);
            float drive = throttle * config.PedalForce * boost * driveScale;
            bool grounded = false;
            Vector3 ground = Vector3.zero;
            foreach (ArcadeWheel wheel in wheels)
            {
                wheel.Probe(config.RayLength, GroundMask);
                if (wheel.Steers)
                {
                    Steer(wheel, steer, maxSteer, deltaTime);
                }

                if (!wheel.IsGrounded) continue;

                grounded = true;
                ground += wheel.GroundNormal;
                Suspend(wheel);
                if (wheel.Powered && drive != 0f)
                {
                    Body.AddForceAtPosition(AlongGround(wheel) * drive, Centre(wheel));
                }

                Grip(wheel);
            }

            if (brake > 0f)
            {
                Brake(Mathf.Clamp01(brake), deltaTime);
            }

            if (grounded)
            {
                ground.Normalize();
                if (throttle != 0f)
                {
                    Vector3 direction = transform.forward * Mathf.Sign(throttle);
                    float climb = HillBoost(config, ground, direction) * Mathf.Abs(throttle) * driveScale;
                    // At the centre of mass, so it never pitches the bicycle.
                    Body.AddForce(Vector3.ProjectOnPlane(direction, ground).normalized * climb, ForceMode.Acceleration);
                }
                else if (brake > 0f && Body.linearVelocity.magnitude < HoldSpeed)
                {
                    Hold(ground, deltaTime);
                }

                Stabilise(TargetUp(ground, transform.forward));
            }

            Body.centerOfMass = grounded ? Vector3.zero : config.AirborneCentreOfMass;
        }

        // No simulation runs on a watching machine, so the wheels are measured from the motion.
        private void Spectate(float deltaTime)
        {
            // Faster than the driver's own steer rate, so it keeps up with the updates without stepping.
            float step = config.TurnSpeed * 2f * deltaTime;
            foreach (ArcadeWheel wheel in wheels)
            {
                if (wheel.Steers)
                {
                    wheel.SteerAngle = Mathf.MoveTowards(wheel.SteerAngle, _remoteSteer, step);
                }

                wheel.Probe(config.RayLength, GroundMask);
                if (wheel.IsGrounded)
                {
                    wheel.Offset = config.WheelRadius - Vector3.Distance(wheel.transform.position, wheel.GroundPoint);
                }
            }
        }

        private void Animate(ArcadeWheel wheel, Vector3 velocity, float deltaTime)
        {
            if (wheel.SteerPivot != null && wheel.Steers)
            {
                wheel.SteerPivot.localRotation = Quaternion.Euler(0f, wheel.SteerAngle * Mathf.Rad2Deg, 0f);
            }

            Vector3 position = wheel.Mesh.localPosition;
            position.y = wheel.IsGrounded
                ? wheel.Offset
                : Mathf.MoveTowards(position.y, -config.WheelRadius * 0.25f, deltaTime);
            wheel.Mesh.localPosition = position;
            float degrees = Vector3.Dot(wheel.Forward, velocity) * deltaTime / config.WheelRadius * Mathf.Rad2Deg;
            wheel.Mesh.Rotate(Vector3.right, degrees, Space.Self);
        }

        private void Steer(ArcadeWheel wheel, float input, float max, float deltaTime)
        {
            float angle = wheel.SteerAngle;
            float step = config.TurnSpeed * deltaTime;
            if (input != 0f)
            {
                float next = angle + input * step;
                // Never further past the limit; if already past it (sped up mid-turn), ease back below.
                if (Mathf.Abs(next) > max && Mathf.Abs(next) > Mathf.Abs(angle))
                {
                    next = Mathf.Abs(angle) > max ? angle : Mathf.Sign(next) * max;
                }

                angle = next;
            }
            else
            {
                angle = Mathf.MoveTowards(angle, 0f, step);
            }

            if (Mathf.Abs(angle) > max)
            {
                angle = Mathf.MoveTowards(angle, Mathf.Sign(angle) * max, step);
            }

            wheel.SteerAngle = angle;
        }

        private Vector3 VelocityAt(Vector3 point)
        {
            return Body.linearVelocity + Vector3.Cross(Body.angularVelocity, point - transform.position);
        }

        private static Vector3 Centre(ArcadeWheel wheel)
        {
            return wheel.transform.position + wheel.Up * wheel.Offset;
        }

        // Spring and damper along the ground normal. It only pushes, never pulling the bicycle down.
        private void Suspend(ArcadeWheel wheel)
        {
            float length = Vector3.Distance(wheel.transform.position, wheel.GroundPoint) - config.WheelRadius;
            wheel.Offset = -length;

            float velocity = Vector3.Dot(wheel.Up, VelocityAt(wheel.GroundPoint));
            // Negative velocity is compressing; rebound is damped harder, as on real forks.
            float damping = velocity < 0f ? config.CompressionDamping : config.ReboundDamping;
            float force = Mathf.Max(0f, -config.SpringStrength * length - damping * velocity);
            Body.AddForceAtPosition(wheel.GroundNormal * force, wheel.transform.position - wheel.Up * length);
        }

        // Cancels sideways slip.
        private void Grip(ArcadeWheel wheel)
        {
            Vector3 centre = Centre(wheel);
            float slip = Vector3.Dot(wheel.Right, VelocityAt(centre));
            Body.AddForceAtPosition(-transform.right * (slip * Body.mass * -Physics.gravity.y / 4f), centre);
        }

        private static Vector3 AlongGround(ArcadeWheel wheel)
        {
            return Vector3.ProjectOnPlane(wheel.Forward, wheel.GroundNormal).normalized;
        }

        // A raycast wheel has no static friction, so a stopped bicycle would creep down a slope without this.
        private void Hold(Vector3 ground, float deltaTime)
        {
            Vector3 slide = Vector3.ProjectOnPlane(Body.linearVelocity, ground);
            Vector3 pull = Vector3.ProjectOnPlane(Physics.gravity, ground);
            Body.AddForce(-pull - slide / deltaTime, ForceMode.Acceleration);
        }

        // Capped at what would stop the bicycle this step, so holding the brake never pushes it backwards.
        private void Brake(float amount, float deltaTime)
        {
            int grounded = 0;
            foreach (ArcadeWheel wheel in wheels)
            {
                if (wheel.IsGrounded)
                {
                    grounded++;
                }
            }

            if (grounded == 0 || deltaTime <= 0f) return;

            float speed = Vector3.Dot(transform.forward, Body.linearVelocity);
            float deceleration = Mathf.Min(config.BrakeDeceleration * amount, Mathf.Abs(speed) / deltaTime);
            if (deceleration <= 0f) return;

            float perWheel = -Mathf.Sign(speed) * deceleration * Body.mass / grounded;
            foreach (ArcadeWheel wheel in wheels)
            {
                if (!wheel.IsGrounded) continue;

                Body.AddForceAtPosition(AlongGround(wheel) * perWheel, Centre(wheel));
            }
        }

        // A mass-independent spring and damper on roll and pitch, leaving yaw to the steering.
        private void Stabilise(Vector3 target)
        {
            Vector3 up = transform.up;
            Vector3 axis = Vector3.Cross(up, target);
            float angle = Vector3.Angle(up, target) * Mathf.Deg2Rad;
            float rate = 2f * Mathf.PI * config.UprightFrequency;

            Vector3 spring = axis.sqrMagnitude > 1e-8f ? axis.normalized * (angle * rate * rate) : Vector3.zero;
            Vector3 tilt = Vector3.ProjectOnPlane(Body.angularVelocity, up);
            Body.AddTorque(spring - tilt * (2f * config.UprightDamping * rate), ForceMode.Acceleration);
        }
    }
}
