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

        private readonly Enemy m_Prefab;
        private readonly Transform m_Container;
        private readonly ObjectPool<Enemy> m_Pool;
        private readonly List<Enemy> m_Active = new List<Enemy>(k_DefaultPoolCapacity);
        private readonly List<Enemy> m_PendingDespawns = new List<Enemy>(k_DefaultPoolCapacity);
        private bool m_IsTicking;
        private int m_CreatedCount;

        public EnemySystem(Enemy prefab, Transform container)
        {
            m_Prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
            m_Container = container;
            m_Pool = new ObjectPool<Enemy>(CreatePooled, OnTakeFromPool, OnReturnToPool, OnDestroyPooled,
                collectionCheck: Application.isEditor, defaultCapacity: k_DefaultPoolCapacity, maxSize: k_MaxPoolSize);
        }

        /// <summary>The registry of active enemies, for targeting and area queries. Iterate by index.</summary>
        public IReadOnlyList<Enemy> ActiveEnemies => m_Active;

        public int ActiveCount => m_Active.Count;
        public int PooledCount => m_Pool.CountInactive;

        /// <summary>
        /// Spawns an enemy of the given definition at a world position, its maximum health scaled by
        /// <paramref name="healthMultiplier"/> and its contact damage by <paramref name="damageMultiplier"/> (strength
        /// thresholds, tanks). Returns null if it cannot be spawned.
        /// </summary>
        public Enemy Spawn(EnemyDefinition definition, Vector2 position, float healthMultiplier = 1f, float damageMultiplier = 1f)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            Enemy enemy = m_Pool.Get();
            if (!enemy.Initialize(definition, position, healthMultiplier, damageMultiplier))
            {
                m_Pool.Release(enemy);
                return null;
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
        /// taken; an inactive, despawning or dead enemy takes none.
        /// </summary>
        public float ApplyDamage(Enemy enemy, float damage, float runTime)
        {
            if (enemy == null || !enemy.IsActive || enemy.IsDespawnPending || enemy.IsDead)
                return 0f;

            return enemy.TakeDamage(damage, runTime);
        }

        /// <summary>Burns an enemy (TECHNICAL_DESIGN.md, Section 7.6); re-burning refreshes it without stacking.</summary>
        public void ApplyBurn(Enemy enemy, float damagePerSecond, float duration, float runTime)
        {
            if (CanTakeStatus(enemy))
                enemy.ApplyBurn(damagePerSecond, duration, runTime);
        }

        /// <summary>Slows an enemy by <paramref name="factor"/> of its speed; the strongest active slow applies.</summary>
        public void ApplySlow(Enemy enemy, float factor, float duration, float runTime)
        {
            if (CanTakeStatus(enemy))
                enemy.ApplySlow(factor, duration, runTime);
        }

        /// <summary>Stuns an enemy: it neither moves nor deals contact damage.</summary>
        public void ApplyStun(Enemy enemy, float duration, float runTime)
        {
            if (CanTakeStatus(enemy))
                enemy.ApplyStun(duration, runTime);
        }

        private static bool CanTakeStatus(Enemy enemy) => enemy != null && enemy.IsActive && !enemy.IsDespawnPending && !enemy.IsDead;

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

            m_Pool.Release(enemy);
        }

        private Enemy CreatePooled()
        {
            Enemy enemy = Object.Instantiate(m_Prefab, m_Container);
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
