using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// Enforces that a melee enemy can reach the player (TECHNICAL_DESIGN.md, Section 7.3): its contact range must be
    /// longer than the distance at which its behaviour stops. Checked here rather than in an Editor warning, because
    /// <see cref="EnemyDefinition"/> (Core) cannot see the behaviour's stopping distance (Runtime).
    /// </summary>
    public sealed class EnemyContactRulesTests
    {
        private static IEnumerable<EnemyDefinition> AllDefinitions()
        {
            return AssetDatabase.FindAssets("t:" + nameof(EnemyDefinition))
                .Select(guid => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(definition => definition != null);
        }

        [Test]
        public void AtLeastOneContactEnemyExists()
        {
            // Guards the rule test below against passing vacuously.
            Assert.That(AllDefinitions().Any(d => d.ContactDamage > 0f), Is.True);
        }

        [Test]
        public void ContactRangeIsLongerThanStoppingDistance()
        {
            var violations = AllDefinitions()
                .Where(d => d.ContactDamage > 0f && d.Behaviour is ChaseBehaviour chase && d.ContactRange <= chase.StoppingDistance)
                .Select(d => $"{d.name}: contact range {d.ContactRange} <= stopping distance {((ChaseBehaviour)d.Behaviour).StoppingDistance}")
                .ToList();

            Assert.That(violations, Is.Empty, "A contact-damage enemy must be able to reach the player.");
        }
    }
}
