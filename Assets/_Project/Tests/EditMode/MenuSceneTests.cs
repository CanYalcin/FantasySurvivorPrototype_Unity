using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>The Menu scene as shipped: touch targets, safe area and wiring (TECHNICAL_DESIGN.md, Section 11).</summary>
    public sealed class MenuSceneTests
    {
        private Scene m_Scene;

        [SetUp]
        public void SetUp()
        {
            m_Scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Menu.unity", OpenSceneMode.Additive);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.CloseScene(m_Scene, true);
        }

        private T[] All<T>() where T : Component => m_Scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        [Test]
        public void EveryButtonIsAtLeast48dpAndInsideTheSafeArea()
        {
            Button[] buttons = All<Button>();
            Assert.That(buttons.Select(b => b.name), Is.SupersetOf(new[] { "Play", "Settings", "Back", "StageCard", "PlayStage", "Upgrades", "Shop", "General", "Warrior", "Skills", "UpgradeCard", "Buy" }));

            foreach (Button button in buttons)
            {
                Vector2 size = ((RectTransform)button.transform).rect.size;
                Assert.That(Mathf.Min(size.x, size.y), Is.GreaterThanOrEqualTo(SafeAreaFitter.MarginInCanvasUnits(48f, 440f, 1f)), button.name);
                Assert.That(button.GetComponentInParent<SafeAreaFitter>(true), Is.Not.Null, button.name);
            }
        }

        [Test]
        public void ScreensThatDoNotExistYetHaveDisabledButtons()
        {
            foreach (Button button in All<Button>().Where(b => b.name == "Shop"))
                Assert.That(button.interactable, Is.False, button.name);
        }

        [TestCase("Play", "OpenStageSelection")]
        [TestCase("Settings", "OpenSettings")]
        [TestCase("Turkish", "ChooseTurkish")]
        [TestCase("English", "ChooseEnglish")]
        [TestCase("Upgrades", "OpenUpgrades")]
        [TestCase("General", "ShowGroup")]
        [TestCase("Warrior", "ShowGroup")]
        [TestCase("Skills", "ShowGroup")]
        [TestCase("Buy", "PressBuy")]
        [TestCase("PlayStage", "Play")]
        public void ButtonsCallTheirMethod(string button, string method)
        {
            Assert.That(All<Button>().Any(b => b.name == button), Is.True);
            foreach (Button found in All<Button>().Where(b => b.name == button))
            {
                Assert.That(found.interactable, Is.True);
                Assert.That(found.onClick.GetPersistentMethodName(0), Is.EqualTo(method));
                Assert.That(found.onClick.GetPersistentTarget(0).GetType().GetMethod(method), Is.Not.Null);
            }
        }

        [Test]
        public void EveryBackButtonGoesBack()
        {
            Button[] backs = All<Button>().Where(b => b.name == "Back").ToArray();

            Assert.That(backs.Select(b => b.onClick.GetPersistentMethodName(0)), Is.EquivalentTo(new[] { "Back", "Back", "Close" }));
        }

        [TestCase("General", UpgradeGroup.General)]
        [TestCase("Warrior", UpgradeGroup.Warrior)]
        [TestCase("Skills", UpgradeGroup.Skill)]
        public void ATabOpensItsGroup(string button, UpgradeGroup group)
        {
            var serialized = new SerializedObject(All<Button>().Single(b => b.name == button));

            Assert.That(serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls.Array.data[0].m_Arguments.m_IntArgument").intValue, Is.EqualTo((int)group));
        }

        [Test]
        public void AHardStageIsRedAndSaysSo()
        {
            StageCard card = All<StageCard>().Single();
            var service = new LocalizationService(LocalizationTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt").text));
            Transform hard = card.transform.Find("Hard");
            LocalizedText label = hard.GetComponentInChildren<LocalizedText>(true);

            label.Initialize(service);

            Color colour = hard.GetComponent<Image>().color;
            Assert.That(colour.r, Is.GreaterThan(2f * Mathf.Max(colour.g, colour.b)));
            Assert.That(label.GetComponent<TMPro.TMP_Text>().text, Is.EqualTo("Hard"));

            // Still red while selected.
            Color tint = card.transform.Find("Selected").GetComponent<Image>().color;
            Color selected = Color.Lerp(colour.linear, tint.linear, tint.a).gamma;
            Assert.That(selected.r, Is.GreaterThan(1.5f * Mathf.Max(selected.g, selected.b)));
        }

        // Every key in the scene has a text; a renamed key would show as "#key#" on the phone.
        [Test]
        public void EveryTextHasItsKey()
        {
            LocalizationTable table = LocalizationTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt").text);
            foreach (LocalizedText text in All<LocalizedText>())
            {
                string key = new SerializedObject(text).FindProperty("m_Key").stringValue;
                Assert.That(table.TryGetEnglish(key, out _), Is.True, key);
            }
        }

        // The second tap of a double tap lands on the next screen.
        [TestCase("Play", "PlayStage")]
        [TestCase("Settings", "Turkish")]
        [TestCase("Settings", "English")]
        public void ADoubleTapDoesNotPressAButtonOfTheNextScreen(string first, string next)
        {
            Rect Area(string name)
            {
                var corners = new Vector3[4];
                ((RectTransform)All<Button>().Single(b => b.name == name).transform).GetWorldCorners(corners);
                return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
            }

            Assert.That(Area(first).Overlaps(Area(next)), Is.False);
        }

        [Test]
        public void TheSceneHasAnEventSystemForTheInputSystem()
        {
            Assert.That(All<InputSystemUIInputModule>().Length, Is.EqualTo(1));
        }
    }
}
