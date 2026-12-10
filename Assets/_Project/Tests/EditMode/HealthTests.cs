using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The player health model (TECHNICAL_DESIGN.md, Section 7.1).</summary>
    public sealed class HealthTests
    {
        [Test]
        public void StartsFull()
        {
            var health = new Health(100f);

            Assert.That(health.Current, Is.EqualTo(100f));
            Assert.That(health.Maximum, Is.EqualTo(100f));
            Assert.That(health.IsDead, Is.False);
        }

        [Test]
        public void DamageReducesHealthThroughDefence()
        {
            var health = new Health(100f);

            Assert.That(health.ApplyDamage(10f, 100f), Is.EqualTo(5f).Within(1e-5f));
            Assert.That(health.Current, Is.EqualTo(95f).Within(1e-5f));
        }

        [Test]
        public void HealthNeverGoesBelowZero()
        {
            var health = new Health(10f);

            Assert.That(health.ApplyDamage(50f, 0f), Is.EqualTo(10f).Within(1e-5f));
            Assert.That(health.Current, Is.EqualTo(0f));
        }

        [Test]
        public void DeathHappensExactlyOnce()
        {
            var health = new Health(10f);
            health.ApplyDamage(10f, 0f);

            Assert.That(health.IsDead, Is.True);
            Assert.That(health.ApplyDamage(5f, 0f), Is.EqualTo(0f));
        }

        [Test]
        public void DeadHealthIgnoresDamageHealingAndRegeneration()
        {
            var health = new Health(10f);
            health.ApplyDamage(10f, 0f);

            Assert.That(health.Heal(10f), Is.EqualTo(0f));
            Assert.That(health.Regenerate(5f, 1f), Is.EqualTo(0f));
            Assert.That(health.Current, Is.EqualTo(0f));
            Assert.That(health.IsDead, Is.True);
        }

        [Test]
        public void HealingIsClampedToMaximum()
        {
            var health = new Health(100f);
            health.ApplyDamage(5f, 0f);

            Assert.That(health.Heal(20f), Is.EqualTo(5f).Within(1e-5f));
            Assert.That(health.Current, Is.EqualTo(100f));
        }

        [Test]
        public void NegativeHealingDoesNothing()
        {
            var health = new Health(100f);
            health.ApplyDamage(10f, 0f);

            Assert.That(health.Heal(-5f), Is.EqualTo(0f));
            Assert.That(health.Current, Is.EqualTo(90f).Within(1e-5f));
        }

        [Test]
        public void RegenerationHealsRateTimesTime()
        {
            var health = new Health(100f);
            health.ApplyDamage(10f, 0f);

            Assert.That(health.Regenerate(0.5f, 4f), Is.EqualTo(2f).Within(1e-5f));
            Assert.That(health.Current, Is.EqualTo(92f).Within(1e-5f));
        }

        [Test]
        public void SmallHitsAccumulate()
        {
            var health = new Health(100f);
            for (int i = 0; i < 100; i++)
                health.ApplyDamage(0.01f, 0f);

            Assert.That(health.Current, Is.EqualTo(99f).Within(1e-3f));
        }

        [Test]
        public void NonPositiveMaximumThrows()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Health(0f));
        }

        [Test]
        public void RaisingTheMaximumKeepsTheMissingAmount()
        {
            var health = new Health(100f);
            health.ApplyDamage(40f, 0f);

            health.SetMaximum(120f);

            Assert.That(health.Current, Is.EqualTo(80f));
            Assert.That(health.Maximum, Is.EqualTo(120f));
        }

        [Test]
        public void RaisingTheMaximumCapsAtTheNewMaximum()
        {
            var health = new Health(100f);

            health.SetMaximum(120f);

            Assert.That(health.Current, Is.EqualTo(120f));
        }

        [Test]
        public void LoweringTheMaximumCapsCurrent()
        {
            var health = new Health(100f);

            health.SetMaximum(80f);

            Assert.That(health.Current, Is.EqualTo(80f));
            Assert.That(health.Maximum, Is.EqualTo(80f));
        }

        [Test]
        public void RaisingTheMaximumDoesNotReviveTheDead()
        {
            var health = new Health(100f);
            health.ApplyDamage(100f, 0f);

            health.SetMaximum(120f);

            Assert.That(health.IsDead, Is.True);
            Assert.That(health.Current, Is.EqualTo(0f));
        }

        [Test]
        public void SetMaximumWithNonPositiveValueThrows()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Health(100f).SetMaximum(0f));
        }

        [Test]
        public void ResetRestoresFullHealthAndClearsDeath()
        {
            var health = new Health(10f);
            health.ApplyDamage(10f, 0f);

            health.Reset(25f);

            Assert.That(health.Current, Is.EqualTo(25f));
            Assert.That(health.Maximum, Is.EqualTo(25f));
            Assert.That(health.IsDead, Is.False);
            Assert.That(health.ApplyDamage(5f, 0f), Is.EqualTo(5f));
        }

        [Test]
        public void ResetWithNonPositiveMaximumThrows()
        {
            var health = new Health(10f);

            Assert.Throws<ArgumentOutOfRangeException>(() => health.Reset(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => health.Reset(-1f));
        }
    }
}
