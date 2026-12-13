using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The bar over a boss, on the shipped mini-boss prefab (TECHNICAL_DESIGN.md, Section 7.4; phase 4c-1 design, Section 7.8).</summary>
    public sealed class BossHealthBarTests
    {
        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private EnemyDefinition m_Definition;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_Enemies = new EnemySystem(new GameObject("Shared Prefab", typeof(Enemy)).GetComponent<Enemy>(), m_Root.transform);
            m_Definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Content/Enemies/MiniBoss.asset");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(GameObject.Find("Shared Prefab"));
        }

        [Test]
        public void FillFollowsHealth()
        {
            Enemy boss = m_Enemies.Spawn(m_Definition, Vector2.zero);
            var bar = boss.GetComponentInChildren<BossHealthBar>();
            Transform fill = bar.transform.Find("Fill");
            bar.Refresh();
            float full = fill.lossyScale.x;
            float left = fill.position.x - full * 0.5f;

            m_Enemies.ApplyDamage(boss, m_Definition.MaxHealth * 0.5f, 0f);
            bar.Refresh();
            Assert.That(fill.lossyScale.x, Is.EqualTo(full * 0.5f).Within(1e-4f));
            Assert.That(fill.position.x - fill.lossyScale.x * 0.5f, Is.EqualTo(left).Within(1e-4f));

            // A reused boss starts with a full bar.
            m_Enemies.Despawn(boss);
            Assert.That(m_Enemies.Spawn(m_Definition, Vector2.zero), Is.SameAs(boss));
            bar.Refresh();
            Assert.That(fill.lossyScale.x, Is.EqualTo(full).Within(1e-4f));
        }

        [Test]
        public void BarKeepsItsSizeWhateverTheBossScale()
        {
            Enemy boss = m_Enemies.Spawn(m_Definition, Vector2.zero);
            var bar = boss.GetComponentInChildren<BossHealthBar>();
            bar.Refresh();

            Assert.That(bar.transform.lossyScale.x, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(bar.transform.position.y, Is.GreaterThan(m_Definition.Scale * 0.5f)); // above the body
        }
    }
}
