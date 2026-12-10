namespace CatQuarium.Core.DevConsole
{
    /// Outcome of running a console line.
    public readonly struct CommandResult
    {
        private CommandResult(bool succeeded, string message)
        {
            Succeeded = succeeded;
            Message = message;
        }

        public bool Succeeded { get; }
        /// Text to show; may be empty.
        public string Message { get; }

        public static CommandResult Success(string message) => new(true, message ?? string.Empty);

        public static CommandResult Failure(string message) => new(false, message);
    }
}
