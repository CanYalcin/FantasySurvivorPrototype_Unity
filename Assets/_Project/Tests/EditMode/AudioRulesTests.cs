using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Limits, levels and the low-health cue (TECHNICAL_DESIGN.md, Section 12).</summary>
    public sealed class AudioRulesTests
    {
        [Test]
        public void ManyHitsInOneFrameStartOneSound()
        {
            var limiter = new SoundLimiter();

            int started = Enumerable.Range(0, 30).Count(_ => limiter.TryStart(1f, 0.5f, 3, 0.4f, 0));

            Assert.That(started, Is.EqualTo(1));
            Assert.That(limiter.TryStart(1.49f, 0.5f, 3, 0.4f, 0), Is.False);
            Assert.That(limiter.TryStart(1.5f, 0.5f, 3, 0.4f, 0), Is.True);
            Assert.That(limiter.Started, Is.EqualTo(2));
        }

        [Test]
        public void NoMoreVoicesThanAllowed()
        {
            var limiter = new SoundLimiter();
            Assert.That(limiter.TryStart(0f, 0f, 2, 1f, 0), Is.True);
            Assert.That(limiter.TryStart(0.1f, 0f, 2, 1f, 0), Is.True);

            Assert.That(limiter.TryStart(0.2f, 0f, 2, 1f, 0), Is.False);
            Assert.That(limiter.TryStart(1f, 0f, 2, 1f, 0), Is.True); // the first has ended
        }

        [Test]
        public void TheSameVariantNeverPlaysTwiceInARow()
        {
            var limiter = new SoundLimiter();
            var random = new System.Random(1);
            // In a crowd most hits are left out; those must not count as the last variant.
            var clips = new System.Collections.Generic.List<int>();
            for (float now = 0f; now < 100f; now += 0.1f)
            {
                int clip = limiter.NextClip(3, random);
                if (limiter.TryStart(now, 0.5f, 1, 0.3f, clip))
                    clips.Add(clip);
            }

            Assert.That(clips.Distinct().Count(), Is.EqualTo(3));
            Assert.That(clips.Skip(1).Zip(clips, (a, b) => a == b).Any(same => same), Is.False);
            Assert.That(new SoundLimiter().NextClip(1, random), Is.Zero);
        }

        [TestCase(1f, 0f)]
        [TestCase(0.5f, -6.02f)]
        [TestCase(0.1f, -20f)]
        [TestCase(0f, -80f)]
        public void VolumesBecomeDecibels(float volume, float decibels)
        {
            Assert.That(AudioLevels.ToDecibels(volume), Is.EqualTo(decibels).Within(0.01f));
        }

        [Test]
        public void TheLowHealthCueComesOnceUntilThePlayerRecovers()
        {
            var cue = new LowHealthCue();
            float[] health = { 100f, 31f, 29f, 10f, 40f, 20f, 51f, 35f, 25f };

            Assert.That(health.Select(h => cue.Update(h, 100f)), Is.EqualTo(new[] { false, false, true, false, false, false, false, false, true }));
            Assert.That(new LowHealthCue().Update(0f, 100f), Is.False); // death has its own sound
        }
    }
}
