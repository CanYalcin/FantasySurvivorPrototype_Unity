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

        [SetUp]
        public void SetUp()
        {
            m_Folder = Path.Combine(Path.GetTempPath(), "save-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Folder);
            m_Localization = new LocalizationService(LocalizationTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt").text));
            var settings = new SettingsService(new SaveService(m_Folder), m_Localization, Language.English);
            m_Screen = Object.Instantiate(AssetDatabase.LoadAssetAtPath<SettingsScreen>("Assets/_Project/Prefabs/SettingsScreen.prefab"));
            m_Screen.gameObject.SetActive(true);
            m_Closed = 0;
            m_Screen.Initialize(settings, m_Localization, () => m_Closed++);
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
        public void CloseReturnsToTheCaller()
        {
            m_Screen.Close();

            Assert.That(m_Closed, Is.EqualTo(1));
        }
    }
}
