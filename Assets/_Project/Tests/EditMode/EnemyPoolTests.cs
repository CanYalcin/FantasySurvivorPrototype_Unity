using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>One pool per enemy prefab behind a single registry (TECHNICAL_DESIGN.md, Section 7.4; phase 4c-1 design, Section 7.2).</summary>
    public sealed class EnemyPoolTests
    {
        private GameObject m_Root;
        private GameObject m_OwnPrefab;
        private EnemySystem m_System;
        private TestStillBehaviour m_Behaviour;
        private EnemyDefinition m_Shared;
        private EnemyDefinition m_Own;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_System = new EnemySystem(CreatePrefab("Shared Prefab").GetComponent<Enemy>(), m_Root.transform);
            m_OwnPrefab = CreatePrefab("Own Prefab");
            new GameObject("Marker").transform.SetParent(m_OwnPrefab.transform, false);

            m_Behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_Shared = CreateDefinition(null);
            m_Own = CreateDefinition(m_OwnPrefab);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Shared);
            Object.DestroyImmediate(m_Own);
            Object.DestroyImmediate(m_Behaviour);
        }

        private GameObject CreatePrefab(string name)
        {
            var prefab = new GameObject(name, typeof(Enemy));
            prefab.transform.SetParent(m_Root.transform, false);
            return prefab;
        }

        private EnemyDefinition CreateDefinition(GameObject prefab)
        {
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_Behaviour;
            serialized.FindProperty("m_Prefab").objectReferenceValue = prefab;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        [Test]
        public void OwnPrefabIsPooledSeparately()
        {
            Enemy own = m_System.Spawn(m_Own, Vector2.zero);
            Enemy shared = m_System.Spawn(m_Shared, Vector2.zero);
            Assert.That(own.transform.Find("Marker"), Is.Not.Null);
            Assert.That(shared.transform.Find("Marker"), Is.Null);
            Assert.That(m_System.ActiveCount, Is.EqualTo(2));

            m_System.DespawnAll();
            Assert.That(m_System.PooledCount, Is.EqualTo(2));
            Assert.That(m_System.Spawn(m_Shared, Vector2.zero), Is.SameAs(shared));
            Assert.That(m_System.Spawn(m_Own, Vector2.zero), Is.SameAs(own));
        }

        [Test]
        public void SpawnSerialIsUniquePerSpawn()
        {
            Enemy enemy = m_System.Spawn(m_Shared, Vector2.zero);
            int first = enemy.SpawnSerial;
            m_System.Despawn(enemy);

            Enemy again = m_System.Spawn(m_Shared, Vector2.zero);
            Assert.That(again, Is.SameAs(enemy));
            Assert.That(again.SpawnSerial, Is.Not.EqualTo(first));
        }

        [Test]
        public void PrefabWithoutAnEnemyIsRefused()
        {
            Object.DestroyImmediate(m_OwnPrefab.GetComponent<Enemy>());
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("no Enemy component"));

            Assert.That(m_System.Spawn(m_Own, Vector2.zero), Is.Null);
            Assert.That(m_System.ActiveCount, Is.Zero);
        }
    }
}
