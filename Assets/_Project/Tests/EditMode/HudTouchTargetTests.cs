using Game.Runtime;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>
    /// HUD touch targets are at least 48 dp on the test device (TECHNICAL_DESIGN.md, Section 7.1). The Stage canvas
    /// scales by 1 on the Redmi Note 8 Pro, whose density is about 440 dpi.
    /// </summary>
    public sealed class HudTouchTargetTests
    {
        private const string k_StageScene = "Assets/_Project/Scenes/Stage.unity";
        private const float k_TestDeviceDpi = 440f;

        private Scene m_Scene;

        [SetUp]
        public void SetUp()
        {
            m_Scene = EditorSceneManager.OpenScene(k_StageScene, OpenSceneMode.Additive);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.CloseScene(m_Scene, true);
        }

        private T Find<T>() where T : Component
        {
            foreach (GameObject root in m_Scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static float MinTouchUnits => SafeAreaFitter.MarginInCanvasUnits(48f, k_TestDeviceDpi, 1f);

        [Test]
        public void PauseButtonIsAtLeast48dp()
        {
            var size = ((RectTransform)Find<PauseButton>().transform).rect.size;

            Assert.That(Mathf.Min(size.x, size.y), Is.GreaterThanOrEqualTo(MinTouchUnits));
        }

        [Test]
        public void LevelUpContentIsInsideTheSafeArea()
        {
            LevelUpScreen screen = Find<LevelUpScreen>();
            Assert.That(screen, Is.Not.Null);

            foreach (string name in new[] { "Title", "Cards", "Reroll" })
            {
                Transform element = FindChild(screen.transform, name);
                Assert.That(element, Is.Not.Null, name);
                Assert.That(element.GetComponentInParent<SafeAreaFitter>(true), Is.Not.Null, name + " must sit under a SafeAreaFitter");
            }
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name)
                    return child;
            return null;
        }

        [Test]
        public void EveryPauseAndResultsButtonIsAtLeast48dp()
        {
            foreach (Component screen in new Component[] { Find<PauseScreen>(), Find<ResultsScreen>() })
            {
                Button[] buttons = screen.GetComponentsInChildren<Button>(true);
                Assert.That(buttons, Is.Not.Empty, screen.name);
                foreach (Button button in buttons)
                {
                    Vector2 size = ((RectTransform)button.transform).rect.size;
                    Assert.That(Mathf.Min(size.x, size.y), Is.GreaterThanOrEqualTo(MinTouchUnits), button.name);
                }
            }
        }

        [Test]
        public void DoubleTapOnSettingsDoesNotChooseALanguage()
        {
            Transform screen = Find<PauseScreen>().transform;
            foreach (string language in new[] { "Turkish", "English" })
                Assert.That(WorldRect(FindChild(screen, "Settings")).Overlaps(WorldRect(FindChild(screen, language))), Is.False, language);
        }

        [Test]
        public void DoubleTapOnAbandonRunDoesNotConfirm()
        {
            Transform screen = Find<PauseScreen>().transform;

            Assert.That(WorldRect(FindChild(screen, "AbandonRun")).Overlaps(WorldRect(FindChild(screen, "Abandon"))), Is.False);
            Assert.That(WorldRect(FindChild(screen, "AbandonRun")).Overlaps(WorldRect(FindChild(screen, "KeepPlaying"))), Is.True);
        }

        private static Rect WorldRect(Transform element)
        {
            var corners = new Vector3[4];
            ((RectTransform)element).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        // The short side of both orientations is 1080 units, minus the safe area's margins.
        [Test]
        public void ResultsContentFitsBothOrientations()
        {
            var content = (RectTransform)FindChild(Find<ResultsScreen>().transform, "Content");

            Assert.That(content.GetComponentInParent<SafeAreaFitter>(true), Is.Not.Null);
            Assert.That(content.rect.width, Is.LessThanOrEqualTo(960f));
            Assert.That(content.rect.height, Is.LessThanOrEqualTo(960f));
            Rect area = content.rect;
            foreach (RectTransform child in content)
            {
                Vector2 min = content.InverseTransformPoint(child.TransformPoint(child.rect.min));
                Vector2 max = content.InverseTransformPoint(child.TransformPoint(child.rect.max));
                Assert.That(min.x >= area.xMin - 0.1f && min.y >= area.yMin - 0.1f && max.x <= area.xMax + 0.1f && max.y <= area.yMax + 0.1f, Is.True, child.name);
            }
        }
    }
}
