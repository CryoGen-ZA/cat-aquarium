using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace CatQuarium.Core.DevConsole
{
    /// Holds the console commands and runs typed lines against them.
    public sealed class CommandRegistry
    {
        private static readonly char[] Separators = { ' ', '\t' };

        private readonly List<ConsoleCommand> _commands = new();

        /// Commands sorted by name.
        public IReadOnlyList<ConsoleCommand> Commands => _commands;

        /// <summary>
        /// Adds every <see cref="ConsoleCommandAttribute"/> method in this module and in the assemblies that reference
        /// it. Test assemblies are skipped.
        /// </summary>
        public void DiscoverIn(IEnumerable<Assembly> assemblies)
        {
            Assembly own = typeof(CommandRegistry).Assembly;
            string ownName = own.GetName().Name;
            foreach (Assembly assembly in assemblies)
            {
                if (assembly == own || (References(assembly, ownName) && !References(assembly, "nunit.framework")))
                {
                    AddFrom(assembly);
                }
            }
        }

        /// <summary>Registers a command. A method that can't be one is reported and ignored.</summary>
        /// <param name="name">What is typed to run it; may be several words.</param>
        /// <param name="help">One line description.</param>
        /// <param name="method">Static method to call.</param>
        public void Add(string name, string help, MethodInfo method)
        {
            string[] words = Split(name);
            string problem = Validate(words, method);
            if (problem != null)
            {
                Debug.LogError($"[DevConsole] Command '{name}' on {method.DeclaringType?.Name}.{method.Name} {problem}.");
                return;
            }
            var command = new ConsoleCommand(words, help, method);
            int index = _commands.FindIndex(c => string.Compare(c.Name, command.Name, StringComparison.OrdinalIgnoreCase) > 0);
            _commands.Insert(index < 0 ? _commands.Count : index, command);
        }

        /// Runs a typed line: a command name followed by its arguments, separated by spaces.
        public CommandResult Execute(string line)
        {
            string[] tokens = Split(line);
            if (tokens.Length == 0) return CommandResult.Success(string.Empty);

            ConsoleCommand command = Find(tokens);
            if (command == null) return CommandResult.Failure($"Unknown command '{line.Trim()}'. Type Help for a list.");

            if (!TryBindArguments(command, tokens, out object[] arguments, out string error))
            {
                return CommandResult.Failure($"{error} Usage: {command.Usage}");
            }

            try
            {
                return CommandResult.Success(command.Method.Invoke(null, arguments) as string);
            }
            catch (TargetInvocationException e) when (e.InnerException is CommandException)
            {
                return CommandResult.Failure(e.InnerException.Message);
            }
            catch (TargetInvocationException e)
            {
                Debug.LogException(e.InnerException);
                return CommandResult.Failure($"{command.Name} threw {e.InnerException?.GetType().Name}; see the Unity log.");
            }
        }

        /// <summary>
        /// Completes a partly typed command name. Each typed word has to start the word at the same place in the name,
        /// ignoring case. A single match is filled in; several extend the line to what their names share.
        /// </summary>
        /// <param name="line">The input line so far; arguments are not completed.</param>
        public Completion Complete(string line)
        {
            line ??= string.Empty;
            string[] tokens = Split(line);
            var matches = new List<ConsoleCommand>();
            foreach (ConsoleCommand command in _commands)
            {
                if (CouldBe(tokens, command.Words))
                {
                    matches.Add(command);
                }
            }

            if (matches.Count == 0 || tokens.Length == 0) return new Completion(line, matches);
            if (matches.Count == 1)
            {
                ConsoleCommand only = matches[0];
                return new Completion(only.Parameters.Length > 0 ? only.Name + " " : only.Name, matches);
            }

            string shared = SharedStart(matches);
            // Never shorten what was typed: "s d" matches names that only share their first letter.
            return new Completion(shared.Length >= line.Length ? shared : line, matches);
        }

        private void AddFrom(Assembly assembly)
        {
            // Instance methods are included so that a misplaced attribute is reported.
            const BindingFlags Flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public |
                                       BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (Type type in assembly.GetTypes())
            {
                foreach (MethodInfo method in type.GetMethods(Flags))
                {
                    var attribute = method.GetCustomAttribute<ConsoleCommandAttribute>();
                    if (attribute != null)
                    {
                        Add(attribute.Name, attribute.Help, method);
                    }
                }
            }
        }

        /// The command with the longest name that starts the line, or null.
        private ConsoleCommand Find(string[] tokens)
        {
            ConsoleCommand best = null;
            foreach (ConsoleCommand command in _commands)
            {
                if ((best == null || command.Words.Length > best.Words.Length) && StartsWith(tokens, command.Words))
                {
                    best = command;
                }
            }
            return best;
        }

        private string Validate(string[] words, MethodInfo method)
        {
            if (words.Length == 0) return "has an empty name";
            if (!method.IsStatic) return "must be static";
            foreach (ParameterInfo parameter in method.GetParameters())
            {
                Type type = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
                if (type != typeof(string) && type != typeof(int) && type != typeof(float) && type != typeof(bool) &&
                    !type.IsEnum)
                {
                    return $"has a parameter of unsupported type {type.Name}";
                }
            }
            foreach (ConsoleCommand command in _commands)
            {
                if (command.Words.Length == words.Length && StartsWith(words, command.Words)) return "is already registered";
            }
            return null;
        }

        private static bool TryBindArguments(ConsoleCommand command, string[] tokens, out object[] arguments,
            out string error)
        {
            ParameterInfo[] parameters = command.Parameters;
            int first = command.Words.Length;
            int given = tokens.Length - first;
            arguments = new object[parameters.Length];
            error = null;
            if (given > parameters.Length)
            {
                error = "Too many arguments.";
                return false;
            }

            for (int i = 0; i < parameters.Length; i++)
            {
                ParameterInfo parameter = parameters[i];
                if (i >= given)
                {
                    if (!ConsoleCommand.IsOptional(parameter))
                    {
                        error = $"Missing {parameter.Name}.";
                        return false;
                    }
                    arguments[i] = parameter.HasDefaultValue ? parameter.DefaultValue : null;
                    continue;
                }
                Type type = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
                if (!TryConvert(tokens[first + i], type, out arguments[i]))
                {
                    error = $"'{tokens[first + i]}' is not a valid {parameter.Name}.";
                    return false;
                }
            }
            return true;
        }

        private static bool TryConvert(string text, Type type, out object value)
        {
            value = null;
            if (type == typeof(string))
            {
                value = text;
            }
            else if (type == typeof(int))
            {
                if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                {
                    value = number;
                }
            }
            else if (type == typeof(float))
            {
                if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float number))
                {
                    value = number;
                }
            }
            else if (type == typeof(bool))
            {
                switch (text.ToLowerInvariant())
                {
                    case "true" or "on" or "1":
                        value = true;
                        break;
                    case "false" or "off" or "0":
                        value = false;
                        break;
                }
            }
            else if (Enum.TryParse(type, text, true, out object member) && Enum.IsDefined(type, member))
            {
                value = member;
            }
            return value != null;
        }

        private static string[] Split(string text)
            => (text ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries);

        private static bool StartsWith(string[] tokens, string[] words)
        {
            if (tokens.Length < words.Length) return false;
            for (int i = 0; i < words.Length; i++)
            {
                if (!string.Equals(tokens[i], words[i], StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }

        private static bool CouldBe(string[] tokens, string[] words)
        {
            if (tokens.Length > words.Length) return false;
            for (int i = 0; i < tokens.Length; i++)
            {
                if (!words[i].StartsWith(tokens[i], StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }

        private static string SharedStart(List<ConsoleCommand> commands)
        {
            string shared = commands[0].Name;
            foreach (ConsoleCommand command in commands)
            {
                int length = 0;
                while (length < shared.Length && length < command.Name.Length &&
                       char.ToUpperInvariant(shared[length]) == char.ToUpperInvariant(command.Name[length]))
                {
                    length++;
                }
                shared = shared.Substring(0, length);
            }
            return shared;
        }

        private static bool References(Assembly assembly, string name)
        {
            foreach (AssemblyName reference in assembly.GetReferencedAssemblies())
            {
                if (reference.Name == name) return true;
            }
            return false;
        }
    }
}
