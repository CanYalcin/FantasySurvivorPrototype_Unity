using System.Linq;
using Game.Runtime;
using NUnit.Framework;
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
            Assert.That(buttons.Select(b => b.name), Is.SupersetOf(new[] { "Play", "Settings", "Back", "StageCard", "PlayStage", "Upgrades", "Shop" }));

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
            foreach (Button button in All<Button>().Where(b => b.name == "Settings" || b.name == "Upgrades" || b.name == "Shop"))
                Assert.That(button.interactable, Is.False, button.name);
        }

        [Test]
        public void TheSceneHasAnEventSystemForTheInputSystem()
        {
            Assert.That(All<InputSystemUIInputModule>().Length, Is.EqualTo(1));
        }
    }
}
