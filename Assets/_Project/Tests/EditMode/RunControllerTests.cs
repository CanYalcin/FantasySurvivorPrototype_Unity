using Game.Runtime;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The run's exactly-once end (TECHNICAL_DESIGN.md, Section 6).</summary>
    public sealed class RunControllerTests
    {
        [Test]
        public void StartsPlaying()
        {
            Assert.That(new RunController().State, Is.EqualTo(RunState.Playing));
        }

        [Test]
        public void EndRunEndsTheRunWithTheOutcome()
        {
            var controller = new RunController();
            int calls = 0;
            RunOutcome received = RunOutcome.Victory;
            controller.Ended += outcome => { calls++; received = outcome; };

            Assert.That(controller.EndRun(RunOutcome.Defeat), Is.True);
            Assert.That(controller.State, Is.EqualTo(RunState.Ended));
            Assert.That(controller.Outcome, Is.EqualTo(RunOutcome.Defeat));
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(received, Is.EqualTo(RunOutcome.Defeat));
        }

        [Test]
        public void SecondEndRunIsIgnored()
        {
            var controller = new RunController();
            int calls = 0;
            controller.Ended += _ => calls++;
            controller.EndRun(RunOutcome.Defeat);

            Assert.That(controller.EndRun(RunOutcome.Victory), Is.False);
            Assert.That(controller.Outcome, Is.EqualTo(RunOutcome.Defeat));
            Assert.That(calls, Is.EqualTo(1));
        }
    }
}
