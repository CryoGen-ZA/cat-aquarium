using System;
using UnityEngine.Scripting;

namespace CatQuarium.Core.DevConsole
{
    /// <summary>
    /// Makes a static method a developer console command; it is found automatically. Its parameters become the
    /// command's arguments (string, int, float, bool, enum; nullable or with a default value to be optional), and a
    /// returned string is printed. Throw <see cref="CommandException"/> to report a failure.
    /// </summary>
    /// <remarks>Derives from <see cref="PreserveAttribute"/> because nothing else references command methods.</remarks>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ConsoleCommandAttribute : PreserveAttribute
    {
        public ConsoleCommandAttribute(string name, string help)
        {
            Name = name;
            Help = help;
        }

        /// What is typed to run it; may be several words. Case doesn't matter.
        public string Name { get; }
        /// One line shown by the Help command.
        public string Help { get; }
    }
}
