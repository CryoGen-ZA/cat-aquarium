using CatQuarium.Shop.Building;
using CatQuarium.Shop.Cleaning;
using CatQuarium.Core.DevConsole;
using UnityEngine;

namespace CatQuarium.Core.DevCommands
{
    internal static class DirtCommands
    {
        [ConsoleCommand("Add Dirt", "Leaves grime around the shop floor. Host only.")]
        private static string AddDirt(int count)
        {
            ShopDirt dirt = Find();
            BuildArea area = Object.FindAnyObjectByType<BuildArea>();
            for (int i = 0; i < Mathf.Min(count, dirt.Config.MostSpots); i++)
            {
                dirt.Add(area.PointAt(new Vector2(Random.value, Random.value)), Random.value * 360f);
            }

            return $"The floor now has {dirt.Total} dirt on it.";
        }

        [ConsoleCommand("Clean Floor", "Removes all dirt from the shop floor. Host only.")]
        private static string CleanFloor()
        {
            Find().Clear();
            return "The floor is clean.";
        }

        private static ShopDirt Find()
        {
            HostOnly.Require();
            ShopDirt dirt = Object.FindAnyObjectByType<ShopDirt>();
            if (dirt == null)
            {
                throw new CommandException("There is no shop floor to dirty.");
            }

            return dirt;
        }
    }
}
