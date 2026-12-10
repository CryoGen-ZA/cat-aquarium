using UnityEngine.UIElements;

namespace CatQuarium.Shop.Computer
{
    /// Builds the lines and cells of the tables the computer's apps show.
    internal static class ComputerTable
    {
        internal static VisualElement AddLine(VisualElement parent, string style)
        {
            VisualElement line = new VisualElement();
            line.AddToClassList("stock-line");
            line.AddToClassList(style);
            parent.Add(line);
            return line;
        }

        internal static Label AddCell(VisualElement line, string text, string style)
        {
            Label cell = new Label(text);
            cell.AddToClassList(style);
            line.Add(cell);
            return cell;
        }
    }
}
