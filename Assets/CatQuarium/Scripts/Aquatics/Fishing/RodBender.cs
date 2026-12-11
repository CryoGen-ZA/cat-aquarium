using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
{
    /// <summary>
    /// Moves a rod's base as if held in paws, and bends its bone chain so its tip points at a target. The bones lie
    /// along their parent's +Y, base first. Nothing runs by itself: the owner calls <see cref="Hold"/>, then
    /// <see cref="Aim"/> or <see cref="Relax"/>, once per frame so the rod and anything attached to its tip are
    /// updated in a known order.
    /// </summary>
    public class RodBender : MonoBehaviour
    {
        private const float SettleDegrees = 0.05f;
        private const int SolveIterations = 4;
        private const float HandSettle = 0.001f;

        [SerializeField] private Transform[] bones;
        [Tooltip("The end of the rod, where the line attaches.")]
        [SerializeField] private Transform tip;
        [Tooltip("Seconds the bend takes to follow its target.")]
        [SerializeField] private float smoothTime = 0.08f;

        private Quaternion[] _rest;
        private Transform _frame;
        private Vector3 _restAxis;
        private Vector3 _solved;
        private Vector3 _bend;
        private Vector3 _bendVelocity;
        private bool _bent;
        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private Vector2 _hand;
        private Vector2 _handVelocity;

        /// The end of the rod, where the line attaches.
        public Transform Tip => tip;

        private void Awake()
        {
            _rest = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                _rest[i] = bones[i].localRotation;
            }

            _restPosition = transform.localPosition;
            _restRotation = transform.localRotation;
            _frame = bones[0].parent;
            _restAxis = _rest[0] * Vector3.up;
        }

        /// <summary>
        /// Pulls the rod's base toward the input and turns it that way, like paws moving the handle. The turn is about
        /// the handle end. Call before <see cref="Aim"/>, which then bends the rod to keep pointing at its target.
        /// </summary>
        /// <param name="view">The camera, whose right and up give the meaning of the input.</param>
        /// <param name="input">Right and up, up to length one. Zero lets the rod return to rest.</param>
        /// <param name="reach">How far, in metres, the base moves at full input.</param>
        /// <param name="turnDegrees">How far the rod turns at full input.</param>
        /// <param name="smoothTime">Seconds the paws take to follow the input.</param>
        /// <param name="deltaTime">Seconds since the last call.</param>
        public void Hold(Transform view, Vector2 input, float reach, float turnDegrees, float smoothTime,
            float deltaTime)
        {
            if (input == Vector2.zero && _hand == Vector2.zero) return;

            _hand = Vector2.SmoothDamp(_hand, input, ref _handVelocity, smoothTime, float.MaxValue, deltaTime);
            if (input == Vector2.zero && _hand.sqrMagnitude < HandSettle * HandSettle)
            {
                _hand = Vector2.zero;
                _handVelocity = Vector2.zero;
                transform.SetLocalPositionAndRotation(_restPosition, _restRotation);
                return;
            }

            Transform parent = transform.parent;
            Vector3 push = (view.right * _hand.x + view.up * _hand.y) * reach;
            Quaternion turn = Quaternion.AngleAxis(_hand.x * turnDegrees, view.up)
                              * Quaternion.AngleAxis(-_hand.y * turnDegrees, view.right);
            Quaternion parentRotation = parent.rotation;
            transform.SetLocalPositionAndRotation(_restPosition + parent.InverseTransformVector(push),
                Quaternion.Inverse(parentRotation) * turn * parentRotation * _restRotation);
        }

        /// <summary>
        /// Bends the rod so its tip points at a world position, as far as the limit allows.
        /// </summary>
        /// <param name="target">Where the tip should point.</param>
        /// <param name="maxDegrees">The most the rod may bend along its whole length.</param>
        /// <param name="deltaTime">Seconds since the last call.</param>
        public void Aim(Vector3 target, float maxDegrees, float deltaTime)
        {
            Vector3 local = _frame.InverseTransformPoint(target);
            for (int i = 0; i < SolveIterations; i++)
            {
                // Bending moves the tip, so the direction to the target is measured from where the tip ends up.
                Pose(_solved);
                Vector3 direction = local - _frame.InverseTransformPoint(tip.position);
                _solved = BendToward(direction, maxDegrees);
            }

            Smooth(_solved, deltaTime);
        }

        /// Lets the rod spring back straight.
        public void Relax(float deltaTime)
        {
            if (!_bent) return;

            _solved = Vector3.zero;
            Smooth(_solved, deltaTime);
        }

        // The bend as an axis scaled by its angle in degrees, perpendicular to the rod.
        private Vector3 BendToward(Vector3 direction, float maxDegrees)
        {
            Vector3 axis = Vector3.Cross(_restAxis, direction);
            if (axis.sqrMagnitude < 1e-8f) return Vector3.zero;

            float degrees = Mathf.Min(Vector3.Angle(_restAxis, direction), maxDegrees);
            return axis.normalized * degrees;
        }

        private void Smooth(Vector3 target, float deltaTime)
        {
            _bend = Vector3.SmoothDamp(_bend, target, ref _bendVelocity, smoothTime, float.MaxValue, deltaTime);
            _bent = _bend.magnitude > SettleDegrees || target.magnitude > SettleDegrees;
            if (!_bent)
            {
                _bend = Vector3.zero;
                _bendVelocity = Vector3.zero;
            }

            Pose(_bend);
        }

        // Later bones bend more, so the handle stays stiff and the tip curls. The angles add up along the chain, so
        // the last bone ends up turned by the whole bend.
        private void Pose(Vector3 bend)
        {
            float degrees = bend.magnitude;
            Vector3 axis = degrees > 0f ? bend / degrees : Vector3.up;
            int count = bones.Length;
            float weightSum = count * (count + 1) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                float share = degrees * (i + 1) / weightSum;
                bones[i].localRotation = _rest[i] * Quaternion.AngleAxis(share, axis);
            }
        }
    }
}
