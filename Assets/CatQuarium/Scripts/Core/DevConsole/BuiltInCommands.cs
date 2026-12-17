using System.Text;

namespace CatQuarium.Core.DevConsole
{
    internal static class BuiltInCommands
    {
        [ConsoleCommand("Help", "Lists the commands.")]
        private static string Help()
        {
            var text = new StringBuilder();
            foreach (ConsoleCommand command in DevConsole.Registry.Commands)
            {
                if (text.Length > 0)
                {
                    text.Append('\n');
                }
                text.Append(command.Usage).Append("  -  ").Append(command.Help);
            }
            return text.ToString();
        }

        [ConsoleCommand("FPS", "Shows or hides the frame rate counter (current, average, 1% low). On or off sets it, nothing toggles.")]
        private static string Fps(bool? show = null)
        {
            DevConsole.SetFpsVisible(show ?? !DevConsole.FpsVisible);
            return DevConsole.FpsVisible ? "FPS counter on." : "FPS counter off.";
        }

        [ConsoleCommand("Clear", "Clears the console.")]
        private static void Clear() => DevConsole.Clear();
    }
}
