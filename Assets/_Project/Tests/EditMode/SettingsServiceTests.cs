using System;
using System.IO;
using System.Text.RegularExpressions;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>The saved language choice (TECHNICAL_DESIGN.md, Sections 10 and 12).</summary>
    public sealed class SettingsServiceTests
    {
        private string m_Folder;
        private string m_File;
        private LocalizationService m_Localization;

        [SetUp]
        public void SetUp()
        {
            m_Folder = Path.Combine(Path.GetTempPath(), "save-test-" + Guid.NewGuid().ToString("N"));
            m_File = Path.Combine(m_Folder, "settings.json");
            Directory.CreateDirectory(m_Folder);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(m_Folder, true);

        private SettingsService Started(Language device)
        {
            m_Localization = new LocalizationService(LocalizationTable.Parse("key\tEnglish\tTurkish\n"));
            return new SettingsService(new SaveService(m_Folder), m_Localization, device);
        }

        [TestCase(Language.English)]
        [TestCase(Language.Turkish)]
        public void WithoutAChoiceTheGameFollowsThePhone(Language device)
        {
            Started(device);

            Assert.That(m_Localization.Language, Is.EqualTo(device));
            Assert.That(File.Exists(m_File), Is.False); // the phone's language may change later
        }

        [Test]
        public void AChoiceAppliesAtOnceAndSurvivesARestart()
        {
            Started(Language.Turkish).Choose(Language.English);
            Assert.That(m_Localization.Language, Is.EqualTo(Language.English));

            Started(Language.Turkish);

            Assert.That(m_Localization.Language, Is.EqualTo(Language.English));
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("not json")]
        [TestCase("{\"Version\":1,\"Language\":\"xx\"}")]
        public void AnUnusableFileFollowsThePhoneAndIsReplacedByTheNextChoice(string content)
        {
            File.WriteAllText(m_File, content);
            SettingsService settings = Started(Language.Turkish);
            Assert.That(m_Localization.Language, Is.EqualTo(Language.Turkish));

            settings.Choose(Language.English);
            Started(Language.Turkish);

            Assert.That(m_Localization.Language, Is.EqualTo(Language.English));
        }

        [Test]
        public void AFailedSaveIsTriedAgain()
        {
            SettingsService settings = Started(Language.English);
            string blocker = m_File + ".tmp";
            Directory.CreateDirectory(blocker);
            LogAssert.Expect(LogType.Warning, new Regex("settings could not be written"));
            settings.Choose(Language.Turkish);
            Assert.That(m_Localization.Language, Is.EqualTo(Language.Turkish));

            Directory.Delete(blocker);
            settings.SaveIfNeeded();
            Started(Language.English);

            Assert.That(m_Localization.Language, Is.EqualTo(Language.Turkish));
        }

        [Test]
        public void VolumesAreSavedAndAnnounced()
        {
            SettingsService settings = Started(Language.English);
            int changes = 0;
            settings.VolumesChanged += () => changes++;

            settings.SetVolume(AudioGroup.Music, 0f);
            settings.SetVolume(AudioGroup.Effects, 2f);
            settings.SaveIfNeeded();
            settings = Started(Language.English);

            Assert.That(changes, Is.EqualTo(2));
            Assert.That((settings.Volume(AudioGroup.Master), settings.Volume(AudioGroup.Music), settings.Volume(AudioGroup.Effects)), Is.EqualTo((1f, 0f, 1f)));
        }

        // Written by the version before the sound.
        [Test]
        public void AFileWithoutVolumesGetsTheStartVolumes()
        {
            File.WriteAllText(m_File, "{\"Version\":1,\"Language\":\"tr\"}");

            SettingsService settings = Started(Language.English);

            Assert.That(m_Localization.Language, Is.EqualTo(Language.Turkish));
            Assert.That((settings.Volume(AudioGroup.Master), settings.Volume(AudioGroup.Music), settings.Volume(AudioGroup.Effects)), Is.EqualTo((1f, 0.6f, 0.8f)));
        }

        [Test]
        public void StartingOverFollowsThePhoneAgain()
        {
            SettingsService settings = Started(Language.English);
            settings.Choose(Language.Turkish);

            settings.StartOver();
            Assert.That(m_Localization.Language, Is.EqualTo(Language.English));
            Started(Language.English);

            Assert.That(m_Localization.Language, Is.EqualTo(Language.English));
        }
    }
}
