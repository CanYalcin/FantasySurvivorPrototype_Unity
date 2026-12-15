namespace Game.Core
{
    /// <summary>Says once that health became low, and again only after the player recovered (TECHNICAL_DESIGN.md, Section 12).</summary>
    public sealed class LowHealthCue
    {
        private const float k_Low = 0.3f;
        private const float k_Recovered = 0.5f;

        private bool m_Said;

        /// <summary>Returns true when the warning is due.</summary>
        public bool Update(float current, float maximum)
        {
            if (current > maximum * k_Recovered)
                m_Said = false;
            if (m_Said || current <= 0f || current >= maximum * k_Low)
                return false;

            m_Said = true;
            return true;
        }
    }
}
