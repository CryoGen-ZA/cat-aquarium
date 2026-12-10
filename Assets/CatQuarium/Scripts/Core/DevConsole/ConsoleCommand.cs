using System;
using System.Reflection;
using System.Text;

namespace CatQuarium.Core.DevConsole
{
    /// A registered console command.
    public sealed class ConsoleCommand
    {
        internal ConsoleCommand(string[] words, string help, MethodInfo method)
        {
            Words = words;
            Name = string.Join(" ", words);
            Help = help;
            Method = method;
            Parameters = method.GetParameters();
            Usage = BuildUsage();
        }

        public string Name { get; }
        public string Help { get; }
        /// The name followed by its arguments: &lt;required&gt; and [optional].
        public string Usage { get; }
        internal string[] Words { get; }
        internal MethodInfo Method { get; }
        internal ParameterInfo[] Parameters { get; }

        internal static bool IsOptional(ParameterInfo parameter)
            => parameter.HasDefaultValue || Nullable.GetUnderlyingType(parameter.ParameterType) != null;

        private string BuildUsage()
        {
            var usage = new StringBuilder(Name);
            foreach (ParameterInfo parameter in Parameters)
            {
                bool optional = IsOptional(parameter);
                usage.Append(optional ? " [" : " <").Append(parameter.Name).Append(optional ? ']' : '>');
            }
            return usage.ToString();
        }
    }
}
