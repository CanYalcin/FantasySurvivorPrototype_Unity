using System.Linq;
using System.Reflection;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Game.Tests
{
    /// <summary>The shipped sounds, their limits and the mixer (Docs/Specs/2026-12-15-audio-design.md).</summary>
    public sealed class AudioContentTests
    {
        private static SoundCatalog Catalog => AssetDatabase.LoadAssetAtPath<SoundCatalog>("Assets/_Project/Content/Audio/SoundCatalog.asset");

        [Test]
        public void EveryEventHasASoundWithClips()
        {
            foreach (FieldInfo field in typeof(SoundCatalog).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var sound = (SoundDefinition)field.GetValue(Catalog);
                Assert.That(sound, Is.Not.Null, field.Name);
                Assert.That(sound.Clips.Count, Is.GreaterThan(0), field.Name);
                Assert.That(sound.Clips.All(clip => clip != null), Is.True, field.Name);
            }
        }

        // A sound that loads at its first play would stall the fight.
        [Test]
        public void EffectsAreLoadedBeforeTheyPlay()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio/Effects" }))
                Assert.That(((AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid))).defaultSampleSettings.preloadAudioData, Is.True, AssetDatabase.GUIDToAssetPath(guid));
        }

        [Test]
        public void FrequentSoundsAreLimited()
        {
            Assert.That(Catalog.PlayerHurt.MinInterval, Is.EqualTo(0.5f));
            Assert.That(Catalog.PlayerHurt.Clips.Count, Is.EqualTo(3));
            Assert.That(Catalog.EnemyDeath.MinInterval, Is.EqualTo(1f / 6f).Within(1e-4f));
            Assert.That(Catalog.Explosion.MinInterval, Is.EqualTo(0.2f));
        }

        [Test]
        public void OnlyTheSwordAndTremorSoundWhenActivated()
        {
            string[] loud = AssetDatabase.FindAssets("t:SkillDefinition", new[] { "Assets/_Project/Content" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<SkillDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(skill => skill.Sound != null).Select(skill => skill.Id).OrderBy(id => id).ToArray();

            Assert.That(loud, Is.EqualTo(new[] { "basic_attack", "tremor", "twin_slash" }));
        }

        [Test]
        public void TheMixerHasAVolumePerSlider()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/_Project/Audio/GameMixer.mixer");

            foreach (AudioGroup group in System.Enum.GetValues(typeof(AudioGroup)))
                Assert.That(mixer.GetFloat(group + "Volume", out _), Is.True, group.ToString());
            Assert.That(mixer.FindMatchingGroups("Master/Music").Length, Is.EqualTo(1));
            Assert.That(mixer.FindMatchingGroups("Master/Effects").Length, Is.EqualTo(1));
        }

        [Test]
        public void TheApplicationHasItsSounds()
        {
            var root = new SerializedObject(AssetDatabase.LoadAssetAtPath<AppRoot>("Assets/_Project/Resources/AppRoot.prefab"));

            Assert.That(root.FindProperty("m_Sounds").objectReferenceValue, Is.SameAs(Catalog));
            Assert.That(root.FindProperty("m_AudioMixer").objectReferenceValue, Is.Not.Null);
        }
    }
}
