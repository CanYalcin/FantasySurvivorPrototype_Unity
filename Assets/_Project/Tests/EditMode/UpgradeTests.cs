using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Permanent upgrades: their levels, totals and shipped values (TECHNICAL_DESIGN.md, Sections 7.2 and 8).</summary>
    public sealed class UpgradeTests
    {
        private readonly List<Object> m_Created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in m_Created)
                Object.DestroyImmediate(created);
            m_Created.Clear();
        }

        /// <summary>An upgrade whose levels cost 50, 100, 175, 275 and 400 Gold, for tests.</summary>
        public static UpgradeDefinition Create(string id, UpgradeGroup group, params (UpgradeEffect effect, float amount)[] levels) => CreateForSkill(null, id, group, levels);

        public static UpgradeDefinition CreateForSkill(SkillDefinition skill, string id, UpgradeGroup group, params (UpgradeEffect effect, float amount)[] levels)
        {
            int[] prices = { 50, 100, 175, 275, 400 };
            var upgrade = ScriptableObject.CreateInstance<UpgradeDefinition>();
            var serialized = new SerializedObject(upgrade);
            serialized.FindProperty("m_Id").stringValue = id;
            serialized.FindProperty("m_NameKey").stringValue = "upgrade." + id;
            serialized.FindProperty("m_Group").enumValueIndex = (int)group;
            serialized.FindProperty("m_Skill").objectReferenceValue = skill;
            SerializedProperty list = serialized.FindProperty("m_Levels");
            list.arraySize = levels.Length;
            for (int i = 0; i < levels.Length; i++)
            {
                SerializedProperty level = list.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("Effect").enumValueIndex = (int)levels[i].effect;
                level.FindPropertyRelative("Amount").floatValue = levels[i].amount;
                level.FindPropertyRelative("Price").intValue = prices[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return upgrade;
        }

        private UpgradeDefinition Health()
        {
            UpgradeDefinition upgrade = Create("max_health", UpgradeGroup.General, (UpgradeEffect.MaxHealth, 10f), (UpgradeEffect.MaxHealth, 15f),
                (UpgradeEffect.HealthPickupPercent, 0.05f), (UpgradeEffect.MaxHealth, 25f), (UpgradeEffect.MaxHealthPercent, 0.1f));
            m_Created.Add(upgrade);
            return upgrade;
        }

        [Test]
        public void TotalsSumTheBoughtLevelsPerEffect()
        {
            var totals = new UpgradeTotals();

            totals.Add(Health(), 4);

            Assert.That(totals[UpgradeEffect.MaxHealth], Is.EqualTo(50f));
            Assert.That(totals[UpgradeEffect.MaxHealthPercent], Is.Zero);
            Assert.That(totals[UpgradeEffect.HealthPickupPercent], Is.EqualTo(0.05f).Within(1e-6f));
        }

        [Test]
        public void LevelsAboveTheMaximumAddNothingMore()
        {
            var totals = new UpgradeTotals();

            totals.Add(Health(), 9);

            Assert.That(totals[UpgradeEffect.MaxHealth], Is.EqualTo(50f));
        }

        [Test]
        public void ApplyAddsTheFlatAmountAndThenThePercentage()
        {
            var totals = new UpgradeTotals();
            totals.Add(Health(), 5);

            Assert.That(totals.Apply(100f, UpgradeEffect.MaxHealth, UpgradeEffect.MaxHealthPercent), Is.EqualTo(165f).Within(1e-3f));
            Assert.That(UpgradeTotals.None.Apply(100f, UpgradeEffect.MaxHealth, UpgradeEffect.MaxHealthPercent), Is.EqualTo(100f));
        }

        private static ContentCatalog Catalog => AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/_Project/Content/ContentCatalog.asset");

        private static string Describe(UpgradeDefinition upgrade) =>
            $"{upgrade.Group} {upgrade.Id}{(upgrade.Skill != null ? " (" + upgrade.Skill.Id + ")" : "")}: " + string.Join(", ", upgrade.Levels.Select(l => $"{l.Effect} {l.Amount.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)}"));

        // The table of the phase 5b design, Section 2.
        [Test]
        public void ShippedUpgradesMatchTheDesign()
        {
            Assert.That(Catalog.Upgrades.Select(Describe), Is.EqualTo(new[]
            {
                "General max_health: MaxHealth 10, MaxHealth 15, HealthPickupPercent 0.05, MaxHealth 25, MaxHealthPercent 0.1",
                "General health_regen: Regeneration 0.25, Regeneration 0.25, LowHealthRegenerationPercent 1, Regeneration 0.5, RegenerationPercent 0.25",
                "General armor: Defence 5, Defence 10, Defence 10, Defence 15, DefencePercent 0.1",
                "General pickup_range: PickupRadiusPercent 0.1, PickupRadiusPercent 0.1, XpPercent 0.05, PickupRadiusPercent 0.1, XpPercent 0.1",
                "Warrior damage: DamagePercent 0.03, DamagePercent 0.03, StrongEnemyDamagePercent 0.15, DamagePercent 0.06, DamagePercent 0.08",
                "Warrior area: AreaPercent 0.02, AreaPercent 0.03, AreaPercent 0.03, AreaPercent 0.03, AreaPercent 0.04",
                "Warrior attack_speed: CooldownPercent 0.01, CooldownPercent 0.02, CooldownPercent 0.02, CooldownPercent 0.02, CooldownPercent 0.03",
                // Phase 5d design, Section 2.
                "Skill skill_sword_swing (basic_attack): SkillDamagePercent 0.08, SwingAngle 20, SkillCooldownPercent 0.06, SkillDamagePercent 0.1, FullCircle 4",
                "Skill skill_fireball (fireball): SkillDamagePercent 0.1, BurnChancePercent 0.1, SkillDamagePercent 0.1, BurnDamagePercent 0.3, BlastRadius 0.4",
                "Skill skill_icicle_shard (icicle_shard): SkillDamagePercent 0.1, SlowSeconds 0.5, SkillCooldownPercent 0.1, SlowPercent 0.1, ExtraProjectiles 2",
                "Skill skill_gale_blade (gale_blade): SkillDamagePercent 0.1, Pierce 2, RangePercent 0.2, SkillDamagePercent 0.1, Boomerang 1",
                "Skill skill_tremor (tremor): SkillDamagePercent 0.1, SkillAreaPercent 0.08, SkillDamagePercent 0.12, SkillAreaPercent 0.1, Aftershock 1",
                "Skill skill_orbiting_blades (orbiting_blades): SkillDamagePercent 0.1, HitIntervalPercent 0.15, BladeSizePercent 0.12, SkillDamagePercent 0.12, BladeThrow 1",
            }));
            foreach (UpgradeDefinition upgrade in Catalog.Upgrades)
                Assert.That(upgrade.Levels.Select(l => l.Price), Is.EqualTo(new[] { 50, 100, 175, 275, upgrade.Group == UpgradeGroup.Skill ? 600 : 400 }), upgrade.Id);
        }

        [Test]
        public void ShippedUpgradesHaveUniqueIdsNamesAndIcons()
        {
            LocalizationTable table = LocalizationTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt").text);

            Assert.That(Catalog.Upgrades.Select(u => u.Id), Is.Unique);
            foreach (UpgradeDefinition upgrade in Catalog.Upgrades)
            {
                Assert.That(table.TryGetEnglish(upgrade.NameKey, out string name) && name.Length > 0, Is.True, upgrade.Id);
                Assert.That(upgrade.Icon, Is.Not.Null, upgrade.Id);
            }
        }
    }
}
