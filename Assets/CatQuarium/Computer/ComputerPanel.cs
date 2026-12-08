using CatQuarium.Interaction;
using CatQuarium.Stock;
using CatQuarium.Upgrades;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Computer
{
    /// <summary>
    /// The local player sitting at the computer: the camera moves up to the monitor and the cursor works its desktop.
    /// E or Escape leaves.
    /// </summary>
    public class ComputerPanel : InteractionPanel
    {
        [SerializeField] private Camera view;
        [SerializeField] private PlayerCarrier carrier;
        [SerializeField] private PlayerUpgrades upgrades;
        [SerializeField] private float glideSeconds = 0.35f;
        [Tooltip("Share of the view's height the monitor fills.")]
        [SerializeField, Range(0.3f, 1f)] private float fill = 0.88f;

        private ComputerTerminal _terminal;
        private Vector3 _eyePosition;
        private Quaternion _eyeRotation;
        private Vector3 _fromPosition;
        private Quaternion _fromRotation;
        private float _glide = 1f;

        protected override string PanelName => "computerPanel";

        private void OnEnable()
        {
            Hide();
        }

        private void LateUpdate()
        {
            // Here, after the controller's update, so that the same press does not also free the cursor.
            if (_terminal != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }

            Glide();
        }

        private void OnDisable()
        {
            if (_terminal != null)
            {
                Close();
            }
        }

        /// Starts using a terminal, unless another screen is open.
        public bool TryUse(ComputerTerminal terminal)
        {
            if (!isActiveAndEnabled || !TryOpenPanel()) return false;

            Transform eye = view.transform;
            // Walking back before the camera has returned keeps the pose it was returning to.
            if (_glide >= 1f)
            {
                _eyePosition = eye.localPosition;
                _eyeRotation = eye.localRotation;
            }

            _terminal = terminal;
            StartGlide();
            ShowHud(false);
            terminal.Desktop.Open(view, carrier, upgrades);
            return true;
        }

        /// Stops using the computer.
        public void Leave()
        {
            Close();
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            ComputerTerminal terminal = _terminal;
            _terminal = null;
            if (terminal == null) return;

            StartGlide();
            ShowHud(true);
            terminal.Desktop.ShowIdle(false);
            terminal.Left();
        }

        private void StartGlide()
        {
            _fromPosition = view.transform.position;
            _fromRotation = view.transform.rotation;
            _glide = 0f;
        }

        // Towards the monitor while at the computer, and back to the cat's eyes afterwards.
        private void Glide()
        {
            if (_glide >= 1f && _terminal == null) return;

            _glide = Mathf.Min(1f, _glide + Time.deltaTime / glideSeconds);
            Transform eye = view.transform;
            Vector3 position;
            Quaternion rotation;
            if (_terminal != null)
            {
                Transform screen = _terminal.Desktop.Screen;
                float halfHeight = screen.lossyScale.y * 0.5f;
                float distance = halfHeight / (Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * fill);
                position = screen.position - screen.forward * distance;
                rotation = screen.rotation;
            }
            else
            {
                position = eye.parent.TransformPoint(_eyePosition);
                rotation = eye.parent.rotation * _eyeRotation;
            }

            float eased = Mathf.SmoothStep(0f, 1f, _glide);
            eye.SetPositionAndRotation(Vector3.Lerp(_fromPosition, position, eased),
                Quaternion.Slerp(_fromRotation, rotation, eased));
        }

        // The rest of the HUD would lie over the monitor. A class of its own, leaving what each part hides alone.
        private void ShowHud(bool show)
        {
            VisualElement panel = Panel;
            if (panel?.parent == null) return;

            foreach (VisualElement part in panel.parent.Children())
            {
                if (part != panel)
                {
                    part.EnableInClassList("covered", !show);
                }
            }
        }
    }
}
