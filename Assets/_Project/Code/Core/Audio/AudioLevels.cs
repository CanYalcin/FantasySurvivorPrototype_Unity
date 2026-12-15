using UnityEngine;

namespace Game.Core
{
    /// <summary>Turns a slider's 0–1 into the decibels of the Audio Mixer (TECHNICAL_DESIGN.md, Section 12).</summary>
    public static class AudioLevels
    {
        public const float k_Silence = -80f;

        public static float ToDecibels(float volume) => volume <= 0.0001f ? k_Silence : Mathf.Log10(Mathf.Min(volume, 1f)) * 20f;
    }
}
