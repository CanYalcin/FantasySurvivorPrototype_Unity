using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Defence damage reduction (TECHNICAL_DESIGN.md, Section 7.1).</summary>
    public sealed class DamageRulesTests
    {
        [Test]
        public void ZeroDefenceTakesFullDamage() => Assert.That(DamageRules.Reduce(10f, 0f), Is.EqualTo(10f).Within(1e-5f));

        [Test]
        public void HundredDefenceHalvesDamage() => Assert.That(DamageRules.Reduce(10f, 100f), Is.EqualTo(5f).Within(1e-5f));

        [Test]
        public void TwoHundredDefenceLeavesAThird() => Assert.That(DamageRules.Reduce(9f, 200f), Is.EqualTo(3f).Within(1e-5f));

        [Test]
        public void NegativeDefenceCountsAsZero() => Assert.That(DamageRules.Reduce(10f, -50f), Is.EqualTo(10f).Within(1e-5f));

        [Test]
        public void NegativeBaseDamageCountsAsZero() => Assert.That(DamageRules.Reduce(-5f, 0f), Is.EqualTo(0f));
    }
}
