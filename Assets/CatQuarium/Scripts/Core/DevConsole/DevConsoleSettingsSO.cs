using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Core.DevConsole
{
    /// Setup of the developer console window. One asset named <see cref="ResourceName"/> in a Resources folder.
    [CreateAssetMenu(fileName = ResourceName, menuName = "Cat-Quarium/Dev Console Settings")]
    public class DevConsoleSettingsSO : ScriptableObject
    {
        public const string ResourceName = "DevConsoleSettings";

        [Tooltip("Input System binding that opens and closes the console.")]
        [SerializeField] private string toggleBinding = "<Keyboard>/backquote";
        [SerializeField, Min(10)] private int maxLogLines = 200;
        [SerializeField, Min(1)] private int historyLength = 50;
        [Tooltip("How many recent frames the FPS counter's average and 1% low cover.")]
        [SerializeField, Min(10)] private int fpsSampleFrames = 1000;
        [Tooltip("How often the FPS counter's numbers update.")]
        [SerializeField, Min(0.1f)] private float fpsRefreshSeconds = 0.5f;
        [SerializeField] private PanelSettings panelSettings;
        [SerializeField] private StyleSheet styleSheet;

        public string ToggleBinding => toggleBinding;
        public int MaxLogLines => maxLogLines;
        public int HistoryLength => historyLength;
        public int FpsSampleFrames => fpsSampleFrames;
        public float FpsRefreshSeconds => fpsRefreshSeconds;
        public PanelSettings PanelSettings => panelSettings;
        public StyleSheet StyleSheet => styleSheet;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(toggleBinding))
            {
                Debug.LogError($"[{name}] The console has no toggle binding.", this);
            }
            if (panelSettings == null || styleSheet == null)
            {
                Debug.LogError($"[{name}] The console needs panel settings and a style sheet.", this);
            }
        }
    }
}
