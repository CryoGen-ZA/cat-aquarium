using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Core.UI
{
    /// A slice of a ring, filling its element and drawn in its text colour. Angles are in degrees clockwise from the
    /// right.
    [UxmlElement]
    public partial class PieSlice : VisualElement
    {
        // The hole, as a share of the whole.
        private const float InnerShare = 0.54f;

        public PieSlice()
        {
            generateVisualContent += Draw;
        }

        [UxmlAttribute] public float StartAngle { get; set; }
        [UxmlAttribute] public float Sweep { get; set; } = 90f;

        private void Draw(MeshGenerationContext context)
        {
            Vector2 centre = contentRect.center;
            float radius = Mathf.Min(contentRect.width, contentRect.height) * 0.5f;
            Angle from = Angle.Degrees(StartAngle);
            Angle to = Angle.Degrees(StartAngle + Sweep);

            Painter2D painter = context.painter2D;
            painter.fillColor = resolvedStyle.color;
            painter.BeginPath();
            painter.Arc(centre, radius, from, to);
            painter.Arc(centre, radius * InnerShare, to, from, ArcDirection.CounterClockwise);
            painter.ClosePath();
            painter.Fill();
        }
    }
}
