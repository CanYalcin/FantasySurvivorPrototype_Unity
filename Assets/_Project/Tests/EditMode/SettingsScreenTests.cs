using System;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using SettingsService = Game.Runtime.SettingsService;

namespace Game.Tests
{
    /// <summary>The shipped Settings prefab (TECHNICAL_DESIGN.md, Section 12).</summary>
    public sealed class SettingsScreenTests
    {
        private string m_Folder;
        private LocalizationService m_Localization;
        private SettingsScreen m_Screen;
        private int m_Closed;
        private SettingsService m_Settings;

        [SetUp]
        public void SetUp()
        {
            m_Folder = Path.Combine(Path.GetTempPath(), "save-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Folder);
            m_Localization = new LocalizationService(LocalizationTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt").text));
            m_Settings = new SettingsService(new SaveService(m_Folder), m_Localization, Language.English);
            m_Screen = Object.Instantiate(AssetDatabase.LoadAssetAtPath<SettingsScreen>("Assets/_Project/Prefabs/SettingsScreen.prefab"));
            m_Screen.gameObject.SetActive(true);
            m_Closed = 0;
            m_Screen.Initialize(m_Settings, m_Localization, () => m_Closed++);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Screen.gameObject);
            Directory.Delete(m_Folder, true);
        }

        private T Part<T>(string name) where T : Component => m_Screen.GetComponentsInChildren<T>(true).Single(c => c.name == name);

        private bool IsMarked(string button) => Part<Transform>(button).Find("Mark").gameObject.activeSelf;

        [Test]
        public void ChoosingALanguageMarksItAndChangesTheTexts()
        {
            Assert.That((IsMarked("Turkish"), IsMarked("English"), Part<TMP_Text>("Title").text), Is.EqualTo((false, true, "Settings")));

            m_Screen.ChooseTurkish();
            Assert.That((IsMarked("Turkish"), IsMarked("English"), Part<TMP_Text>("Title").text), Is.EqualTo((true, false, "Ayarlar")));

            m_Screen.ChooseEnglish();
            Assert.That((IsMarked("Turkish"), IsMarked("English"), Part<TMP_Text>("Title").text), Is.EqualTo((false, true, "Settings")));
        }

        // Who cannot read the active language must still find their own.
        [Test]
        public void EachLanguageIsNamedInItself()
        {
            Assert.That(Part<Transform>("Turkish").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Türkçe"));
            Assert.That(Part<Transform>("English").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("English"));
            m_Screen.ChooseTurkish();
            Assert.That(Part<Transform>("English").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("English"));
        }

        [Test]
        public void TheSlidersStartAtTheSavedVolumesAndChangeThem()
        {
            VolumeSlider[] sliders = m_Screen.GetComponentsInChildren<VolumeSlider>(true);
            Assert.That(sliders.Select(s => s.name), Is.EqualTo(new[] { "Master", "Music", "Effects" }));
            Assert.That(sliders.Select(s => s.value), Is.EqualTo(new[] { 1f, 0.6f, 0.8f }).Within(1e-5f));

            sliders[1].value = 0.25f;
            Assert.That(m_Settings.Volume(AudioGroup.Music), Is.EqualTo(0.25f));
            Assert.That(new SaveService(m_Folder).LoadSettings(), Is.Null); // not at every step

            m_Screen.GetType().GetMethod("OnDisable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(m_Screen, null); // the screen closes

            Assert.That(new SaveService(m_Folder).LoadSettings().Music, Is.EqualTo(0.25f));
        }

        // The sliders appear where the Settings button was.
        [Test]
        public void APressRightAfterOpeningChangesNoVolume()
        {
            VolumeSlider slider = m_Screen.GetComponentsInChildren<VolumeSlider>(true)[1];

            int released = 0;
            slider.Released += () => released++;
            var press = new UnityEngine.EventSystems.PointerEventData(null) { position = new Vector2(1f, 1f) };

            slider.OnPointerDown(press);
            slider.OnDrag(press);
            slider.OnPointerUp(press);

            Assert.That(released, Is.Zero);

            Assert.That(slider.value, Is.EqualTo(0.6f).Within(1e-5f));
        }

        // Safe areas, in canvas units: 4:3 is the shortest, in landscape and portrait.
        [TestCase(1352f, 992f)]
        [TestCase(2300f, 992f)]
        [TestCase(992f, 1352f)]
        [TestCase(992f, 2300f)]
        public void EverythingStaysOnTheScreen(float width, float height)
        {
            var area = (RectTransform)m_Screen.transform.Find("SafeArea");
            area.anchorMin = area.anchorMax = new Vector2(0.5f, 0.5f);
            area.sizeDelta = new Vector2(width, height);
            foreach (RectTransform part in area)
            {
                Vector2 min = area.InverseTransformPoint(part.TransformPoint(part.rect.min)), max = area.InverseTransformPoint(part.TransformPoint(part.rect.max));
                Assert.That(min.x >= area.rect.xMin - 0.1f && max.x <= area.rect.xMax + 0.1f && min.y >= area.rect.yMin - 0.1f && max.y <= area.rect.yMax + 0.1f, Is.True, part.name + min + max);
            }
        }

        [Test]
        public void CloseReturnsToTheCaller()
        {
            m_Screen.Close();

            Assert.That(m_Closed, Is.EqualTo(1));
        }
    }
}
