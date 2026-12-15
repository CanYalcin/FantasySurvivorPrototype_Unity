using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Game.Tests
{
    /// <summary>A run's events reach their sounds, also while the game is paused (TECHNICAL_DESIGN.md, Section 12).</summary>
    public sealed class RunAudioTests
    {
        private GameObject m_Root;
        private PlayerHealth m_Health;
        private EnemySystem m_Enemies;
        private RunSession m_Run;
        private PauseController m_Pause;
        private LevelUpFlow m_LevelUp;
        private AudioService m_Audio;
        private RunAudio m_RunAudio;
        private EconomyConfig m_Economy;
        private SoundCatalog m_Sounds;
        private readonly List<Object> m_Created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var player = new GameObject("Player");
            player.transform.SetParent(m_Root.transform, false);
            m_Health = player.AddComponent<PlayerHealth>();
            m_Enemies = new EnemySystem(Prefab<Enemy>(), m_Root.transform);
            m_Economy = ScriptableObject.CreateInstance<EconomyConfig>();
            m_Run = new RunSession(player.AddComponent<PlayerMovement>(), m_Health, m_Enemies, new SkillSystem(),
                new PickupSystem(Prefab<Pickup>(), m_Root.transform, PickupSettings.Default), new RunState(m_Economy), new RunEvents())
            {
                Effects = new SkillEffectSystem(Prefab<SkillEffect>(), m_Root.transform),
            };
            m_Pause = new PauseController();
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/_Project/Content/ContentCatalog.asset");
            m_LevelUp = new LevelUpFlow(m_Run, m_Pause, new Loadout(), new PlayerStats(100f, 5f, 1.5f), new SkillDefinition[0], catalog.Passives, m_Economy, 1);
            m_Sounds = AssetDatabase.LoadAssetAtPath<SoundCatalog>("Assets/_Project/Content/Audio/SoundCatalog.asset");
            m_Audio = new AudioService(m_Root, m_Sounds, AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/_Project/Audio/GameMixer.mixer"));
            m_Run.Controller.Ended += _ => m_Pause.Add(PauseReason.RunEnded); // as StageRoot does, before RunAudio
            m_RunAudio = new RunAudio(m_Audio, m_Run, m_LevelUp, m_Pause);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Economy);
            foreach (Object created in m_Created)
                Object.DestroyImmediate(created);
            m_Created.Clear();
        }

        private T Prefab<T>() where T : Component
        {
            var prefab = new GameObject(typeof(T).Name).AddComponent<T>();
            prefab.transform.SetParent(m_Root.transform, false);
            return prefab;
        }

        private int Count(SoundDefinition sound) => m_Audio.StartedCount(sound);

        private void Kill(EnemyRole role)
        {
            var behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            m_Created.Add(behaviour);
            m_Created.Add(definition);
            TestAttack.Set(definition, ("m_MaxHealth", 1f), ("m_Behaviour", behaviour), ("m_Role", (int)role));
            m_Enemies.ApplyDamage(m_Enemies.Spawn(definition, new Vector2(50f, 0f)), 10f, 0f);
            m_Run.Tick(0.016f, new Rect(-5f, -3f, 10f, 6f));
        }

        [Test]
        public void ManyHitsSoundOnceAndLowHealthWarnsOnce()
        {
            for (int i = 0; i < 8; i++)
                m_Health.TakeDamage(10f);

            Assert.That(Count(m_Sounds.PlayerHurt), Is.EqualTo(1));
            Assert.That(Count(m_Sounds.LowHealth), Is.EqualTo(1));
        }

        [Test]
        public void EnemiesAndBossesDieDifferently()
        {
            Kill(EnemyRole.Ordinary);
            Assert.That((Count(m_Sounds.EnemyDeath), Count(m_Sounds.BossDeath)), Is.EqualTo((1, 0)));

            Kill(EnemyRole.MiniBoss);
            Assert.That((Count(m_Sounds.EnemyDeath), Count(m_Sounds.BossDeath)), Is.EqualTo((1, 1)));
        }

        [Test]
        public void AnExplosionSounds()
        {
            m_Run.Effects.Flash(Vector2.zero, 1f, 0f);

            Assert.That(Count(m_Sounds.Explosion), Is.EqualTo(1));
        }

        [Test]
        public void LevelingUpSoundsOnceForSeveralLevelsAndEveryCardSounds()
        {
            m_Run.AddXp(m_Run.Progress.XpToNextLevel);
            m_Run.AddXp(m_Run.Progress.XpToNextLevel);
            m_LevelUp.Tick();
            Assert.That(Count(m_Sounds.LevelUp), Is.EqualTo(1));

            m_LevelUp.Choose(0);
            Assert.That(m_LevelUp.IsOpen, Is.True);
            m_LevelUp.Choose(0);

            Assert.That(Count(m_Sounds.LevelUp), Is.EqualTo(1));
            Assert.That(Count(m_Sounds.CardChosen), Is.GreaterThanOrEqualTo(1)); // both fall into one frame here
        }

        [Test]
        public void ThePauseMenuQuietensTheMusic()
        {
            Assert.That(m_Audio.CurrentMusic, Is.SameAs(m_Sounds.FightMusic));

            m_Pause.Add(PauseReason.PauseMenu);
            Assert.That(m_Audio.IsMusicDucked, Is.True);
            m_Pause.Remove(PauseReason.PauseMenu);
            Assert.That(m_Audio.IsMusicDucked, Is.False);

            m_Pause.Add(PauseReason.PauseMenu);
            m_RunAudio.End(); // leaving the scene from the pause menu
            Assert.That(m_Audio.IsMusicDucked, Is.False);
        }

        [TestCase(RunOutcome.Victory)]
        [TestCase(RunOutcome.Defeat)]
        public void TheEndStopsTheMusicAndPlaysItsSound(RunOutcome outcome)
        {
            m_Run.Controller.EndRun(outcome);

            Assert.That(m_Audio.CurrentMusic, Is.Null);
            Assert.That((Count(m_Sounds.Victory), Count(m_Sounds.Defeat)), Is.EqualTo(outcome == RunOutcome.Victory ? (1, 0) : (0, 1)));
        }

        private int Playing => m_Root.GetComponents<AudioSource>().Count(s => !s.loop && s.isPlaying);

        // Level-up, cards, buttons and the end of a run sound while the game is paused.
        [Test]
        public void APauseHoldsWhatPlaysAndLetsNewSoundsBeHeard()
        {
            m_Audio.Play(m_Sounds.BossArrival);
            Assert.That(Playing, Is.EqualTo(1));

            m_Pause.Add(PauseReason.LevelUp);
            Assert.That(Playing, Is.Zero);
            m_Audio.Play(m_Sounds.LevelUp);
            Assert.That(Playing, Is.EqualTo(1));

            m_Pause.Remove(PauseReason.LevelUp);
            Assert.That(Playing, Is.EqualTo(2));
        }

        [Test]
        public void TheLastSoundIsHeardAfterARunThatEndedWhilePaused()
        {
            m_Audio.Play(m_Sounds.BossDeath);

            m_Run.Controller.EndRun(RunOutcome.Victory);

            Assert.That(Playing, Is.EqualTo(2)); // the boss's cry goes on
        }

        // Continue works long before the piece is over, and the menu has its own music.
        [Test]
        public void LeavingTheRunSilencesItsSounds()
        {
            m_Run.Controller.EndRun(RunOutcome.Defeat);

            m_RunAudio.End();
            m_Pause.Remove(PauseReason.RunEnded);

            Assert.That(Playing, Is.Zero);
        }

        [Test]
        public void QuickMusicChangesEndWithTheLastOne()
        {
            m_Audio.PlayMusic(m_Sounds.BossMusic);
            m_Audio.Tick(0.1f);
            m_Audio.PlayMusic(null);
            m_Audio.Tick(0.1f);
            m_Audio.PlayMusic(m_Sounds.MenuMusic);
            m_Audio.Tick(5f);

            AudioSource[] music = m_Root.GetComponents<AudioSource>().Where(s => s.loop && s.isPlaying).ToArray();
            Assert.That(music.Single().clip, Is.SameAs(m_Sounds.MenuMusic.Clips[0]));
            Assert.That(music.Single().volume, Is.EqualTo(m_Sounds.MenuMusic.Volume).Within(1e-3f));
        }

        [Test]
        public void MusicFadesInAndOut()
        {
            float Loudest() => m_Root.GetComponents<AudioSource>().Where(s => s.loop).Max(s => s.volume);
            m_Audio.Tick(0.1f);
            Assert.That(Loudest(), Is.EqualTo(0.1f).Within(1e-3f));
            m_Audio.Tick(5f);
            Assert.That(Loudest(), Is.EqualTo(m_Sounds.FightMusic.Volume).Within(1e-3f));

            m_Audio.PlayMusic(null);
            m_Audio.Tick(0.1f);
            Assert.That(Loudest(), Is.EqualTo(m_Sounds.FightMusic.Volume - 0.1f).Within(1e-3f));
            m_Audio.Tick(5f);
            Assert.That(Loudest(), Is.Zero);
        }
    }
}
