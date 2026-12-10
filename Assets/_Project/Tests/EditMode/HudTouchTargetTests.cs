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
        public void ResumeButtonIsAtLeast48dp()
        {
            Button resume = Find<PauseScreen>().GetComponentInChildren<Button>(true);
            var size = ((RectTransform)resume.transform).rect.size;

            Assert.That(Mathf.Min(size.x, size.y), Is.GreaterThanOrEqualTo(MinTouchUnits));
        }
    }
}
