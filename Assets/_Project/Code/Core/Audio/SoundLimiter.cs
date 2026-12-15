using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Keeps one sound from piling up: its interval, its voices and its last variant (TECHNICAL_DESIGN.md, Section 12).</summary>
    public sealed class SoundLimiter
    {
        private readonly List<float> m_EndTimes = new List<float>(4);
        private float m_NextStart = float.NegativeInfinity;
        private int m_LastClip = -1;

        /// <summary>How often the sound has started.</summary>
        public int Started { get; private set; }

        /// <summary>Returns false when the sound must be left out this time.</summary>
        /// <param name="length">Seconds the clip will sound.</param>
        /// <param name="clip">The variant that will sound, from <see cref="NextClip"/>.</param>
        public bool TryStart(float now, float minInterval, int maxVoices, float length, int clip)
        {
            if (now < m_NextStart)
                return false;

            for (int i = m_EndTimes.Count - 1; i >= 0; i--)
                if (m_EndTimes[i] <= now)
                    m_EndTimes.RemoveAt(i);
            if (m_EndTimes.Count >= maxVoices)
                return false;

            m_EndTimes.Add(now + length);
            m_NextStart = now + minInterval;
            m_LastClip = clip;
            Started++;
            return true;
        }

        /// <summary>A random variant, never the last one that sounded when there is another.</summary>
        public int NextClip(int count, System.Random random)
        {
            return count < 2 || m_LastClip < 0 ? random.Next(count) : (m_LastClip + 1 + random.Next(count - 1)) % count;
        }
    }
}
