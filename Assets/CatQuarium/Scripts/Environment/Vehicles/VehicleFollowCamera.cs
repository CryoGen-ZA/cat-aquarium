using UnityEngine;

namespace CatQuarium.Environment.Vehicles
{
    /// A chase camera, ported from Delivery Mayhem: trails a vehicle, or orbits it for a passenger looking around.
    // After the rider has been moved to the vehicle, as the camera is the rider's own.
    [DefaultExecutionOrder(100)]
    public class VehicleFollowCamera : MonoBehaviour
    {
        private Transform _target;
        private BicycleSO _config;

        /// Whether to orbit at <see cref="Yaw"/> and <see cref="Pitch"/> instead of trailing.
        public bool Orbit { get; set; }

        public float Yaw { get; set; }
        public float Pitch { get; set; }

        private void LateUpdate()
        {
            if (_target == null) return;

            if (Orbit)
            {
                Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
                Vector3 centre = _target.position + Vector3.up * _config.PassengerCameraHeight;
                transform.SetPositionAndRotation(
                    centre - rotation * Vector3.forward * _config.PassengerCameraDistance, rotation);
                return;
            }

            transform.position = _target.position - _target.forward * _config.CameraDistance
                + Vector3.up * _config.CameraHeight;
            transform.LookAt(_target.position, Vector3.up);
            transform.rotation = Quaternion.Euler(transform.eulerAngles + new Vector3(_config.CameraTilt, 0f, 0f));
        }

        /// Starts following, or stops when the target is null.
        public void Follow(Transform target, BicycleSO config)
        {
            _target = target;
            _config = config;
            enabled = target != null;
        }
    }
}
