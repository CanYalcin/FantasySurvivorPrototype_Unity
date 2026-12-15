using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace Game.Runtime
{
    /// <summary>
    /// Plays sounds and music for the whole application (TECHNICAL_DESIGN.md, Sections 4 and 12). It survives scene changes,
    /// so the music fades from one scene to the next.
    /// </summary>
    public sealed class AudioService
    {
        private const int k_Voices = 16;
        private const float k_DuckedMusic = 0.5f;
        private const float k_FadeSeconds = 1f;

        private readonly AudioMixer m_Mixer;
        private readonly AudioSource[] m_Voices = new AudioSource[k_Voices];
        private readonly bool[] m_IsPaused = new bool[k_Voices];
        private readonly Dictionary<SoundDefinition, SoundLimiter> m_Limiters = new Dictionary<SoundDefinition, SoundLimiter>();
        private readonly System.Random m_Random = new System.Random();

        // The music fades from the one source to the other.
        private AudioSource m_Music;
        private AudioSource m_FadingMusic;
        private float m_Ducking = 1f;

        /// <param name="host">Carries the audio sources; must survive scene changes.</param>
        public AudioService(GameObject host, SoundCatalog sounds, AudioMixer mixer)
        {
            Sounds = sounds;
            m_Mixer = mixer;
            AudioMixerGroup effects = mixer.FindMatchingGroups("Master/Effects")[0];
            AudioMixerGroup music = mixer.FindMatchingGroups("Master/Music")[0];
            for (int i = 0; i < k_Voices; i++)
                m_Voices[i] = CreateSource(host, effects);
            m_Music = CreateSource(host, music);
            m_FadingMusic = CreateSource(host, music);
            m_Music.loop = m_FadingMusic.loop = true;
            m_Music.volume = m_FadingMusic.volume = 0f;
        }

        public SoundCatalog Sounds { get; }

        /// <summary>The music that plays or fades in; null for silence.</summary>
        public SoundDefinition CurrentMusic { get; private set; }

        /// <summary>The music is quieter, because the pause menu is open.</summary>
        public bool IsMusicDucked { get; set; }

        /// <summary>How often a sound has started, after its limits.</summary>
        public int StartedCount(SoundDefinition sound) => m_Limiters.TryGetValue(sound, out SoundLimiter limiter) ? limiter.Started : 0;

        /// <summary>Plays the sound unless its limits leave it out.</summary>
        public void Play(SoundDefinition sound)
        {
            if (!m_Limiters.TryGetValue(sound, out SoundLimiter limiter))
                m_Limiters.Add(sound, limiter = new SoundLimiter());

            int voice = FreeVoice();
            if (voice < 0)
                return;

            int variant = limiter.NextClip(sound.Clips.Count, m_Random);
            AudioClip clip = sound.Clips[variant];
            float pitch = 1f + ((float)m_Random.NextDouble() * 2f - 1f) * sound.PitchVariation;
            if (!limiter.TryStart(Time.unscaledTime, sound.MinInterval, sound.MaxVoices, clip.length / pitch, variant))
                return;

            AudioSource source = m_Voices[voice];
            source.clip = clip;
            source.volume = sound.Volume;
            source.pitch = pitch;
            source.Play();
        }

        /// <summary>Holds the sounds that play now, or lets them go on. Sounds started while held are heard.</summary>
        public void HoldEffects(bool hold)
        {
            for (int i = 0; i < k_Voices; i++)
            {
                if (hold && m_Voices[i].isPlaying)
                {
                    m_Voices[i].Pause();
                    m_IsPaused[i] = true;
                }
                else if (!hold && m_IsPaused[i])
                {
                    m_Voices[i].UnPause();
                    m_IsPaused[i] = false;
                }
            }
        }

        /// <summary>Silences every effect, also the held ones.</summary>
        public void StopEffects()
        {
            for (int i = 0; i < k_Voices; i++)
            {
                if (m_Voices[i] != null) // already destroyed when the application quits
                    m_Voices[i].Stop();
                m_IsPaused[i] = false;
            }
        }

        /// <summary>Fades to this music; null fades to silence. Nothing happens when it plays already.</summary>
        public void PlayMusic(SoundDefinition music)
        {
            if (music == CurrentMusic)
                return;

            CurrentMusic = music;
            (m_Music, m_FadingMusic) = (m_FadingMusic, m_Music);
            m_Music.Stop();
            m_Music.volume = 0f;
            if (music == null)
                return;

            m_Music.clip = music.Clips[0];
            m_Music.Play();
        }

        /// <summary>Fades the music; called every frame, also while the game is paused.</summary>
        public void Tick(float unscaledDeltaTime)
        {
            float step = unscaledDeltaTime / k_FadeSeconds;
            m_Ducking = Mathf.MoveTowards(m_Ducking, IsMusicDucked ? k_DuckedMusic : 1f, step * 2f);
            m_Music.volume = Mathf.MoveTowards(m_Music.volume, CurrentMusic != null ? CurrentMusic.Volume * m_Ducking : 0f, step);
            m_FadingMusic.volume = Mathf.MoveTowards(m_FadingMusic.volume, 0f, step);
            if (m_FadingMusic.volume <= 0f && m_FadingMusic.isPlaying)
                m_FadingMusic.Stop();
        }

        /// <summary>Sets a group's volume, 0 to 1. The mixer ignores this before the first frame's <c>Start</c>.</summary>
        public void SetVolume(AudioGroup group, float volume) => m_Mixer.SetFloat(group + "Volume", AudioLevels.ToDecibels(volume));

        private int FreeVoice()
        {
            for (int i = 0; i < k_Voices; i++)
                if (!m_IsPaused[i] && !m_Voices[i].isPlaying)
                    return i;
            return -1;
        }

        private static AudioSource CreateSource(GameObject host, AudioMixerGroup group)
        {
            AudioSource source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = group;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
