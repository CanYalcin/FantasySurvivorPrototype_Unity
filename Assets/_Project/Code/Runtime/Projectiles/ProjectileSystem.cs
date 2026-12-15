using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Game.Runtime
{
    /// <summary>
    /// Owns the run's projectiles: pooling, the central tick in step 5, hits and despawning (TECHNICAL_DESIGN.md,
    /// Sections 6 and 9.2).
    /// </summary>
    /// <remarks>
    /// Each frame a projectile's path is tested against every living enemy as a swept circle, relative to the enemy's
    /// own movement that frame, so neither a fast projectile nor one crossing an oncoming enemy passes through it.
    /// Hits apply in order along the path. Projectiles ignore obstacles.
    /// </remarks>
    public sealed class ProjectileSystem
    {
        private const int k_DefaultPoolCapacity = 64;
        private const int k_MaxPoolSize = 256;
        private const float k_RangeEpsilon = 1e-4f;

        private readonly Projectile m_Prefab;
        private readonly Transform m_Container;
        private readonly System.Random m_Random;
        private readonly ObjectPool<Projectile> m_Pool;
        private readonly List<Projectile> m_Active = new List<Projectile>(k_DefaultPoolCapacity);
        private readonly List<(float t, Enemy enemy)> m_Hits = new List<(float, Enemy)>(16);
        private readonly SkillEffectSystem m_Effects;
        private int m_CreatedCount;

        /// <param name="random">Rolls burn chances.</param>
        /// <param name="effects">Takes ice pits and explosion flashes; null for none (tests).</param>
        public ProjectileSystem(Projectile prefab, Transform container, System.Random random, SkillEffectSystem effects = null)
        {
            m_Effects = effects;
            m_Prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
            m_Container = container;
            m_Random = random ?? throw new ArgumentNullException(nameof(random));
            m_Pool = new ObjectPool<Projectile>(CreatePooled, p => p.gameObject.SetActive(true), OnReturnToPool, OnDestroyPooled,
                collectionCheck: Application.isEditor, defaultCapacity: k_DefaultPoolCapacity, maxSize: k_MaxPoolSize);
        }

        /// <summary>The active projectiles. Iterate by index.</summary>
        public IReadOnlyList<Projectile> ActiveProjectiles => m_Active;

        public int ActiveCount => m_Active.Count;
        public int PooledCount => m_Pool.CountInactive;

        public Projectile Spawn(in ProjectileSpec spec)
        {
            Projectile projectile = m_Pool.Get();
            projectile.Launch(spec);
            m_Active.Add(projectile);
            return projectile;
        }

        /// <summary>Moves every projectile, applies its hits and despawns the spent ones (tick step 5).</summary>
        /// <param name="player">Where returning projectiles fly to.</param>
        public void Tick(EnemySystem enemies, float runTime, float deltaTime, Vector2 player)
        {
            // Backwards, so the swap-remove only moves projectiles that were already ticked.
            for (int i = m_Active.Count - 1; i >= 0; i--)
            {
                if (!Advance(m_Active[i], enemies, runTime, deltaTime, player))
                    continue;

                Projectile spent = m_Active[i];
                int last = m_Active.Count - 1;
                m_Active[i] = m_Active[last];
                m_Active.RemoveAt(last);
                m_Pool.Release(spent);
            }
        }

        /// <summary>Returns true when the projectile is spent.</summary>
        private bool Advance(Projectile projectile, EnemySystem enemies, float runTime, float deltaTime, Vector2 player)
        {
            if (projectile.IsReturning && !projectile.FlyHome(player, deltaTime))
                return true;

            ProjectileSpec spec = projectile.Spec;
            float speed = spec.Velocity.magnitude;
            float travel = Mathf.Min(speed * deltaTime, spec.Range - projectile.Travelled);
            Vector2 start = projectile.Position;
            Vector2 end = speed > 0f ? start + spec.Velocity * (travel / speed) : start;

            CollectHits(projectile, enemies.ActiveEnemies, start, end);
            for (int i = 0; i < m_Hits.Count; i++)
            {
                (float t, Enemy enemy) = m_Hits[i];
                enemies.ApplyDamage(enemy, spec.Damage, runTime, spec.Source);
                if (!enemy.IsDead)
                    ApplyOnHit(enemies, enemy, spec, runTime);
                projectile.HitEnemies.Add(enemy);
                Vector2 impact = start + (end - start) * t;
                if (spec.PitRadius > 0f)
                    m_Effects?.AddPit(impact, spec.PitRadius, spec.PitSeconds, spec.SlowFactor, runTime);

                if (++projectile.Hits >= spec.MaxHits)
                {
                    Explode(projectile, enemies, impact, runTime);
                    return true;
                }
            }

            projectile.Position = end;
            projectile.Travelled += travel;
            if (projectile.Travelled < spec.Range - k_RangeEpsilon)
                return false;

            if (!spec.Returns)
            {
                Explode(projectile, enemies, end, runTime);
                return true;
            }

            projectile.TurnBack();
            return false;
        }

        // Fills m_Hits with the living enemies not yet hit whose circle the path touches, sorted along the path.
        private void CollectHits(Projectile projectile, IReadOnlyList<Enemy> active, Vector2 start, Vector2 end)
        {
            m_Hits.Clear();
            float radius = projectile.Spec.Radius;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy enemy = active[i];
                if (!enemy.IsTargetable || projectile.HitEnemies.Contains(enemy))
                    continue;

                // The path relative to the enemy, which also moved this frame: from start − previous to end − current.
                Vector2 from = start - enemy.PreviousPosition;
                Vector2 delta = end - enemy.Position - from;
                float lengthSqr = delta.sqrMagnitude;
                float t = lengthSqr > 0f ? Mathf.Clamp01(-Vector2.Dot(from, delta) / lengthSqr) : 0f;
                float reach = radius + enemy.CollisionRadius;
                if ((from + delta * t).sqrMagnitude > reach * reach)
                    continue;

                // Insertion keeps the few hits of a frame ordered by t without allocating.
                int index = m_Hits.Count;
                m_Hits.Add((t, enemy));
                while (index > 0 && m_Hits[index - 1].t > t)
                {
                    m_Hits[index] = m_Hits[index - 1];
                    index--;
                }

                m_Hits[index] = (t, enemy);
            }
        }

        private void ApplyOnHit(EnemySystem enemies, Enemy enemy, in ProjectileSpec spec, float runTime)
        {
            if (spec.BurnDps > 0f && m_Random.NextDouble() < spec.BurnChance)
                enemies.ApplyBurn(enemy, spec.BurnDps, spec.BurnDuration, runTime, spec.Source);
            if (spec.SlowFactor > 0f)
                enemies.ApplySlow(enemy, spec.SlowFactor, spec.SlowDuration, runTime);
        }

        private void Explode(Projectile projectile, EnemySystem enemies, Vector2 impact, float runTime)
        {
            ProjectileSpec spec = projectile.Spec;
            if (spec.ExplosionRadius <= 0f)
                return;

            m_Effects?.Flash(impact, spec.ExplosionRadius, runTime);
            IReadOnlyList<Enemy> active = enemies.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy enemy = active[i];
                float reach = spec.ExplosionRadius + enemy.CollisionRadius;
                if (!enemy.IsTargetable || projectile.HitEnemies.Contains(enemy) || (enemy.Position - impact).sqrMagnitude > reach * reach)
                    continue;

                enemies.ApplyDamage(enemy, spec.Damage * 0.5f, runTime, spec.Source);
                if (!enemy.IsDead && spec.BurnDps > 0f && m_Random.NextDouble() < spec.BurnChance)
                    enemies.ApplyBurn(enemy, spec.BurnDps, spec.BurnDuration, runTime, spec.Source);
            }
        }

        private Projectile CreatePooled()
        {
            Projectile projectile = Object.Instantiate(m_Prefab, m_Container);
            projectile.name = "Projectile " + (++m_CreatedCount);
            return projectile;
        }

        private static void OnReturnToPool(Projectile projectile)
        {
            projectile.ResetForPool();
            projectile.gameObject.SetActive(false);
        }

        private static void OnDestroyPooled(Projectile projectile)
        {
            if (projectile != null)
                Object.Destroy(projectile.gameObject);
        }
    }
}
