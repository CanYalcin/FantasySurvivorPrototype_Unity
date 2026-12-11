using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>Every skill and passive the player can own has an icon (phase 3b-2 design, Section 7.5).</summary>
    public sealed class IconTests
    {
        [Test]
        public void EveryOfferedItemHasAnIcon()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/_Project/Content/ContentCatalog.asset");
            var basicAttack = AssetDatabase.LoadAssetAtPath<SkillDefinition>("Assets/_Project/Content/Skills/BasicAttack.asset");

            Assert.That(basicAttack.Icon, Is.Not.Null, basicAttack.Id);
            foreach (SkillDefinition skill in catalog.Skills)
                Assert.That(skill.Icon, Is.Not.Null, skill.Id);
            foreach (PassiveDefinition passive in catalog.Passives)
                Assert.That(passive.Icon, Is.Not.Null, passive.Id);
            Assert.That(catalog.Skills.Count + catalog.Passives.Count, Is.EqualTo(11));

            int evolved = 0;
            foreach (SkillDefinition skill in new[] { basicAttack }.Concat(catalog.Skills))
            {
                if (skill.EvolvedForm == null)
                    continue;
                evolved++;
                Assert.That(skill.EvolvedForm.Icon, Is.Not.Null, skill.EvolvedForm.Id);
            }

            Assert.That(evolved, Is.EqualTo(3));
        }
    }
}
