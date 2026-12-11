using CatQuarium.Core.DevConsole;
using CatQuarium.Shop.Staff;
using UnityEngine;

namespace CatQuarium.Core.DevCommands
{
    internal static class HiringCommands
    {
        [ConsoleCommand("Send Applicant", "Has someone reply to the job listing now. Host only.")]
        private static string SendApplicant()
        {
            ShopHiring hiring = Find();
            if (hiring.State.Stage == HiringStage.Hired || hiring.State.Stage == HiringStage.Applied)
            {
                throw new CommandException($"{hiring.State.Name} has already applied.");
            }

            hiring.SendApplicant();
            return $"{hiring.State.Name} replied. Answer them on the shop computer.";
        }

        [ConsoleCommand("Start Shift", "Starts the new worker today instead of tomorrow. Host only.")]
        private static string StartShift()
        {
            ShopHiring hiring = Find();
            if (!hiring.StartShift())
            {
                throw new CommandException("Nobody has applied or been hired.");
            }

            return hiring.IsWorkingHours
                ? $"{hiring.State.Name} is on the way."
                : $"{hiring.State.Name} starts today, but it is night.";
        }

        private static ShopHiring Find()
        {
            HostOnly.Require();
            ShopHiring hiring = Object.FindAnyObjectByType<ShopHiring>();
            if (hiring == null)
            {
                throw new CommandException("There is no shop to hire for.");
            }

            return hiring;
        }
    }
}
