using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// One sound or piece of music: its clips, its volume and how often it may play (TECHNICAL_DESIGN.md, Section 12).
    /// Exchanging a sound means exchanging the clips here.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Sound Definition", fileName = "SoundDefinition")]
    public sealed class SoundDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Variants; the same one never plays twice in a row.")]
        private AudioClip[] m_Clips = new AudioClip[0];

        [SerializeField, Range(0f, 1f)]
        private float m_Volume = 1f;

        [SerializeField, Range(0f, 0.3f), Tooltip("Random change of pitch: 0.1 is up to 10% higher or lower.")]
        private float m_PitchVariation;

        [SerializeField, Min(0f), Tooltip("Seconds from one start to the next; what comes sooner is left out.")]
        private float m_MinInterval;

        [SerializeField, Min(1), Tooltip("How many of it may sound at once.")]
        private int m_MaxVoices = 1;

        public IReadOnlyList<AudioClip> Clips => m_Clips;
        public float Volume => m_Volume;
        public float PitchVariation => m_PitchVariation;
        public float MinInterval => m_MinInterval;
        public int MaxVoices => m_MaxVoices;
    }
}
