using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace DaoTriThuc.Tests.EditMode.UI
{
    /// <summary>
    /// Verifies that every UXML screen and component under Assets/_Project/UI/UXML/ is registered
    /// in UiContract.json and contains all required named elements with expected UI Toolkit types
    /// (UI_STYLE_GUIDE §7).
    /// </summary>
    public sealed class UiContractTests
    {
        private const string ContractRelativePath = "_Project/Tests/EditMode/UI/UiContract.json";
        private const string UxmlRootRelativePath = "_Project/UI/UXML";
        private const string UxmlComponentsRelativePath = "_Project/UI/UXML/Components";

        private static readonly Dictionary<string, Type> SupportedTypes = new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["VisualElement"] = typeof(VisualElement),
            ["Button"] = typeof(Button),
            ["Label"] = typeof(Label),
            ["TextField"] = typeof(TextField),
            ["ScrollView"] = typeof(ScrollView),
            ["ListView"] = typeof(ListView),
            ["ProgressBar"] = typeof(ProgressBar),
            ["Toggle"] = typeof(Toggle),
            ["Slider"] = typeof(Slider),
            ["DropdownField"] = typeof(DropdownField),
            ["Image"] = typeof(Image),
        };

        [Serializable]
        private sealed class ContractDocument
        {
            public ContractEntry[] entries;
        }

        [Serializable]
        private sealed class ContractEntry
        {
            public string file;
            public ContractElement[] elements;
        }

        [Serializable]
        private sealed class ContractElement
        {
            public string name;
            public string type;
        }

        [Test]
        public void AllUxmlFiles_AreRegisteredInUiContract()
        {
            ContractDocument contract = LoadContract();
            Assert.That(contract.entries, Is.Not.Null.And.Not.Empty, "UiContract.json has no entries.");

            var registered = new HashSet<string>(StringComparer.Ordinal);
            foreach (ContractEntry entry in contract.entries)
            {
                Assert.That(string.IsNullOrWhiteSpace(entry.file), Is.False, "UiContract.json contains an entry with empty file path.");
                Assert.That(registered.Add(entry.file), Is.True, $"Duplicate entry in UiContract.json: '{entry.file}'.");
            }

            List<string> discovered = DiscoverUxmlAssetPaths();
            Assert.That(discovered, Is.Not.Empty, "No UXML files found under Assets/_Project/UI/UXML.");

            List<string> unregistered = discovered.Where(path => !registered.Contains(path)).ToList();
            Assert.That(
                unregistered,
                Is.Empty,
                "Found UXML files missing from UiContract.json (UI_STYLE_GUIDE §7.8): " + string.Join(", ", unregistered));
        }

        [TestCaseSource(nameof(GetContractAssetPaths))]
        public void UxmlAsset_ContainsAllRequiredElementsWithExpectedTypes(string assetPath)
        {
            ContractDocument contract = LoadContract();
            ContractEntry entry = contract.entries.FirstOrDefault(e => string.Equals(e.file, assetPath, StringComparison.Ordinal));
            Assert.That(entry, Is.Not.Null, $"Missing contract entry for '{assetPath}'.");
            Assert.That(entry.elements, Is.Not.Null.And.Not.Empty, $"Contract entry '{assetPath}' has no elements.");

            VisualTreeAsset visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(assetPath);
            Assert.That(visualTree, Is.Not.Null, $"Could not load VisualTreeAsset at '{assetPath}'.");

            TemplateContainer root = visualTree.CloneTree();
            Assert.That(root, Is.Not.Null, $"CloneTree() returned null for '{assetPath}'.");

            foreach (ContractElement spec in entry.elements)
            {
                Assert.That(
                    SupportedTypes.TryGetValue(spec.type, out Type expectedType),
                    Is.True,
                    $"Unsupported element type '{spec.type}' for '{spec.name}' in '{assetPath}'.");

                VisualElement element = root.Q<VisualElement>(spec.name);
                Assert.That(
                    element,
                    Is.Not.Null,
                    $"Missing required element '{spec.name}' (expected {spec.type}) in '{assetPath}'.");
                Assert.That(
                    expectedType.IsInstanceOfType(element),
                    Is.True,
                    $"Element '{spec.name}' in '{assetPath}' has type '{element.GetType().Name}', expected '{expectedType.Name}'.");
            }
        }

        [Test]
        public void HudComponent_ChipContainersContainExpectedLabels()
        {
            const string hudPath = "Assets/_Project/UI/UXML/Components/Hud.uxml";
            VisualTreeAsset visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(hudPath);
            Assert.That(visualTree, Is.Not.Null, $"Could not load '{hudPath}'.");

            TemplateContainer root = visualTree.CloneTree();
            var expectedPairs = new (string chip, string label)[]
            {
                ("chip-material", "lbl-material"),
                ("chip-reinforce", "lbl-reinforce"),
                ("chip-base", "lbl-base-hp"),
                ("chip-wave", "lbl-wave"),
            };

            foreach ((string chipName, string labelName) in expectedPairs)
            {
                VisualElement chip = root.Q<VisualElement>(chipName);
                Assert.That(chip, Is.Not.Null, $"Missing '{chipName}' in Hud.uxml.");
                Label label = chip.Q<Label>(labelName);
                Assert.That(label, Is.Not.Null, $"Expected '{labelName}' inside '{chipName}' in Hud.uxml.");
            }
        }

        [Test]
        public void ScrPve_EmbedsMissionHudAndAnswerOptionChildren()
        {
            const string pvePath = "Assets/_Project/UI/UXML/SCR-PVE.uxml";
            VisualTreeAsset visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(pvePath);
            Assert.That(visualTree, Is.Not.Null, $"Could not load '{pvePath}'.");

            TemplateContainer root = visualTree.CloneTree();

            VisualElement missionHudSlot = root.Q<VisualElement>("slot-mission-hud");
            Assert.That(missionHudSlot, Is.Not.Null, "Missing 'slot-mission-hud' in SCR-PVE.uxml.");
            Assert.That(missionHudSlot.Q<Button>("btn-pause"), Is.Not.Null, "Missing 'btn-pause' inside 'slot-mission-hud'.");
            Assert.That(missionHudSlot.Q<Button>("btn-quit-mission"), Is.Not.Null, "Missing 'btn-quit-mission' inside 'slot-mission-hud'.");
            Assert.That(missionHudSlot.Q<VisualElement>("panel-pause-menu"), Is.Not.Null, "Missing 'panel-pause-menu' inside 'slot-mission-hud'.");
            Assert.That(missionHudSlot.Q<Button>("btn-resume"), Is.Not.Null, "Missing 'btn-resume' inside 'slot-mission-hud'.");
            Assert.That(missionHudSlot.Q<Button>("btn-pause-settings"), Is.Not.Null, "Missing 'btn-pause-settings' inside 'slot-mission-hud'.");

            string[] answerButtons = { "btn-answer-a", "btn-answer-b", "btn-answer-c", "btn-answer-d" };
            foreach (string btnName in answerButtons)
            {
                Button btn = root.Q<Button>(btnName);
                Assert.That(btn, Is.Not.Null, $"Missing '{btnName}' in SCR-PVE.uxml.");
                Assert.That(btn.Q<Label>("lbl-letter"), Is.Not.Null, $"Missing 'lbl-letter' inside '{btnName}'.");
                Assert.That(btn.Q<Label>("lbl-answer-text"), Is.Not.Null, $"Missing 'lbl-answer-text' inside '{btnName}'.");
                Assert.That(btn.Q<VisualElement>("img-answer-state"), Is.Not.Null, $"Missing 'img-answer-state' inside '{btnName}'.");
            }
        }

        [Test]
        public void ScrPve_CombatV2DeploySlotsAndRallyPointsAreValid()
        {
            const string pvePath = "Assets/_Project/UI/UXML/SCR-PVE.uxml";
            VisualTreeAsset visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(pvePath);
            Assert.That(visualTree, Is.Not.Null, $"Could not load '{pvePath}'.");

            TemplateContainer root = visualTree.CloneTree();

            Assert.That(root.Q<VisualElement>("list-unit-cards"), Is.Null, "Legacy v1 'list-unit-cards' should be replaced by 'list-tower-cards' and 'list-squad-cards'.");
            Assert.That(root.Q<ScrollView>("list-tower-cards"), Is.Not.Null, "Missing 'list-tower-cards' in SCR-PVE.uxml.");
            Assert.That(root.Q<ScrollView>("list-squad-cards"), Is.Not.Null, "Missing 'list-squad-cards' in SCR-PVE.uxml.");

            for (int i = 0; i < 5; i++)
            {
                Assert.That(root.Q<Button>($"slot-{i}"), Is.Not.Null, $"Missing tower slot button 'slot-{i}' in SCR-PVE.uxml.");
            }

            string[] rallyButtons = { "btn-rally-a", "btn-rally-b", "btn-rally-c" };
            foreach (string rallyBtn in rallyButtons)
            {
                Assert.That(root.Q<Button>(rallyBtn), Is.Not.Null, $"Missing rally button '{rallyBtn}' in SCR-PVE.uxml.");
            }
        }

        private static IEnumerable<string> GetContractAssetPaths()
        {
            ContractDocument contract = LoadContract();
            if (contract?.entries == null)
            {
                yield break;
            }

            foreach (ContractEntry entry in contract.entries)
            {
                yield return entry.file;
            }
        }

        private static ContractDocument LoadContract()
        {
            string fullPath = Path.Combine(UnityEngine.Application.dataPath, ContractRelativePath);
            Assert.That(File.Exists(fullPath), Is.True, $"Missing UiContract.json at '{fullPath}'.");
            string json = File.ReadAllText(fullPath);
            ContractDocument doc = JsonUtility.FromJson<ContractDocument>(json);
            Assert.That(doc, Is.Not.Null, "Failed to parse UiContract.json.");
            return doc;
        }

        private static List<string> DiscoverUxmlAssetPaths()
        {
            var results = new List<string>();
            AddUxmlFromFolder(UxmlRootRelativePath, results);
            AddUxmlFromFolder(UxmlComponentsRelativePath, results);
            results.Sort(StringComparer.Ordinal);
            return results;
        }

        private static void AddUxmlFromFolder(string relativeFolder, List<string> results)
        {
            string fullDir = Path.Combine(UnityEngine.Application.dataPath, relativeFolder);
            if (!Directory.Exists(fullDir))
            {
                return;
            }

            foreach (string filePath in Directory.GetFiles(fullDir, "*.uxml", SearchOption.TopDirectoryOnly))
            {
                string fileName = Path.GetFileName(filePath);
                string assetPath = $"Assets/{relativeFolder}/{fileName}".Replace('\\', '/');
                results.Add(assetPath);
            }
        }
    }
}
