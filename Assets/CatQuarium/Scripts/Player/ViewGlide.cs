using UnityEngine;

namespace CatQuarium.Player
{
    /// Moves the player's camera smoothly to something being used, and back to the cat's eyes afterwards.
    public class ViewGlide
    {
        private readonly Transform _eye;

        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Vector3 _fromPosition;
        private Quaternion _fromRotation;
        private float _progress = 1f;
        private bool _away;

        public ViewGlide(Camera view)
        {
            _eye = view.transform;
        }

        /// Starts a move from wherever the camera is now. Call before changing where <see cref="Update"/> aims.
        public void Begin()
        {
            // Setting off again before the camera has returned keeps the pose it was returning to.
            if (!_away && _progress >= 1f)
            {
                _homePosition = _eye.localPosition;
                _homeRotation = _eye.localRotation;
            }

            _fromPosition = _eye.position;
            _fromRotation = _eye.rotation;
            _progress = 0f;
        }

        /// Call every frame. Null aims back at the eyes.
        public void Update(Pose? target, float seconds)
        {
            _away = target.HasValue;
            if (_progress >= 1f && !_away) return;

            _progress = Mathf.Min(1f, _progress + Time.deltaTime / seconds);
            Vector3 position = _away ? target.Value.position : _eye.parent.TransformPoint(_homePosition);
            Quaternion rotation = _away ? target.Value.rotation : _eye.parent.rotation * _homeRotation;
            float eased = Mathf.SmoothStep(0f, 1f, _progress);
            _eye.SetPositionAndRotation(Vector3.Lerp(_fromPosition, position, eased),
                Quaternion.Slerp(_fromRotation, rotation, eased));
        }
    }
}
