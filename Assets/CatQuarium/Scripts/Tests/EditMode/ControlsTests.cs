using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CatQuarium.Core.Controls;
using CatQuarium.Core.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;
using UnityEngine.UIElements;

namespace CatQuarium.Tests.EditMode
{
    public class ControlsTests
    {
        private const string Root = "Assets/CatQuarium/";

        private readonly List<InputDevice> _devices = new List<InputDevice>();

        [TearDown]
        public void PutDevicesAway()
        {
            ActiveDevice.Use(null);
            _devices.ForEach(InputSystem.RemoveDevice);
            _devices.Clear();
        }

        // Attack and Place share the trigger on purpose: fishing and placing are never on together.
        [TestCase("Move", "Look", "Attack", "Interact", "Jump", "Previous", "Next", "Sprint", "Inventory", "Build",
            "Rotate", "RotateFine", "Remove", "Drop", "PickUp", "Pause")]
        [TestCase("Move", "Look", "Place", "Interact", "Jump", "Previous", "Next", "Sprint", "Inventory", "Build",
            "Rotate", "RotateFine", "Remove", "Drop", "PickUp", "Pause")]
        [TestCase("Move", "Look", "Pedal", "Brake", "Sprint", "Interact")]
        [TestCase("Back", "PreviousTab", "NextTab", "Interact", "Inventory", "Pause", "UI/Navigate")]
        public void ActionsUsedTogetherHaveTheirOwnButtons(params string[] actions)
        {
            var seen = new Dictionary<string, string>();
            foreach (string name in actions)
            {
                List<string> paths = PadPaths(name);
                Assert.IsNotEmpty(paths, name);
                foreach (string path in paths.Distinct())
                {
                    Assert.IsTrue(seen.TryAdd(path, name), $"{path} does {name} and {seen[path]}");
                }
            }
        }

        [Test]
        public void PromptsNameTheButtonsActuallyBound()
        {
            foreach (string token in ControlNames.Tokens)
            {
                (string action, string path) = ControlNames.Describe(token);
                if (action != null)
                {
                    CollectionAssert.Contains(PadPaths(action), path, token);
                }
            }
        }

        [Test]
        public void EveryTokenHasANameOnEachDevice()
        {
            foreach (string token in ControlNames.Tokens)
            {
                foreach (Gamepad pad in new Gamepad[] { null, Add<XInputController>(), Add<DualShockGamepad>() })
                {
                    string name = ControlNames.Fill("{" + token + "}", pad);
                    Assert.IsNotEmpty(name);
                    StringAssert.DoesNotContain("{", name);
                }
            }
        }

        [Test]
        public void NamesFollowTheController()
        {
            const string prompt = "{Interact}: talk";
            Assert.AreEqual("E: talk", ControlNames.Fill(prompt, null));
            Assert.AreEqual("Y: talk", ControlNames.Fill(prompt, Add<XInputController>()));
            Assert.AreEqual("Triangle: talk", ControlNames.Fill(prompt, Add<DualShockGamepad>()));
        }

        [Test]
        public void LowerCaseTokensSuitTheMiddleOfASentence()
        {
            Assert.AreEqual("Hold left click", ControlNames.Fill("Hold {cast}", null));
            Assert.AreEqual("Hold RT", ControlNames.Fill("Hold {cast}", Add<XInputController>()));
        }

        [Test]
        public void OtherBracesAreLeftAlone()
        {
            Assert.AreEqual("A {species}", ControlNames.Fill("A {species}", null));
        }

        [Test]
        public void PromptsInTheGameOnlyNameKnownControls()
        {
            var known = new HashSet<string>(ControlNames.Tokens, System.StringComparer.OrdinalIgnoreCase);
            int found = 0;
            foreach (string file in Directory.GetFiles(Root + "Content", "*.uxml", SearchOption.AllDirectories))
            {
                Check(file, @"<cq:PromptLabel[^>]*?\{(\w+)\}");
            }

            foreach (string file in Directory.GetFiles(Root + "Scripts", "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains("Tests") || file.Contains("Editor")) continue;

                // Doubled in an interpolated string.
                Check(file, @"\{\{(\w+)\}\}");
                bool named = File.ReadLines(file).Any(line => !line.TrimStart().StartsWith("///")
                    && Regex.IsMatch(line, "\"(Hold )?E: "));
                Assert.IsFalse(named, $"{file} names the E key outright");
            }

            Assert.Greater(found, 20);

            void Check(string file, string pattern)
            {
                foreach (Match match in Regex.Matches(File.ReadAllText(file), pattern))
                {
                    found++;
                    Assert.IsTrue(known.Contains(match.Groups[1].Value), $"{file}: {match.Value}");
                }
            }
        }

        [Test]
        public void APromptIsRedrawnWhenThePlayerPicksUpAGamepad()
        {
            var window = EditorWindow.CreateInstance<EditorWindow>();
            try
            {
                window.Show();
                var label = new PromptLabel { text = "{Interact} to close" };
                window.rootVisualElement.Add(label);
                Assert.AreEqual("E to close", label.Shown);

                ActiveDevice.Use(Add<XInputController>());
                Assert.AreEqual("Y to close", label.Shown);

                ActiveDevice.Use(null);
                Assert.AreEqual("E to close", label.Shown);
            }
            finally
            {
                window.Close();
            }
        }

        private T Add<T>() where T : Gamepad
        {
            T pad = InputSystem.AddDevice<T>();
            _devices.Add(pad);
            return pad;
        }

        private static List<string> PadPaths(string action)
        {
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            string full = action.Contains("/") ? action : "Player/" + action;
            return actions.FindAction(full, true).bindings.Where(b => b.path.StartsWith("<Gamepad>/"))
                .Select(b => b.path.Substring("<Gamepad>/".Length)).ToList();
        }
    }
}
