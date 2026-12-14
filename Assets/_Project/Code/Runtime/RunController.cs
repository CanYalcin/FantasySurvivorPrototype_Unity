using System;

namespace Game.Runtime
{
    public enum RunPhase
    {
        Playing,
        Ended,
    }

    public enum RunOutcome
    {
        Victory,
        Defeat,
    }

    /// <summary>
    /// The run's lifecycle state (TECHNICAL_DESIGN.md, Section 6). Victory, death and Abandon Run all end the run
    /// through <see cref="EndRun"/>, which takes effect exactly once.
    /// </summary>
    /// <remarks>
    /// Playing and Ended only; pauses and level-ups are pause reasons. Adding the settled Gold to the wallet arrives in
    /// phase 5.
    /// </remarks>
    public sealed class RunController
    {
        public RunPhase Phase { get; private set; } = RunPhase.Playing;

        /// <summary>How the run ended; meaningful only once <see cref="Phase"/> is Ended.</summary>
        public RunOutcome Outcome { get; private set; }

        /// <summary>Raised once, when the run ends.</summary>
        public event Action<RunOutcome> Ended;

        /// <summary>Ends the run. Returns false, and changes nothing, if the run has already ended.</summary>
        public bool EndRun(RunOutcome outcome)
        {
            if (Phase == RunPhase.Ended)
                return false;

            Phase = RunPhase.Ended;
            Outcome = outcome;
            Ended?.Invoke(outcome);
            return true;
        }
    }
}
