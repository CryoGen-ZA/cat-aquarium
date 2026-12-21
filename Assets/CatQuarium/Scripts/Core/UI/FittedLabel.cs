using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Core.UI
{
    /// Fits standard-renderer text to a fixed surface, preserving the line breaks on the label.
    [UxmlElement]
    internal partial class FittedLabel : Label
    {
        public FittedLabel()
        {
            RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        public override string text
        {
            get => base.text;
            set
            {
                if (base.text == value) return;

                base.text = value;
                Fit();
            }
        }

        private void Fit()
        {
            Rect area = contentRect;
            if (panel == null || !(area.width > 0 && area.height > 0) || string.IsNullOrEmpty(text)) return;

            // Standard text has no best-fit mode. Scale the finished line without changing layout.
            Vector2 size = MeasureTextSize(text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined);
            if (size.x <= 0 || size.y <= 0) return;

            float factor = Mathf.Min(1f, Mathf.Min(area.width / size.x, area.height / size.y));
            style.scale = new Scale(new Vector3(factor, factor, 1f));
        }
    }
}
