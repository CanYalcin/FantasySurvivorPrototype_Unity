using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The saved profile: its best results, its text form and its repairs (TECHNICAL_DESIGN.md, Section 10).</summary>
    public sealed class ProfileDataTests
    {
        private const string k_Stage = "stage01";

        [Test]
        public void FirstDefeatIsKeptButIsNoNewBest()
        {
            ProfileData profile = ProfileData.Fresh(0);

            Assert.That(profile.ResultFor(k_Stage), Is.Null);
            Assert.That(profile.Record(k_Stage, won: false, seconds: 120), Is.False);
            Assert.That(profile.ResultFor(k_Stage).BestSeconds, Is.EqualTo(120));
        }

        [Test]
        public void ALongerDefeatIsANewBest()
        {
            ProfileData profile = ProfileData.Fresh(0);
            profile.Record(k_Stage, false, 120);

            Assert.That(profile.Record(k_Stage, false, 121), Is.True);
            Assert.That(profile.Record(k_Stage, false, 121), Is.False);
            Assert.That(profile.Record(k_Stage, false, 90), Is.False);
            Assert.That(profile.ResultFor(k_Stage).BestSeconds, Is.EqualTo(121));
        }

        [Test]
        public void TheFirstVictoryIsAlwaysANewBest()
        {
            ProfileData profile = ProfileData.Fresh(0);
            profile.Record(k_Stage, false, 1200);

            Assert.That(profile.Record(k_Stage, true, 960), Is.True);
            Assert.That(profile.ResultFor(k_Stage).IsCleared, Is.True);
        }

        [Test]
        public void AfterAVictoryOnlyAFasterVictoryCounts()
        {
            ProfileData profile = ProfileData.Fresh(0);
            profile.Record(k_Stage, true, 960);

            Assert.That(profile.Record(k_Stage, true, 970), Is.False);
            Assert.That(profile.Record(k_Stage, false, 2000), Is.False);
            Assert.That(profile.Record(k_Stage, true, 950), Is.True);
            Assert.That(profile.ResultFor(k_Stage).FastestVictorySeconds, Is.EqualTo(950));
        }

        [Test]
        public void ResultsAreKeptPerStage()
        {
            ProfileData profile = ProfileData.Fresh(0);
            profile.Record(k_Stage, true, 960);

            Assert.That(profile.ResultFor("stage02"), Is.Null);
            Assert.That(profile.Record("stage02", false, 50), Is.False);
            Assert.That(profile.ResultFor("stage02").IsCleared, Is.False);
        }

        [Test]
        public void JsonRoundTrip()
        {
            ProfileData profile = ProfileData.Fresh(243);
            profile.Record(k_Stage, true, 960);
            profile.Record("stage02", false, 50);

            ProfileData loaded = ProfileData.Parse(profile.ToJson());

            Assert.That(loaded.Gold, Is.EqualTo(243));
            Assert.That(loaded.ResultFor(k_Stage).FastestVictorySeconds, Is.EqualTo(960));
            Assert.That(loaded.ResultFor("stage02").BestSeconds, Is.EqualTo(50));
        }

        [Test]
        public void UnusableTextIsNull()
        {
            string json = ProfileData.Fresh(10).ToJson();

            foreach (string text in new[] { null, "", "{}", "not json", json.Substring(0, json.Length / 2) })
                Assert.That(ProfileData.Parse(text), Is.Null, text);
        }

        // A newer file loses what this build does not know, so it must not keep claiming the newer version.
        [Test]
        public void AnyVersionIsSavedAsTheCurrentOne()
        {
            ProfileData newer = ProfileData.Fresh(10);
            newer.Version = 7;

            Assert.That(ProfileData.Parse(newer.ToJson()).Version, Is.EqualTo(ProfileData.k_CurrentVersion));
        }

        [Test]
        public void ParseRepairsValues()
        {
            ProfileData profile = ProfileData.Fresh(-5);
            profile.Stages.Add(new StageResult { StageId = "", BestSeconds = 1 });
            profile.Stages.Add(new StageResult { StageId = "old-stage", BestSeconds = 2 });
            profile.Stages.Add(new StageResult { StageId = "old-stage", BestSeconds = 3 });

            ProfileData loaded = ProfileData.Parse(profile.ToJson());

            Assert.That(loaded.Gold, Is.Zero);
            Assert.That(loaded.Stages.Select(s => s.BestSeconds), Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void UpgradeLevelsSurviveTheRoundTrip()
        {
            ProfileData profile = ProfileData.Fresh(0);
            Assert.That(profile.UpgradeLevel("armor"), Is.Zero);
            profile.SetUpgradeLevel("armor", 1);
            profile.SetUpgradeLevel("armor", 2);
            profile.SetUpgradeLevel("damage", 5);

            ProfileData loaded = ProfileData.Parse(profile.ToJson());

            Assert.That(loaded.UpgradeLevel("armor"), Is.EqualTo(2));
            Assert.That(loaded.UpgradeLevel("damage"), Is.EqualTo(5));
            Assert.That(loaded.Upgrades.Count, Is.EqualTo(2));
        }

        // What a build of phase 5a wrote.
        [Test]
        public void AProfileWithoutUpgradesReadsAsNothingBought()
        {
            ProfileData loaded = ProfileData.Parse("{ \"Version\": 1, \"Gold\": 120, \"Stages\": [ { \"StageId\": \"stage02\", \"BestSeconds\": 502, \"FastestVictorySeconds\": 0 } ] }");

            Assert.That(loaded.Gold, Is.EqualTo(120));
            Assert.That(loaded.ResultFor("stage02").BestSeconds, Is.EqualTo(502));
            Assert.That(loaded.UpgradeLevel("armor"), Is.Zero);
            loaded.SetUpgradeLevel("armor", 1);
            Assert.That(loaded.UpgradeLevel("armor"), Is.EqualTo(1));
        }

        [Test]
        public void ParseRepairsUpgrades()
        {
            ProfileData profile = ProfileData.Fresh(0);
            profile.SetUpgradeLevel("", 1);
            profile.SetUpgradeLevel("armor", -3);
            profile.SetUpgradeLevel("from-a-later-build", 2);
            profile.Upgrades.Add(new UpgradeRecord { UpgradeId = "from-a-later-build", Level = 4 });

            ProfileData loaded = ProfileData.Parse(profile.ToJson());

            Assert.That(loaded.UpgradeLevel("armor"), Is.Zero);
            Assert.That(loaded.UpgradeLevel("from-a-later-build"), Is.EqualTo(2));
            Assert.That(loaded.Upgrades.Select(u => u.UpgradeId), Is.EqualTo(new[] { "armor", "from-a-later-build" }));
        }

        [Test]
        public void ShippedStagesHaveUniqueIdsAndNames()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/_Project/Content/ContentCatalog.asset");
            LocalizationTable table = LocalizationTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt").text);

            Assert.That(catalog.Stages.Select(s => s.Id), Is.EqualTo(new[] { "stage01", "stage02" }));
            foreach (StageDefinition stage in catalog.Stages)
                Assert.That(table.TryGetEnglish(stage.NameKey, out string name) && name.Length > 0, Is.True, stage.name);
        }
    }
}
