using CatQuarium.Core.DevConsole;
using CatQuarium.Environment.Day;
using CatQuarium.Environment.Sky;
using UnityEngine;

namespace CatQuarium.Core.DevCommands
{
    /// Developer console commands for the sky.
    internal static class SkyCommands
    {
        [ConsoleCommand("Cloud Style", "Draws the clouds as Realistic or Stylized, on this machine only.")]
        private static string CloudStyleCommand(CloudStyle? style = null)
        {
            DayLighting lighting = Object.FindAnyObjectByType<DayLighting>();
            if (lighting == null)
            {
                throw new CommandException("The day has not started.");
            }

            if (style != null)
            {
                lighting.CloudStyle = style.Value;
            }

            return $"The clouds are {lighting.CloudStyle}.";
        }
    }
}
