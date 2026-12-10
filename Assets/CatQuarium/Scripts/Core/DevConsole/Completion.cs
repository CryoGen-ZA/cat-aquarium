using System.Collections.Generic;

namespace CatQuarium.Core.DevConsole
{
    /// Result of completing a partly typed command name.
    public readonly struct Completion
    {
        internal Completion(string line, IReadOnlyList<ConsoleCommand> matches)
        {
            Line = line;
            Matches = matches;
        }

        /// What the input line should now read.
        public string Line { get; }
        /// The commands the typed text could mean, sorted by name.
        public IReadOnlyList<ConsoleCommand> Matches { get; }
    }
}
