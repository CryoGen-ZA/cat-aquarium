using UnityEngine;

namespace CatQuarium.Environment.Vehicles
{
    /// <summary>
    /// Visual-only lean into corners, ported from Delivery Mayhem. The physics body stays upright; only the visuals
    /// under <c>leanPivot</c> roll, from the front wheel angle and speed, so every machine computes the same lean.
    /// </summary>
    [RequireComponent(typeof(BicycleMotor))]
    public class BikeLean : MonoBehaviour
    {
        private const float VelocityWindow = 0.1f;

        [SerializeField] private Transform leanPivot;

        private readonly ObservedVelocity _velocity = new ObservedVelocity(VelocityWindow);
        private BicycleMotor _motor;
        private Vector3 _lastPosition;
        private float _lean;
        private float _leanVelocity;

        private void Awake()
        {
            _motor = GetComponent<BicycleMotor>();
            _lastPosition = transform.position;
        }

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f) return;

            BicycleSO config = _motor.Config;
            Vector3 position = transform.position;
            // A jump this large is a teleport.
            if ((position - _lastPosition).magnitude > Mathf.Max(100f * deltaTime, 5f))
            {
                _velocity.Reset();
            }

            _lastPosition = position;
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            float speed = Vector3.Dot(_velocity.Sample(position, Time.time), forward);

            // The turn the steer angle makes: a = v² · tan δ / wheelbase.
            float sideways = Mathf.Abs(speed) >= config.MinLeanSpeed
                ? speed * Mathf.Abs(speed) * Mathf.Tan(_motor.SteerAngle) / _motor.Wheelbase
                : 0f;
            float ramp = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(config.MinLeanSpeed, config.FullLeanSpeed, Mathf.Abs(speed)));
            float target = Mathf.Atan(sideways / -Physics.gravity.y) * Mathf.Rad2Deg * ramp;
            target = Mathf.Clamp(target, -config.MaxLeanAngle, config.MaxLeanAngle);

            bool recovering = Mathf.Abs(target) < Mathf.Abs(_lean);
            _lean = Mathf.SmoothDamp(_lean, target, ref _leanVelocity,
                recovering ? config.RecoverSmoothTime : config.LeanSmoothTime,
                recovering ? config.MaxRecoverRate : config.MaxLeanRate, deltaTime);
            // Positive local Z rolls left.
            leanPivot.localRotation = Quaternion.Euler(0f, 0f, -_lean);
        }
    }
}
