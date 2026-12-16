namespace Game.Runtime
{
    /// <summary>What a skill did in the run. Projectiles and burning enemies hold it too, so their damage is written to the skill.</summary>
    public sealed class SkillRecord
    {
        /// <summary>Seconds it was owned and ticked. Not a start time, because developer tools can jump the run time.</summary>
        public float Seconds { get; internal set; }

        /// <summary>Health that enemies lost. A double, because late in a run a float no longer counts small hits.</summary>
        public double Damage { get; private set; }

        internal void Add(float damage) => Damage += damage;
    }
}
