using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The stage boss's attacks, each run on its own (TECHNICAL_DESIGN.md, Section 7.4; phase 4c-2 design, Section 7.2).</summary>
    public sealed class StageBossAttackTests
    {
        private const float k_Step = 0.05f;
        private const float k_PlayerRadius = 0.5f;

        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private EnemyHazardSystem m_Hazards;
        private EnemyProjectileSystem m_Shots;
        private PlayerHealth m_Player;
        private TestStillBehaviour m_Behaviour;
        private EnemyDefinition m_Definition;
        private readonly List<Object> m_Created = new List<Object>();
        private Enemy m_Boss;
        private BossAttackState m_State;
        private Vector2 m_PlayerPosition;
        private Circle? m_Arena;
        private float m_Time;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_Enemies = new EnemySystem(Prefab<Enemy>(), m_Root.transform);
            m_Hazards = new EnemyHazardSystem(Prefab<EnemyHazard>(), m_Root.transform);
            m_Shots = new EnemyProjectileSystem(Prefab<EnemyShot>(), m_Root.transform, Prefab<EnemyShot>());
            m_Player = Prefab<PlayerHealth>();
            m_Behaviour = Create<TestStillBehaviour>();
            m_Definition = Create<EnemyDefinition>(("m_MaxHealth", 100f), ("m_Behaviour", m_Behaviour), ("m_ContactDamage", 10f), ("m_ContactRange", 1.8f));
            m_Boss = m_Enemies.Spawn(m_Definition, new Vector2(5f, 0f), 1f, 2f);
            m_State = new BossAttackState(new System.Random(1));
            m_PlayerPosition = Vector2.zero;
            m_Arena = null;
            m_Time = 10f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            foreach (Object created in m_Created)
                Object.DestroyImmediate(created);
            m_Created.Clear();
        }

        private T Prefab<T>() where T : Component
        {
            var component = new GameObject(typeof(T).Name).AddComponent<T>();
            component.transform.SetParent(m_Root.transform, false);
            return component;
        }

        private T Create<T>(params (string name, object value)[] fields) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            m_Created.Add(asset);
            TestAttack.Set(asset, fields);
            return asset;
        }

        private EnemyTickContext Context() => new EnemyTickContext(m_PlayerPosition, m_Enemies.ActiveEnemies, m_Player, m_Time, null,
            default, m_Shots, m_Hazards, m_Arena);

        // Ticks the attack, the enemies, the shots and the hazards; returns whether the attack finished.
        private bool Run(BossAttack attack, float seconds)
        {
            bool finished = false;
            for (int i = Mathf.RoundToInt(seconds / k_Step); i > 0; i--)
            {
                m_Time += k_Step;
                finished = finished || attack.Tick(m_Boss, m_State, Context(), k_Step);
                m_Enemies.Tick(Context(), k_Step);
                m_Shots.Tick(m_PlayerPosition, m_PlayerPosition, k_PlayerRadius, m_Player, k_Step);
                m_Hazards.Tick(m_PlayerPosition, k_PlayerRadius, m_Player, k_Step);
            }

            return finished;
        }

        private TeleportAttack Teleport() => Create<TeleportAttack>();

        [Test]
        public void TeleportLandsWhereThePlayerStood()
        {
            TeleportAttack teleport = Teleport();
            m_PlayerPosition = new Vector2(-3f, 2f);
            teleport.Begin(m_Boss, m_State, Context());
            EnemyHazard marker = m_Hazards.ActiveHazards[0];
            Assert.That(marker.Kind, Is.EqualTo(EnemyHazardKind.Strike));
            Assert.That(marker.Centre, Is.EqualTo(new Vector2(-3f, 2f)));
            Assert.That(marker.Radius, Is.EqualTo(2.5f));
            Assert.That(marker.Damage, Is.EqualTo(30f).Within(1e-4f)); // 15 × the boss's 2

            m_PlayerPosition = new Vector2(8f, 0f);
            Assert.That(Run(teleport, 0.9f), Is.False);
            Assert.That(m_Boss.Position, Is.EqualTo(new Vector2(5f, 0f)));
            Assert.That(Run(teleport, 0.15f), Is.True);
            Assert.That(m_Boss.Position, Is.EqualTo(new Vector2(-3f, 2f)));
            Assert.That(m_Player.Current, Is.EqualTo(100f)); // they left in time
        }

        [Test]
        public void BossIsHiddenOnlyUntilItLands()
        {
            TeleportAttack teleport = Teleport();
            teleport.Begin(m_Boss, m_State, Context());
            Assert.That(m_Boss.IsHidden, Is.True);

            Run(teleport, 0.9f);
            Assert.That(m_Boss.IsHidden, Is.True);
            Run(teleport, 0.15f);
            Assert.That(m_Boss.IsHidden, Is.False);
        }

        [Test]
        public void JumpDoesNotSweepThroughProjectiles()
        {
            TeleportAttack teleport = Teleport();
            m_PlayerPosition = new Vector2(-20f, 0f);
            teleport.Begin(m_Boss, m_State, Context());

            Run(teleport, 0.95f);
            m_Time += 2f * k_Step;
            Assert.That(teleport.Tick(m_Boss, m_State, Context(), k_Step), Is.True);
            Assert.That(m_Boss.PreviousPosition, Is.EqualTo(m_Boss.Position)); // what swept hits measure against
        }

        [Test]
        public void StaysHiddenOnlyWhileAlive()
        {
            TeleportAttack teleport = Teleport();
            teleport.Begin(m_Boss, m_State, Context());
            m_Enemies.DespawnAll();

            Enemy reused = m_Enemies.Spawn(m_Definition, Vector2.zero);
            Assert.That(reused, Is.SameAs(m_Boss));
            Assert.That(reused.IsHidden, Is.False);
            Assert.That(reused.IsTargetable, Is.True);
        }

        // The shipped asset: its layout is the attack's point.
        private static StrikeAttack FourStrikes() => Shipped<StrikeAttack>("FourStrikes");

        private static T Shipped<T>(string name) where T : BossAttack =>
            UnityEditor.AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Content/Enemies/BossAttacks/{name}.asset");

        [Test]
        public void FourStrikesHugTheBossAndLeanTowardThePlayer()
        {
            m_PlayerPosition = new Vector2(5f, -8f); // straight below the boss
            FourStrikes().Begin(m_Boss, m_State, Context());

            Assert.That(m_Hazards.ActiveCount, Is.EqualTo(4));
            const float bossRadius = 1.3f;
            int towardThePlayer = 0;
            foreach (EnemyHazard strike in m_Hazards.ActiveHazards)
            {
                Vector2 offset = strike.Centre - m_Boss.Position;
                // Each touches the boss's body or nearly so.
                Assert.That(offset.magnitude - strike.Radius - bossRadius, Is.InRange(-0.05f, 0.35f));
                if (offset.y < -1f)
                    towardThePlayer++;
            }

            Assert.That(towardThePlayer, Is.EqualTo(3)); // front and both sides; the fourth covers the back
        }

        [Test]
        public void FourStrikesGrowBelowHalfHealth()
        {
            FourStrikes().Begin(m_Boss, m_State, Context());
            var normal = new List<(Vector2 offset, float radius)>();
            foreach (EnemyHazard strike in m_Hazards.ActiveHazards)
                normal.Add((strike.Centre - m_Boss.Position, strike.Radius));
            m_Hazards.DespawnAll();

            FourStrikes().Begin(m_Boss, new BossAttackState(new System.Random(1), isLowHealth: true), Context());
            Assert.That(m_Hazards.ActiveCount, Is.EqualTo(4));
            for (int i = 0; i < 4; i++)
            {
                EnemyHazard strike = m_Hazards.ActiveHazards[i];
                Assert.That(strike.Radius, Is.EqualTo(normal[i].radius * 1.3f).Within(1e-3f));
                Assert.That(Vector2.Distance(strike.Centre - m_Boss.Position, normal[i].offset * 1.3f), Is.LessThan(1e-3f));
            }
        }

        [Test]
        public void MeleeReachIsDangerousExceptBehindTheBoss([Values] bool lowHealth, [Values(0f, 35f, -60f, 180f, 123f, -123f)] float degrees)
        {
            bool hit = Mathf.Abs(degrees) != 123f; // the gaps behind the boss
            m_State = new BossAttackState(new System.Random(1), lowHealth);
            StrikeAttack strikes = FourStrikes();
            strikes.Begin(m_Boss, m_State, Context()); // aimed at the player on the left
            float angle = (180f + degrees) * Mathf.Deg2Rad;
            m_PlayerPosition = m_Boss.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 2.8f;

            Run(strikes, 1.3f);
            Assert.That(m_Player.Current, hit ? Is.LessThan(100f) : Is.EqualTo(100f));
        }

        [Test]
        public void OneWaveAtThePlayer()
        {
            var attack = Shipped<FlameWaveAttack>("FlameWave");
            attack.Begin(m_Boss, m_State, Context());
            Assert.That(m_Hazards.CountActive(EnemyHazardKind.Lane), Is.EqualTo(1));
            m_PlayerPosition = new Vector2(5f, 20f); // the direction stays locked

            Assert.That(Run(attack, 0.85f), Is.False);
            Assert.That(m_Shots.ActiveCount, Is.Zero);
            Assert.That(Run(attack, 0.1f), Is.False); // a second one follows
            Assert.That(m_Shots.ActiveCount, Is.EqualTo(1));
            EnemyShot wave = m_Shots.ActiveShots[0];
            Assert.That(wave.IsWave, Is.True);
            Assert.That(Vector2.Distance(wave.Velocity, new Vector2(-14f, 0f)), Is.LessThan(1e-3f));
            Assert.That(wave.Damage, Is.EqualTo(30f).Within(1e-4f));
        }

        [Test]
        public void TheLaneIsNeverNarrowerThanTheWave()
        {
            m_Hazards = new EnemyHazardSystem(AssetDatabase.LoadAssetAtPath<EnemyHazard>("Assets/_Project/Prefabs/EnemyHazard.prefab"), m_Root.transform);
            var attack = Shipped<FlameWaveAttack>("FlameWave");
            attack.Begin(m_Boss, m_State, Context());
            LineRenderer lane = m_Root.GetComponentsInChildren<LineRenderer>().Single(line => line.enabled);
            float start = lane.startWidth * 0.5f, end = lane.endWidth * 0.5f, length = Vector2.Distance(lane.GetPosition(0), lane.GetPosition(1));

            Run(attack, 0.95f);
            EnemyShot wave = m_Shots.ActiveShots[0];
            float travelled = 0f;
            for (int i = 0; i < 60 && m_Shots.ActiveShots.Contains(wave); i++)
            {
                travelled = Vector2.Distance(wave.Position, new Vector2(5f, 0f));
                Assert.That(Mathf.Lerp(start, end, travelled / length), Is.GreaterThanOrEqualTo(wave.HalfWidth - 1e-3f), $"at {travelled}");
                m_Shots.Tick(m_PlayerPosition, m_PlayerPosition, k_PlayerRadius, m_Player, k_Step);
            }

            Assert.That(travelled, Is.GreaterThan(15f)); // the whole way was checked
        }

        [Test]
        public void ThreatsAreDrawnOverThePlayersProjectilesAndThoseOverThePlayer()
        {
            int Order(string prefab) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{prefab}.prefab").GetComponentInChildren<SpriteRenderer>().sortingOrder;

            Assert.That(Order("Projectile"), Is.GreaterThan(0)); // the player's order in the Stage scene
            Assert.That(Order("EnemyShot"), Is.GreaterThan(Order("Projectile")));
            Assert.That(Order("FlameWave"), Is.GreaterThan(Order("Projectile")));
        }

        [Test]
        public void TheSecondWaveFollowsAfterASecondAtThePlayersNewPlace()
        {
            var attack = Create<FlameWaveAttack>();
            attack.Begin(m_Boss, m_State, Context());
            Run(attack, 0.85f);
            m_PlayerPosition = new Vector2(5f, 8f); // above the boss when the first one flies
            Run(attack, 0.1f);
            Assert.That(m_Hazards.CountActive(EnemyHazardKind.Lane), Is.EqualTo(1)); // warned for the whole second

            m_PlayerPosition = Vector2.zero;
            Assert.That(Run(attack, 0.85f), Is.False);
            Assert.That(m_Shots.ActiveCount, Is.EqualTo(1));
            Assert.That(Run(attack, 0.15f), Is.True);
            Assert.That(m_Shots.ActiveCount, Is.EqualTo(2));
            Assert.That(Vector2.Distance(m_Shots.ActiveShots[1].Velocity, new Vector2(0f, 14f)), Is.LessThan(1e-3f));
        }

        // The shrinking ring pushes the boss while it aims.
        [Test]
        public void WavesStartWhereTheirLaneWasShown()
        {
            var attack = Create<FlameWaveAttack>();
            attack.Begin(m_Boss, m_State, Context());
            m_Boss.Position = new Vector2(5f, 1.5f);

            m_Time += 1f;
            attack.Tick(m_Boss, m_State, Context(), k_Step);
            Assert.That(m_Shots.ActiveShots[0].Position, Is.EqualTo(new Vector2(5f, 0f)));

            // The second volley's lane was drawn at 1.5; the boss is pushed on before it fires.
            m_Shots.DespawnAll();
            m_Boss.Position = new Vector2(5f, 3f);
            m_Time += 1f;
            attack.Tick(m_Boss, m_State, Context(), k_Step);
            Assert.That(m_Shots.ActiveShots[0].Position, Is.EqualTo(new Vector2(5f, 1.5f)));
        }

        [Test]
        public void TheSecondSixFlyIntoTheGapsOfTheFirst()
        {
            var attack = Create<FlameWaveAttack>();
            m_State = new BossAttackState(new System.Random(1), isLowHealth: true);
            attack.Begin(m_Boss, m_State, Context());

            Run(attack, 0.95f);
            m_Shots.DespawnAll();
            Assert.That(Run(attack, 1f), Is.True);
            Assert.That(m_Shots.ActiveCount, Is.EqualTo(6));
            foreach (EnemyShot wave in m_Shots.ActiveShots)
                Assert.That(Mathf.Repeat(Vector2.SignedAngle(Vector2.left, wave.Velocity), 60f), Is.EqualTo(30f).Within(0.05f));
        }

        [Test]
        public void SixWavesBelowHalfHealth()
        {
            var attack = Create<FlameWaveAttack>();
            m_State = new BossAttackState(new System.Random(1), isLowHealth: true);
            attack.Begin(m_Boss, m_State, Context());
            Assert.That(m_Hazards.CountActive(EnemyHazardKind.Lane), Is.EqualTo(6));

            Run(attack, 0.95f);
            Assert.That(m_Shots.ActiveCount, Is.EqualTo(6));
            var angles = new List<float>();
            foreach (EnemyShot wave in m_Shots.ActiveShots)
                angles.Add(Mathf.Repeat(Vector2.SignedAngle(Vector2.left, wave.Velocity) + 0.1f, 360f));
            angles.Sort();
            for (int i = 0; i < 6; i++)
                Assert.That(angles[i], Is.EqualTo(i * 60f + 0.1f).Within(0.05f));
        }

        // Runs a check over many casts with different players, seeds and pools that are still burning.
        private void ForManyLavaCasts(System.Action<Vector2> check)
        {
            var attack = Create<LavaAttack>();
            var random = new System.Random(7);
            m_Arena = new Circle(new Vector2(10f, -5f), 20f);
            for (int cast = 0; cast < 50; cast++)
            {
                if (cast % 3 == 0)
                    m_Hazards.DespawnAll();
                float angle = (float)random.NextDouble() * 2f * Mathf.PI;
                m_PlayerPosition = m_Arena.Value.Centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ((float)random.NextDouble() * 19f);
                m_State = new BossAttackState(new System.Random(cast));
                int before = m_Hazards.ActiveCount;
                if (!attack.CanBegin(m_Boss, Context()))
                    continue;

                attack.Begin(m_Boss, m_State, Context());
                for (int i = before; i < m_Hazards.ActiveCount; i++)
                    check(m_Hazards.ActiveHazards[i].Centre);
                Assert.That(m_Hazards.ActiveCount, Is.LessThanOrEqualTo(9));
            }
        }

        [Test]
        public void PoolsNeverStartOnThePlayer()
        {
            ForManyLavaCasts(centre => Assert.That(Vector2.Distance(centre, m_PlayerPosition), Is.GreaterThanOrEqualTo(4f - 1e-3f)));
        }

        [Test]
        public void PoolsStayInsideTheArenaAndNearThePlayer()
        {
            ForManyLavaCasts(centre =>
            {
                Assert.That(Vector2.Distance(centre, m_Arena.Value.Centre), Is.LessThanOrEqualTo(17f + 1e-3f));
                Assert.That(Vector2.Distance(centre, m_PlayerPosition), Is.LessThanOrEqualTo(10f + 1e-3f));
            });
        }

        [Test]
        public void PoolsLeaveAPath()
        {
            int pools = 0;
            ForManyLavaCasts(_ =>
            {
                pools++;
                IReadOnlyList<EnemyHazard> all = m_Hazards.ActiveHazards;
                for (int i = 0; i < all.Count; i++)
                    for (int j = i + 1; j < all.Count; j++)
                        Assert.That(Vector2.Distance(all[i].Centre, all[j].Centre), Is.GreaterThanOrEqualTo(7.5f - 1e-3f));
            });
            Assert.That(pools, Is.GreaterThan(100)); // the rules do not choke the attack
        }

        [Test]
        public void NoMoreThanNinePools()
        {
            var attack = Create<LavaAttack>();
            for (int i = 0; i < 9; i++)
            {
                Assert.That(attack.CanBegin(m_Boss, Context()), Is.True);
                m_Hazards.Pool(new Vector2(100f + 10f * i, 0f), 3f, 1f, 25f, 0.5f, 4f);
            }

            Assert.That(attack.CanBegin(m_Boss, Context()), Is.False);
        }

        [Test]
        public void RefusesWhenThereIsNoRoomAroundThePlayer()
        {
            var attack = Create<LavaAttack>();
            m_Hazards.Pool(m_PlayerPosition, 12f, 1f, 25f, 0.5f, 4f); // covers every place it could choose

            Assert.That(attack.CanBegin(m_Boss, Context()), Is.False);
        }

        [Test]
        public void LavaBurnsAfterItsWarning()
        {
            var attack = Create<LavaAttack>();
            attack.Begin(m_Boss, m_State, Context());
            Assert.That(m_Hazards.CountActive(EnemyHazardKind.Pool), Is.GreaterThan(0));
            m_PlayerPosition = m_Hazards.ActiveHazards[0].Centre;

            Assert.That(Run(attack, 1.15f), Is.False);
            Assert.That(m_Player.Current, Is.EqualTo(100f));
            Assert.That(Run(attack, 0.1f), Is.True);
            Assert.That(m_Player.Current, Is.EqualTo(92f).Within(1e-4f)); // 4 × the boss's 2
        }
    }
}
