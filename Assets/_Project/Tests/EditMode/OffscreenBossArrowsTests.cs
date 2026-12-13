using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>The arrows that point at off-screen bosses (TECHNICAL_DESIGN.md, Section 7.9; phase 4c-1 design, Section 7.8).</summary>
    public sealed class OffscreenBossArrowsTests
    {
        private GameObject m_Root;
        private Camera m_Camera;
        private EnemySystem m_Enemies;
        private BossTracker m_Bosses;
        private TestStillBehaviour m_Behaviour;
        private EnemyDefinition m_Definition;
        private OffscreenBossArrows m_Arrows;
        private Image[] m_Images;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_Camera = new GameObject("Camera").AddComponent<Camera>();
            m_Camera.transform.SetParent(m_Root.transform, false);
            m_Camera.transform.position = new Vector3(0f, 0f, -10f);
            m_Camera.orthographic = true;
            m_Camera.orthographicSize = 5f;

            var prefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(prefab, m_Root.transform);
            m_Bosses = new BossTracker();
            m_Behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_Definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            SetRole(EnemyRole.MiniBoss);

            // Like an overlay canvas: one unit is one pixel and the rect covers the screen.
            var hud = new GameObject("Arrows", typeof(RectTransform));
            hud.transform.SetParent(m_Root.transform, false);
            hud.transform.position = new Vector3(m_Camera.pixelWidth * 0.5f, m_Camera.pixelHeight * 0.5f, 0f);
            ((RectTransform)hud.transform).sizeDelta = new Vector2(m_Camera.pixelWidth, m_Camera.pixelHeight);
            m_Arrows = hud.AddComponent<OffscreenBossArrows>();
            m_Images = new Image[3];
            var serialized = new SerializedObject(m_Arrows);
            SerializedProperty array = serialized.FindProperty("m_Arrows");
            array.arraySize = m_Images.Length;
            for (int i = 0; i < m_Images.Length; i++)
            {
                m_Images[i] = new GameObject("Arrow " + i, typeof(RectTransform)).AddComponent<Image>();
                m_Images[i].transform.SetParent(hud.transform, false);
                array.GetArrayElementAtIndex(i).objectReferenceValue = m_Images[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            m_Arrows.Initialize(m_Bosses, m_Camera);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Definition);
            Object.DestroyImmediate(m_Behaviour);
        }

        private void SetRole(EnemyRole role)
        {
            var serialized = new SerializedObject(m_Definition);
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_Behaviour;
            serialized.FindProperty("m_Role").enumValueIndex = (int)role;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private Enemy SpawnBoss(Vector2 position)
        {
            Enemy boss = m_Enemies.Spawn(m_Definition, position);
            m_Bosses.Track(boss);
            return boss;
        }

        private int Visible()
        {
            m_Arrows.Refresh();
            int visible = 0;
            foreach (Image image in m_Images)
                if (image.enabled)
                    visible++;
            return visible;
        }

        [Test]
        public void ArrowsShowOnlyOffscreenBosses()
        {
            Assert.That(Visible(), Is.Zero);
            SpawnBoss(new Vector2(1f, 1f));
            Assert.That(Visible(), Is.Zero);

            Enemy away = SpawnBoss(new Vector2(30f, 0f));
            Assert.That(Visible(), Is.EqualTo(1));
            Assert.That(m_Images[0].rectTransform.localPosition.x, Is.GreaterThan(0f));
            Assert.That(Mathf.DeltaAngle(m_Images[0].rectTransform.localEulerAngles.z, 0f), Is.EqualTo(0f).Within(0.5f));

            away.Position = new Vector2(0f, -30f);
            Assert.That(Visible(), Is.EqualTo(1));
            Assert.That(Mathf.DeltaAngle(m_Images[0].rectTransform.localEulerAngles.z, -90f), Is.EqualTo(0f).Within(0.5f));

            m_Bosses.OnKilled(away);
            Assert.That(Visible(), Is.Zero);
        }

        [Test]
        public void DespawnedBossNotYetPrunedIsSkipped()
        {
            // The developer Clear while paused: nothing ticks, so the tracker still lists the pooled boss.
            SpawnBoss(new Vector2(30f, 0f));
            m_Enemies.DespawnAll();

            Assert.That(Visible(), Is.Zero);
        }

        [Test]
        public void HiddenBossHasNoArrow()
        {
            Enemy boss = SpawnBoss(new Vector2(30f, 0f));
            var teleport = ScriptableObject.CreateInstance<TeleportAttack>();
            try
            {
                teleport.Begin(boss, new BossAttackState(), new EnemyTickContext(Vector2.zero, m_Enemies.ActiveEnemies, null, 0f));
                Assert.That(Visible(), Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(teleport);
            }
        }

        [Test]
        public void MoreBossesThanArrowsIsHarmless()
        {
            for (int i = 0; i < 5; i++)
                SpawnBoss(new Vector2(30f, i));

            Assert.That(Visible(), Is.EqualTo(3));
        }

        [Test]
        public void ArrowLookFollowsTheRole()
        {
            SpawnBoss(new Vector2(30f, 0f));
            Visible();
            Color miniBoss = m_Images[0].color;
            float miniBossScale = m_Images[0].rectTransform.localScale.x;

            m_Bosses.OnKilled(m_Bosses.Living[0]);
            SetRole(EnemyRole.StageBoss);
            SpawnBoss(new Vector2(30f, 0f));
            Visible();
            Assert.That(m_Images[0].color, Is.Not.EqualTo(miniBoss));
            Assert.That(m_Images[0].rectTransform.localScale.x, Is.EqualTo(miniBossScale * 1.5f).Within(1e-4f));
        }
    }
}
