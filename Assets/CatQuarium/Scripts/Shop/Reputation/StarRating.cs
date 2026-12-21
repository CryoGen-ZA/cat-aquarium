using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Reputation
{
    /// Five stars in a row, filled from the left to show a score out of five.
    public class StarRating : VisualElement
    {
        private const int Stars = 5;
        private const int Points = 10;
        private const float InnerRadius = 0.45f;
        private static readonly Color Filled = new Color32(255, 194, 82, 255);
        private static readonly Color Empty = new Color32(126, 150, 141, 255);

        private readonly VisualElement _filled = new VisualElement();
        private readonly float _size;

        /// <param name="size">The width and height of one star, in pixels.</param>
        public StarRating(float size)
        {
            _size = size;
            pickingMode = PickingMode.Ignore;
            style.width = size * Stars;
            style.height = size;
            Add(Row(Empty));

            // The filled stars lie over the empty ones, cut off at the score.
            _filled.pickingMode = PickingMode.Ignore;
            _filled.style.position = Position.Absolute;
            _filled.style.height = size;
            _filled.style.overflow = Overflow.Hidden;
            _filled.Add(Row(Filled));
            Add(_filled);
        }

        /// Shows a score from 0 to 5.
        public void Show(float score)
        {
            // Whole stars take their full width, so a part star is cut where it should be.
            _filled.style.width = Mathf.Clamp(score, 0f, Stars) * _size;
        }

        private VisualElement Row(Color colour)
        {
            VisualElement row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.position = Position.Absolute;
            row.style.width = _size * Stars;
            row.style.height = _size;
            row.generateVisualContent += context => Draw(context.painter2D, colour);
            return row;
        }

        private void Draw(Painter2D painter, Color colour)
        {
            painter.fillColor = colour;
            float radius = _size * 0.5f;
            for (int star = 0; star < Stars; star++)
            {
                Vector2 centre = new Vector2((star + 0.5f) * _size, radius);
                painter.BeginPath();
                for (int i = 0; i < Points; i++)
                {
                    float angle = i * Mathf.PI * 2f / Points - Mathf.PI * 0.5f;
                    float reach = i % 2 == 0 ? radius : radius * InnerRadius;
                    Vector2 point = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach;
                    if (i == 0)
                    {
                        painter.MoveTo(point);
                    }
                    else
                    {
                        painter.LineTo(point);
                    }
                }

                painter.ClosePath();
                painter.Fill();
            }
        }
    }
}
