using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatQuarium.Core.DevConsole.Tests.Editor
{
    public class CommandRegistryTests
    {
        private CommandRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _registry = new CommandRegistry();
            Add("Spawn", nameof(Short));
            Add("Spawn Entity", nameof(Spawn));
            Add("Set Count", nameof(SetCount));
            Add("Freeze", nameof(Freeze));
            Add("Fail", nameof(Fail));
        }

        [Test]
        public void LongestNameWinsIgnoringCase()
        {
            Assert.AreEqual("puddle 12", _registry.Execute("sPaWn ENTITY puddle").Message);
            Assert.AreEqual("short other", _registry.Execute("spawn other").Message);
        }

        [Test]
        public void ConvertsArgumentsAndFillsDefaults()
        {
            Assert.AreEqual("chaser 7.5", _registry.Execute("  Spawn   Entity chaser 7.5 ").Message);
            Assert.AreEqual("count 4", _registry.Execute("set count 4").Message);
        }

        [TestCase("freeze", "toggle")]
        [TestCase("freeze on", "True")]
        [TestCase("freeze off", "False")]
        public void NullableArgumentIsOptional(string line, string expected)
        {
            Assert.AreEqual(expected, _registry.Execute(line).Message);
        }

        [TestCase("set count", "Missing count. Usage: Set Count <count>")]
        [TestCase("set count many", "'many' is not a valid count. Usage: Set Count <count>")]
        [TestCase("set count 1 2", "Too many arguments. Usage: Set Count <count>")]
        [TestCase("dance", "Unknown command 'dance'. Type Help for a list.")]
        [TestCase("fail", "Not now.")]
        public void ReportsFailures(string line, string expected)
        {
            CommandResult result = _registry.Execute(line);

            Assert.IsFalse(result.Succeeded);
            Assert.AreEqual(expected, result.Message);
        }

        [TestCase("set", "Set Count ", "Set Count")]
        [TestCase("s c", "Set Count ", "Set Count")]
        [TestCase("fa", "Fail", "Fail")]
        [TestCase("sp", "Spawn", "Spawn,Spawn Entity")]
        [TestCase("spawn ", "spawn ", "Spawn,Spawn Entity")]
        [TestCase("s", "S", "Set Count,Spawn,Spawn Entity")]
        [TestCase("f", "F", "Fail,Freeze")]
        [TestCase("s d", "s d", "")]
        [TestCase("", "", "Fail,Freeze,Set Count,Spawn,Spawn Entity")]
        [TestCase("dance", "dance", "")]
        [TestCase("set count 4", "set count 4", "")]
        public void CompletesCommandNames(string typed, string expectedLine, string expectedMatches)
        {
            Completion completion = _registry.Complete(typed);

            Assert.AreEqual(expectedLine, completion.Line);
            Assert.AreEqual(expectedMatches, string.Join(",", completion.Matches.Select(c => c.Name)));
        }

        [Test]
        public void RejectsDuplicateNames()
        {
            LogAssert.Expect(LogType.Error, new Regex("already registered"));

            Add("set COUNT", nameof(SetCount));

            Assert.AreEqual(5, _registry.Commands.Count);
        }

        [Test]
        public void RejectsUnsupportedParameters()
        {
            LogAssert.Expect(LogType.Error, new Regex("unsupported type"));

            Add("Bad", nameof(Unsupported));

            Assert.AreEqual(5, _registry.Commands.Count);
        }

        [Test]
        public void DiscoversAttributedCommandsButNotFromTests()
        {
            var registry = new CommandRegistry();

            registry.DiscoverIn(new[] { typeof(CommandRegistry).Assembly, typeof(CommandRegistryTests).Assembly });

            CollectionAssert.AreEqual(new[] { "Clear", "FPS", "Help" }, registry.Commands.Select(c => c.Name).ToArray());
        }

        private void Add(string name, string method)
        {
            _registry.Add(name, string.Empty,
                typeof(CommandRegistryTests).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic));
        }

        private static string Short(string id) => "short " + id;

        private static string Spawn(string id, float distance = 12f) => FormattableString.Invariant($"{id} {distance}");

        private static string SetCount(int count) => "count " + count;

        private static string Freeze(bool? frozen) => frozen?.ToString() ?? "toggle";

        private static void Fail() => throw new CommandException("Not now.");

        private static void Unsupported(Vector3 position) { }
    }
}
