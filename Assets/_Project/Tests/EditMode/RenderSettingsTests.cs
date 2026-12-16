using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Render settings that cost frames on the test phone (TECHNICAL_DESIGN.md, Section 13).</summary>
    public sealed class RenderSettingsTests
    {
        /// <summary>HDR adds an intermediate target and a copy per frame; nothing uses it without post-processing.</summary>
        [Test]
        public void HdrIsOff()
        {
            var pipeline = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Settings/UniversalRP.asset"));

            Assert.That(pipeline.FindProperty("m_SupportsHDR").boolValue, Is.False);
        }

        /// <summary>With it on, Unity 6000.3 presents up to 6% of the frames late in portrait although the CPU has half of each frame to spare.</summary>
        [Test]
        public void OptimizedFramePacingIsOff()
        {
            Assert.That(PlayerSettings.Android.optimizedFramePacing, Is.False);
        }
    }
}
