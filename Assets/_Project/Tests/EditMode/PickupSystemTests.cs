using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>XP pickups: tiers, magnet, collection, pooling and bounded merging (TECHNICAL_DESIGN.md, Section 7.8).</summary>
    public sealed class PickupSystemTests
    {
        private const float k_Frame = 1f / 60f;
        private static readonly Rect s_View = new Rect(-5f, -3f, 10f, 6f);

        private GameObject m_Root;
        private Pickup m_Prefab;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var prefab = new GameObject("Pickup Prefab");
            prefab.transform.SetParent(m_Root.transform, false);
            prefab.AddComponent<SpriteRenderer>();
            m_Prefab = prefab.AddComponent<Pickup>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
        }

        private PickupSystem CreateSystem(int softCap = -1)
        {
            PickupSettings settings = PickupSettings.Default;
            if (softCap >= 0)
                settings.SoftCap = softCap;
            return new PickupSystem(m_Prefab, m_Root.transform, settings);
        }

        private static int Tick(PickupSystem system, Vector2 player, Rect view)
        {
            return system.Tick(new PickupTickContext(player, view), k_Frame);
        }

        private static int Tick(PickupSystem system, Vector2 player) => Tick(system, player, s_View);

        private static int TotalValue(PickupSystem system)
        {
            int total = 0;
            for (int i = 0; i < system.ActivePickups.Count; i++)
                total += system.ActivePickups[i].Value;
            return total;
        }

        [Test]
        public void TierThresholds()
        {
            Assert.That(PickupTiers.TierFor(1), Is.EqualTo(0));
            Assert.That(PickupTiers.TierFor(4), Is.EqualTo(0));
            Assert.That(PickupTiers.TierFor(5), Is.EqualTo(1));
            Assert.That(PickupTiers.TierFor(19), Is.EqualTo(1));
            Assert.That(PickupTiers.TierFor(20), Is.EqualTo(2));
        }

        [Test]
        public void PullingAllXpBringsItWithinTwoSecondsToAMovingPlayer()
        {
            PickupSystem system = CreateSystem();
            system.Spawn(1, new Vector2(6f, 0f));
            system.Spawn(20, new Vector2(-140f, 90f));
            Pickup health = system.SpawnHealth(new Vector2(0f, 20f));

            system.PullAllXp(Vector2.zero);
            Pickup late = system.Spawn(5, new Vector2(0f, -30f)); // dropped afterwards
            Assert.That(system.IsPullingAll, Is.True);

            Vector2 player = Vector2.zero;
            int collected = 0;
            for (int i = 0; i < 122; i++)
            {
                player += new Vector2(5f * k_Frame, 0f);
                collected += Tick(system, player);
            }

            Assert.That(collected, Is.EqualTo(21));
            Assert.That(system.IsPullingAll, Is.False);
            Assert.That(system.ActiveCount, Is.EqualTo(2));
            Assert.That(health.Position, Is.EqualTo(new Vector2(0f, 20f)));
            Assert.That(late.Position, Is.EqualTo(new Vector2(0f, -30f)));
        }

        [Test]
        public void ZeroValueSpawnsNothing()
        {
            PickupSystem system = CreateSystem();

            Assert.That(system.Spawn(0, Vector2.zero), Is.Null);
            Assert.That(system.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void PickupInsideRadiusIsPulled()
        {
            PickupSystem system = CreateSystem();
            Pickup near = system.Spawn(1, new Vector2(1f, 0f));
            Pickup far = system.Spawn(1, new Vector2(3f, 0f));

            Tick(system, Vector2.zero);

            Assert.That(near.IsPulled, Is.True);
            Assert.That(near.Position.x, Is.LessThan(1f));
            Assert.That(far.IsPulled, Is.False);
            Assert.That(far.Position, Is.EqualTo(new Vector2(3f, 0f)));
        }

        [Test]
        public void PulledPickupKeepsComingAfterThePlayerLeaves()
        {
            PickupSystem system = CreateSystem();
            system.Spawn(1, new Vector2(1f, 0f));
            Tick(system, Vector2.zero);

            int collected = 0;
            var player = new Vector2(-4f, 0f);
            for (int frame = 0; frame < 120 && collected == 0; frame++)
                collected += Tick(system, player, new Rect(-9f, -3f, 10f, 6f));

            Assert.That(collected, Is.EqualTo(1));
        }

        [Test]
        public void PulledPickupCatchesAFleeingPlayer()
        {
            PickupSystem system = CreateSystem();
            system.Spawn(1, new Vector2(1.4f, 0f));

            int collected = 0;
            var player = Vector2.zero;
            for (int frame = 0; frame < 180 && collected == 0; frame++)
            {
                collected += Tick(system, player, new Rect(player.x - 5f, -3f, 10f, 6f));
                player.x -= 5f * k_Frame;
            }

            Assert.That(collected, Is.EqualTo(1));
        }

        [Test]
        public void CollectionReturnsItsXpAndDespawns()
        {
            PickupSystem system = CreateSystem();
            system.Spawn(3, new Vector2(0.2f, 0f));

            Assert.That(Tick(system, Vector2.zero), Is.EqualTo(3));
            Assert.That(system.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void ReusedPickupIsNotPulledAndHasItsNewValue()
        {
            PickupSystem system = CreateSystem();
            Pickup first = system.Spawn(1, new Vector2(1f, 0f));
            for (int i = 0; i < 100 && system.ActiveCount > 0; i++)
                Tick(system, Vector2.zero); // pulled and collected
            Assert.That(system.ActiveCount, Is.Zero);

            Pickup reused = system.Spawn(7, new Vector2(3f, 0f));

            Assert.That(reused, Is.SameAs(first));
            Assert.That(reused.IsPulled, Is.False);
            Assert.That(reused.Value, Is.EqualTo(7));
        }

        [Test]
        public void NothingMergesAtOrBelowTheCap()
        {
            PickupSystem system = CreateSystem(softCap: 2);
            system.Spawn(1, new Vector2(20f, 0f));
            system.Spawn(1, new Vector2(21f, 0f));

            for (int i = 0; i < 10; i++)
                Tick(system, Vector2.zero);

            Assert.That(system.ActiveCount, Is.EqualTo(2));
        }

        [Test]
        public void MergingPreservesTotalXp()
        {
            PickupSystem system = CreateSystem(softCap: 2);
            for (int i = 0; i < 3; i++)
            {
                system.Spawn(1, new Vector2(20f, i * 5f));
                system.Spawn(1, new Vector2(21f, i * 5f));
            }

            for (int i = 0; i < 10; i++)
                Tick(system, Vector2.zero);

            Assert.That(system.ActiveCount, Is.LessThan(6));
            Assert.That(TotalValue(system), Is.EqualTo(6));
        }

        [Test]
        public void PulledPickupsDoNotMergeOverTheCap()
        {
            PickupSystem system = CreateSystem(softCap: 0);
            system.Spawn(1, new Vector2(1f, 0f));
            system.Spawn(1, new Vector2(1.2f, 0f));
            Tick(system, Vector2.zero); // both pulled

            // The player is now far away: the pair is off screen and beyond the merge distance, but still pulled.
            Tick(system, new Vector2(-30f, 0f), new Rect(-35f, -3f, 10f, 6f));

            Assert.That(system.ActiveCount, Is.EqualTo(2));
            Assert.That(system.ActivePickups[0].IsPulled && system.ActivePickups[1].IsPulled, Is.True);
        }

        [Test]
        public void OnScreenAndNearPickupsDoNotMergeOverTheCap()
        {
            PickupSystem system = CreateSystem(softCap: 0);
            system.Spawn(1, new Vector2(3f, 2f)); // on screen
            system.Spawn(1, new Vector2(3.5f, 2f));
            system.Spawn(1, new Vector2(7f, 0f)); // off screen but within the merge distance
            system.Spawn(1, new Vector2(7.5f, 0f));

            for (int i = 0; i < 10; i++)
                Tick(system, Vector2.zero);

            Assert.That(system.ActiveCount, Is.EqualTo(4));
        }

        [Test]
        public void PartlyVisiblePickupsDoNotMerge()
        {
            // Centres just outside the view's left edge (x = 15), far from the player: the sprites still show.
            PickupSystem system = CreateSystem(softCap: 0);
            system.Spawn(1, new Vector2(14.9f, 0f));
            system.Spawn(1, new Vector2(14.6f, 0f));

            for (int i = 0; i < 10; i++)
                Tick(system, Vector2.zero, new Rect(15f, -3f, 10f, 6f));

            Assert.That(system.ActiveCount, Is.EqualTo(2));
        }

        [Test]
        public void AtMostFourMergesPerFrame()
        {
            PickupSystem system = CreateSystem(softCap: 0);
            for (int i = 0; i < 20; i++)
            {
                system.Spawn(1, new Vector2(20f, i * 5f));
                system.Spawn(1, new Vector2(21f, i * 5f));
            }

            Tick(system, Vector2.zero);

            Assert.That(system.ActiveCount, Is.LessThan(40));
            Assert.That(system.ActiveCount, Is.GreaterThanOrEqualTo(36));
        }

        [Test]
        public void NoCandidatePairDeletesNothing()
        {
            PickupSystem system = CreateSystem(softCap: 0);
            for (int i = 0; i < 5; i++)
                system.Spawn(1, new Vector2(20f + i * 5f, 0f));

            for (int i = 0; i < 10; i++)
                Tick(system, Vector2.zero);

            Assert.That(system.ActiveCount, Is.EqualTo(5));
            Assert.That(TotalValue(system), Is.EqualTo(5));
        }

        [Test]
        public void TotalXpDroppedCountsSpawnedValues()
        {
            PickupSystem system = CreateSystem();
            system.Spawn(2, new Vector2(20f, 0f));
            system.Spawn(3, new Vector2(30f, 0f));

            Assert.That(system.TotalXpDropped, Is.EqualTo(5));
        }
    
        [Test]
        public void HealthPickupsNeverMergeAndGiveNoXp()
        {
            PickupSystem system = CreateSystem(softCap: 0);
            system.SpawnHealth(new Vector2(40f, 0f));
            system.SpawnHealth(new Vector2(40.2f, 0f));
            for (int i = 0; i < 10; i++)
                Tick(system, Vector2.zero);
            Assert.That(system.ActiveCount, Is.EqualTo(2));

            system.SpawnHealth(Vector2.zero);
            int xp = system.Tick(new PickupTickContext(Vector2.zero, s_View), k_Frame, out int healthCollected);
            Assert.That(xp, Is.Zero);
            Assert.That(healthCollected, Is.EqualTo(1));
            Assert.That(system.TotalXpDropped, Is.Zero);
        }
    
        [Test]
        public void HealthPickupLooksDifferentFromEveryXpTier()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<Pickup>("Assets/_Project/Prefabs/Pickup.prefab");
            var serialized = new UnityEditor.SerializedObject(prefab);
            Color health = serialized.FindProperty("m_HealthColor").colorValue;
            float healthScale = serialized.FindProperty("m_HealthScale").floatValue;
            SerializedPropertyList(serialized, "m_TierColors", out Color[] colors);
            UnityEditor.SerializedProperty scales = serialized.FindProperty("m_TierScales");

            for (int i = 0; i < scales.arraySize; i++)
                Assert.That(healthScale, Is.GreaterThan(scales.GetArrayElementAtIndex(i).floatValue), "larger than every XP tier");
            foreach (Color tier in colors)
                Assert.That(new Vector3(health.r - tier.r, health.g - tier.g, health.b - tier.b).magnitude, Is.GreaterThan(0.4f), "a clearly different colour");
        }

        private static void SerializedPropertyList(UnityEditor.SerializedObject serialized, string name, out Color[] colors)
        {
            UnityEditor.SerializedProperty array = serialized.FindProperty(name);
            colors = new Color[array.arraySize];
            for (int i = 0; i < colors.Length; i++)
                colors[i] = array.GetArrayElementAtIndex(i).colorValue;
        }
    }
}
