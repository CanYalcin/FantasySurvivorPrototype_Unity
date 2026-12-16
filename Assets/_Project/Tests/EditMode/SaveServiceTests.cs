using System.IO;
using System.Text.RegularExpressions;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>The profile file, its backup and its recovery, on real files in a temporary folder (TECHNICAL_DESIGN.md, Section 10).</summary>
    public sealed class SaveServiceTests
    {
        private string m_Folder;
        private string m_Main;
        private string m_Backup;
        private string m_Temporary;
        private SaveService m_Save;

        [SetUp]
        public void SetUp()
        {
            m_Folder = Path.Combine(Path.GetTempPath(), "save-test-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Folder);
            m_Main = Path.Combine(m_Folder, "profile.json");
            m_Backup = m_Main + ".bak";
            m_Temporary = m_Main + ".tmp";
            m_Save = new SaveService(m_Folder);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(m_Folder, true);
        }

        private void SaveGold(params int[] amounts)
        {
            foreach (int gold in amounts)
                Assert.That(m_Save.SaveProfile(ProfileData.Fresh(gold)), Is.True);
        }

        [Test]
        public void NoFilesIsNull()
        {
            Assert.That(m_Save.LoadProfile(), Is.Null);
        }

        [Test]
        public void RoundTrip()
        {
            SaveGold(243);

            Assert.That(m_Save.LoadProfile().Gold, Is.EqualTo(243));
            Assert.That(File.Exists(m_Temporary), Is.False);
        }

        [Test]
        public void TheSecondSaveKeepsTheFirstAsBackup()
        {
            SaveGold(1, 2, 3);

            Assert.That(m_Save.LoadProfile().Gold, Is.EqualTo(3));
            Assert.That(ProfileData.Parse(File.ReadAllText(m_Backup)).Gold, Is.EqualTo(2));
        }

        // What a crash between the two renames of a save leaves behind: the new file is whole but not in its place yet.
        [Test]
        public void ACrashBetweenTheRenamesKeepsTheNewestSave()
        {
            SaveGold(1, 2);
            File.Move(m_Main, m_Temporary);

            Assert.That(m_Save.LoadProfile().Gold, Is.EqualTo(2));
        }

        [Test]
        public void AnUnreadableBackupIsNeverDeleted()
        {
            SaveGold(1, 2);
            File.Delete(m_Main);
            LogAssert.Expect(LogType.Warning, new Regex("backup could not be read"));
            using (new FileStream(m_Backup, FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.That(m_Save.LoadProfile(), Is.Null);

            SaveGold(100, 100);

            Assert.That(ProfileData.Parse(File.ReadAllText(m_Backup + ".unreadable")).Gold, Is.EqualTo(1));
        }

        [Test]
        public void MissingMainFileUsesTheBackup()
        {
            SaveGold(1, 2);
            File.Delete(m_Main);

            Assert.That(m_Save.LoadProfile().Gold, Is.EqualTo(1));
        }

        [Test]
        public void BrokenMainFileUsesTheBackup()
        {
            SaveGold(1, 2);
            File.WriteAllText(m_Main, "{ \"Version\": 1, \"Go");

            Assert.That(m_Save.LoadProfile().Gold, Is.EqualTo(1));
        }

        [Test]
        public void BrokenMainNeverBecomesTheBackup()
        {
            SaveGold(1, 2);
            File.WriteAllText(m_Main, "broken");
            m_Save.LoadProfile();

            SaveGold(5);
            File.WriteAllText(m_Main, "broken again");

            Assert.That(m_Save.LoadProfile().Gold, Is.EqualTo(1));
        }

        [Test]
        public void AnUnreadableMainFileNeverReplacesTheBackup()
        {
            SaveGold(1, 2);
            LogAssert.Expect(LogType.Warning, new Regex("could not be read"));
            using (new FileStream(m_Main, FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.That(m_Save.LoadProfile().Gold, Is.EqualTo(1));

            SaveGold(5);

            Assert.That(m_Save.LoadProfile().Gold, Is.EqualTo(5));
            Assert.That(ProfileData.Parse(File.ReadAllText(m_Backup)).Gold, Is.EqualTo(1));
        }

        [Test]
        public void BothBrokenIsNull()
        {
            File.WriteAllText(m_Main, "broken");
            File.WriteAllText(m_Backup, "");

            Assert.That(m_Save.LoadProfile(), Is.Null);
        }

        [Test]
        public void ALeftoverTemporaryFileIsIgnored()
        {
            SaveGold(1);
            File.WriteAllText(m_Temporary, "half a sa");

            Assert.That(m_Save.LoadProfile().Gold, Is.EqualTo(1));
            SaveGold(2);
            Assert.That(m_Save.LoadProfile().Gold, Is.EqualTo(2));
        }

        [Test]
        public void AFailedWriteReturnsFalseAndKeepsTheOldSave()
        {
            SaveGold(1);
            Directory.CreateDirectory(m_Temporary); // a folder in the way, so the file cannot be written
            LogAssert.Expect(LogType.Warning, new Regex("could not be written"));

            Assert.That(m_Save.SaveProfile(ProfileData.Fresh(2)), Is.False);
            Assert.That(m_Save.LoadProfile().Gold, Is.EqualTo(1));
        }
    }
}
