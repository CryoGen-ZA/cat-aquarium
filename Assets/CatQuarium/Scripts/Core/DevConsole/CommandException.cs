using System;

namespace CatQuarium.Core.DevConsole
{
    /// Thrown by a console command that can't do what was asked; the message is shown to the user.
    public class CommandException : Exception
    {
        public CommandException(string message) : base(message) { }
    }
}
