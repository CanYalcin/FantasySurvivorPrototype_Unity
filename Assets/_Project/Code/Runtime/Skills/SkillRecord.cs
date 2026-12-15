namespace Game.Runtime
{
    /// <summary>What a skill did in the run. Projectiles and burning enemies hold it too, so their damage is written to the skill.</summary>
    public sealed class SkillRecord
    {
        /// <summary>Run time of the first tick; negative before it.</summary>
        public float StartTime { get; internal set; } = -1f;

        /// <summary>Health that enemies lost. A double, because late in a run a float no longer counts small hits.</summary>
        public double Damage { get; private set; }

        internal void Add(float damage) => Damage += damage;
    }
}
