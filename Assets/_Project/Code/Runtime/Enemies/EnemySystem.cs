using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Game.Runtime
{
    /// <summary>
    /// Owns all enemies of a run: pooling, spawning, the active registry, the centralized per-frame tick and
    /// despawning (TECHNICAL_DESIGN.md, Section 7.4).
    /// </summary>
    /// <remarks>
    /// Despawns requested while the registry is being iterated are deferred until the iteration ends and then
    /// applied with swap-remove, so registry order is not stable across despawns. Enemies may overlap; there is no
    /// physical enemy-to-enemy collision. Only Chasers separate, subtly and softly, in their own behaviour.
    /// </remarks>
    public sealed class EnemySystem
    {
        private const int k_DefaultPoolCapacity = 64;
        private const int k_MaxPoolSize = 512;

        private readonly Transform m_Container;
        private readonly ObjectPool<Enemy> m_SharedPool;

        // One pool per own prefab, created on first use. Targeting and ticking only see the single registry below.
        private readonly Dictionary<GameObject, ObjectPool<Enemy>> m_OwnPools = new Dictionary<GameObject, ObjectPool<Enemy>>();
        private readonly List<Enemy> m_Active = new List<Enemy>(k_DefaultPoolCapacity);
        private readonly List<Enemy> m_PendingDespawns = new List<Enemy>(k_DefaultPoolCapacity);
        private bool m_IsTicking;
        private int m_CreatedCount;
        private int m_SpawnCount;
        private readonly EliteSettings m_Elites;
        private readonly EliteMarkerPool m_EliteMarkers;

        /// <param name="elites">What makes an elite; null when none is spawned (tests).</param>
        /// <param name="eliteMarkers">The rings elites wear; null to show none.</param>
        public EnemySystem(Enemy prefab, Transform container, EliteSettings elites = null, EliteMarkerPool eliteMarkers = null)
        {
            m_Elites = elites;
            m_EliteMarkers = eliteMarkers;
            if (prefab == null)
                throw new ArgumentNullException(nameof(prefab));

            m_Container = container;
            m_SharedPool = CreatePool(prefab);
        }

        /// <summary>The registry of active enemies, for targeting and area queries. Iterate by index.</summary>
        public IReadOnlyList<Enemy> ActiveEnemies => m_Active;

        public int ActiveCount => m_Active.Count;

        /// <summary>Living elites; they are part of <see cref="ActiveCount"/>.</summary>
        public int EliteCount { get; private set; }

        /// <summary>Inactive instances in every pool.</summary>
        public int PooledCount
        {
            get
            {
                int count = m_SharedPool.CountInactive;
                foreach (ObjectPool<Enemy> pool in m_OwnPools.Values)
                    count += pool.CountInactive;
                return count;
            }
        }

        /// <summary>The damage multiplier for bosses and elites spawned from now on (permanent upgrade).</summary>
        public float StrongEnemyDamageMultiplier { get; set; } = 1f;

        /// <summary>
        /// Spawns an enemy of the given definition at a world position, its maximum health scaled by
        /// <paramref name="healthMultiplier"/> and its contact damage by <paramref name="damageMultiplier"/> (strength
        /// thresholds, tanks). An <paramref name="elite"/> gets the elite settings on top. Returns null if it cannot be spawned.
        /// </summary>
        public Enemy Spawn(EnemyDefinition definition, Vector2 position, float healthMultiplier = 1f, float damageMultiplier = 1f,
            bool elite = false)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            ObjectPool<Enemy> pool = GetPool(definition);
            if (pool == null)
                return null;

            Enemy enemy = pool.Get();
            enemy.Pool = pool;
            if (!enemy.Initialize(definition, position, healthMultiplier, damageMultiplier, elite ? m_Elites : null))
            {
                pool.Release(enemy);
                return null;
            }

            enemy.DamageTakenMultiplier = definition.Role != EnemyRole.Ordinary || enemy.IsElite ? StrongEnemyDamageMultiplier : 1f;
            enemy.AwaitsView = false;
            enemy.SpawnSerial = ++m_SpawnCount;
            if (enemy.IsElite)
            {
                EliteCount++;
                enemy.EliteMarker = m_EliteMarkers?.Attach(enemy);
            }

            // Enemies spawned during a tick are appended and first ticked on the next frame.
            enemy.RegistryIndex = m_Active.Count;
            m_Active.Add(enemy);
            return enemy;
        }

        /// <summary>Removes an enemy from the run and returns it to the pool. Deferred while the registry is ticking.</summary>
        public void Despawn(Enemy enemy)
        {
            if (enemy == null || !enemy.IsActive || enemy.IsDespawnPending)
                return;

            if (m_IsTicking)
            {
                enemy.IsDespawnPending = true;
                m_PendingDespawns.Add(enemy);
                return;
            }

            RemoveAndRelease(enemy);
        }

        /// <summary>
        /// The single path for damaging an enemy: applies the damage and starts its hit flash. Returns the damage
        /// taken; an inactive, despawning, dead or hidden enemy takes none.
        /// </summary>
        /// <param name="source">The skill the damage is written to; null for none.</param>
        public float ApplyDamage(Enemy enemy, float damage, float runTime, SkillRecord source = null)
        {
            if (!CanBeHit(enemy))
                return 0f;

            float taken = enemy.TakeDamage(damage, runTime);
            source?.Add(taken);
            return taken;
        }

        /// <summary>Burns an enemy (TECHNICAL_DESIGN.md, Section 7.6); re-burning refreshes it without stacking.</summary>
        public void ApplyBurn(Enemy enemy, float damagePerSecond, float duration, float runTime, SkillRecord source = null)
        {
            if (CanBeHit(enemy))
                enemy.ApplyBurn(damagePerSecond, duration, runTime, source);
        }

        /// <summary>
        /// Slows an enemy by <paramref name="factor"/> of its speed, scaled by its slow resistance; the strongest active
        /// slow applies.
        /// </summary>
        public void ApplySlow(Enemy enemy, float factor, float duration, float runTime)
        {
            if (CanBeHit(enemy) && enemy.Definition.SlowResistance > 0f)
                enemy.ApplySlow(factor * enemy.Definition.SlowResistance, duration, runTime);
        }

        /// <summary>
        /// Stuns an enemy, its duration scaled by its stun resistance (0 = immune, such as bosses): it neither moves nor
        /// deals contact damage.
        /// </summary>
        public void ApplyStun(Enemy enemy, float duration, float runTime)
        {
            if (CanBeHit(enemy) && enemy.StunResistance > 0f)
                enemy.ApplyStun(duration * enemy.StunResistance, runTime);
        }

        private static bool CanBeHit(Enemy enemy) => enemy != null && enemy.IsTargetable && !enemy.IsDespawnPending;

        /// <summary>
        /// Removes every dead enemy (tick step 7, TECHNICAL_DESIGN.md Section 6). Deaths are resolved here rather than
        /// at the killing hit, so no system changes the registry while another iterates it.
        /// </summary>
        /// <param name="onKilled">Called for each dead enemy just before its removal, for drops and events.</param>
        public void RemoveDead(Action<Enemy> onKilled = null)
        {
            // Backwards, so the swap-remove only moves enemies that were already checked.
            for (int i = m_Active.Count - 1; i >= 0; i--)
            {
                Enemy enemy = m_Active[i];
                if (!enemy.IsDead)
                    continue;

                onKilled?.Invoke(enemy);
                Despawn(enemy);
            }
        }

        public void DespawnAll()
        {
            for (int i = m_Active.Count - 1; i >= 0; i--)
                Despawn(m_Active[i]);
        }

        /// <summary>Ticks every active enemy in registry order, then applies despawns requested during the tick.</summary>
        public void Tick(in EnemyTickContext context, float deltaTime)
        {
            m_IsTicking = true;
            int count = m_Active.Count;
            for (int i = 0; i < count; i++)
            {
                Enemy enemy = m_Active[i];
                if (!enemy.IsDespawnPending)
                    enemy.Tick(context, deltaTime);
            }

            m_IsTicking = false;

            for (int i = 0; i < m_PendingDespawns.Count; i++)
                RemoveAndRelease(m_PendingDespawns[i]);

            m_PendingDespawns.Clear();
        }

        private void RemoveAndRelease(Enemy enemy)
        {
            int index = enemy.RegistryIndex;
            int lastIndex = m_Active.Count - 1;
            Enemy last = m_Active[lastIndex];
            m_Active[index] = last;
            last.RegistryIndex = index;
            m_Active.RemoveAt(lastIndex);

            if (enemy.IsElite)
            {
                EliteCount--;
                if (enemy.EliteMarker != null)
                    m_EliteMarkers.Return(enemy.EliteMarker);
                enemy.EliteMarker = null;
            }

            enemy.Pool.Release(enemy);
        }

        private ObjectPool<Enemy> GetPool(EnemyDefinition definition)
        {
            GameObject prefab = definition.Prefab;
            if (prefab == null)
                return m_SharedPool;

            if (m_OwnPools.TryGetValue(prefab, out ObjectPool<Enemy> pool))
                return pool;

            if (!prefab.TryGetComponent(out Enemy enemyPrefab))
            {
                Debug.LogError($"[EnemySystem] The prefab of definition '{definition.name}' has no Enemy component on its root.", definition);
                return null;
            }

            pool = CreatePool(enemyPrefab);
            m_OwnPools.Add(prefab, pool);
            return pool;
        }

        private ObjectPool<Enemy> CreatePool(Enemy prefab)
        {
            return new ObjectPool<Enemy>(() => CreatePooled(prefab), OnTakeFromPool, OnReturnToPool, OnDestroyPooled,
                collectionCheck: Application.isEditor, defaultCapacity: k_DefaultPoolCapacity, maxSize: k_MaxPoolSize);
        }

        private Enemy CreatePooled(Enemy prefab)
        {
            Enemy enemy = Object.Instantiate(prefab, m_Container);
            enemy.name = "Enemy " + (++m_CreatedCount);
            return enemy;
        }

        private static void OnTakeFromPool(Enemy enemy)
        {
            enemy.gameObject.SetActive(true);
        }

        private static void OnReturnToPool(Enemy enemy)
        {
            enemy.ResetForPool();
            enemy.gameObject.SetActive(false);
        }

        private static void OnDestroyPooled(Enemy enemy)
        {
            if (enemy != null)
                Object.Destroy(enemy.gameObject);
        }
    }
}
