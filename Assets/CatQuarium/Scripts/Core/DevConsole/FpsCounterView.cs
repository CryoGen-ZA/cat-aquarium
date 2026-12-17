using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Core.DevConsole
{
    /// The frame rate readout in the top right corner. Runs only while it is shown.
    internal sealed class FpsCounterView : MonoBehaviour
    {
        private FrameStats _stats;
        private Label _label;
        private float _refreshSeconds;
        private float _intervalSeconds;
        private int _intervalFrames;

        /// Adds the readout to the console's document, whose root already carries the console style sheet.
        internal void Build(DevConsoleSettingsSO settings)
        {
            _stats = new FrameStats(settings.FpsSampleFrames);
            _refreshSeconds = settings.FpsRefreshSeconds;

            _label = new Label();
            _label.AddToClassList("dev-fps");
            _label.pickingMode = PickingMode.Ignore;
            _label.style.display = DisplayStyle.None;
            GetComponent<UIDocument>().rootVisualElement.Add(_label);

            enabled = false;
            DevConsole.FpsVisibleChanged += OnVisibleChanged;
        }

        private void Update()
        {
            float seconds = Time.unscaledDeltaTime;
            _stats.Add(seconds);
            _intervalSeconds += seconds;
            _intervalFrames++;
            if (_intervalSeconds < _refreshSeconds) return;

            // Refreshed a few times a second, so the text is built that often rather than every frame.
            _label.text = $"{_intervalFrames / _intervalSeconds:0} FPS\navg {_stats.AverageFps:0}\n"
                + $"1% low {_stats.OnePercentLowFps:0}";
            _intervalSeconds = 0f;
            _intervalFrames = 0;
        }

        private void OnDestroy()
        {
            DevConsole.FpsVisibleChanged -= OnVisibleChanged;
        }

        private void OnVisibleChanged(bool visible)
        {
            _stats.Clear();
            _intervalSeconds = 0f;
            _intervalFrames = 0;
            _label.text = "...";
            _label.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            enabled = visible;
        }
    }
}
