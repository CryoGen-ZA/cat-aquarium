using CatQuarium.Core.UI;
using CatQuarium.Player.Equipment;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace CatQuarium.Tests.EditMode
{
    public class InterfaceTests
    {
        private const string Content = "Assets/CatQuarium/Content/";

        [TestCase("Shop/UI/Sign.uxml")]
        [TestCase("Shop/Stock/UI/CrateLabel.uxml")]
        public void WorldLabelsFitThePropAndStartWithoutPlaceholderText(string path)
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Content + path).CloneTree();
            var label = tree.Q<FittedLabel>("label");
            Assert.IsNotNull(label);
            Assert.IsTrue(string.IsNullOrEmpty(label.text));
        }

        [TestCase("interactHint")]
        [TestCase("buildHint")]
        [TestCase("carryHint")]
        [TestCase("deliveryHint")]
        [TestCase("fishingPrompt")]
        [TestCase("message")]
        [TestCase("serviceHint")]
        public void EmptyPromptsHideTheirBacking(string name)
        {
            var hud = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Content + "Core/UI/Hud.uxml").CloneTree();
            var prompt = hud.Q<Label>(name);
            Assert.IsTrue(prompt.ClassListContains("hidden"));
            prompt.text = "Test";
            Assert.IsFalse(prompt.ClassListContains("hidden"));
            prompt.text = string.Empty;
            Assert.IsTrue(prompt.ClassListContains("hidden"));
        }

        [Test]
        public void TheDialogueBoxHasAPortraitAndLetteredChoices()
        {
            var hud = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Content + "Core/UI/Hud.uxml").CloneTree();
            var panel = hud.Q("dialoguePanel");
            Assert.IsTrue(panel.ClassListContains("hidden"));
            foreach (string part in new[] { "dialoguePortrait", "dialogueName", "dialogueText", "dialogueChoices", "dialogueHint" })
            {
                Assert.IsNotNull(panel.Q(part), part);
            }

            foreach (string letter in new[] { "A", "B", "C" })
            {
                var choice = panel.Q<Button>("dialogueChoice" + letter);
                Assert.AreEqual(letter, choice.Q<Label>(className: "dialogue__letter").text);
                Assert.IsNotNull(choice.Q<Label>(className: "dialogue__choice-text"));
            }
        }

        [TestCase("FishingRod")]
        [TestCase("Mop")]
        public void HotbarToolsHaveSprites(string asset)
        {
            string path = Content + "Player/Equipment/Config/" + asset + ".asset";
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<EquipmentSO>(path).Icon);
        }

        [Test]
        public void DesktopHasAnIconAndViewForEachApp()
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Content + "Shop/Computer/UI/Computer.uxml");
            var desktop = tree.CloneTree();
            foreach (string app in new[] { "stock", "bills", "upgrades", "hiring" })
            {
                Assert.IsNotNull(desktop.Q<Button>(app + "Icon"));
                Assert.IsNotNull(desktop.Q(app + "App", "app"));
            }
        }
    }
}
