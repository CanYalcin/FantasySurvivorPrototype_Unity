using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Game.Runtime
{
    /// <summary>
    /// Owns the ground hazards that enemies start: telegraphed circle strikes, falling meteors, burning pools
    /// and lane warnings (TECHNICAL_DESIGN.md,
    /// Sections 6 and 9.4). Ticked by <see cref="RunSession"/> with the enemy shots, so a hazard that kills ends the frame
    /// like contact damage does.
    /// </summary>
    /// <remarks>
    /// Hazards lie on the ground, detached from whoever started them. One with an owner disappears without hitting when
    /// that enemy dies or despawns; the owner's spawn serial tells a reused pooled enemy apart from the owner.
    /// </remarks>
    public sealed class EnemyHazardSystem
    {
        private const float k_FlashSeconds = 0.2f;
        private const float k_PoolFadeSeconds = 1f;

        private readonly EnemyHazard m_Prefab;
        private readonly Transform m_Container;
        private readonly ObjectPool<EnemyHazard> m_Pool;
        private readonly List<EnemyHazard> m_Active = new List<EnemyHazard>(8);
        private int m_CreatedCount;

        public EnemyHazardSystem(EnemyHazard prefab, Transform container)
        {
            m_Prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
            m_Container = container;
            m_Pool = new ObjectPool<EnemyHazard>(CreatePooled, h => h.gameObject.SetActive(true), h => h.gameObject.SetActive(false),
                OnDestroyPooled, collectionCheck: Application.isEditor, defaultCapacity: 8, maxSize: 64);
        }

        public IReadOnlyList<EnemyHazard> ActiveHazards => m_Active;
        public int ActiveCount => m_Active.Count;
        public int PooledCount => m_Pool.CountInactive;

        /// <summary>Marks a circle that hits the player once, <paramref name="delay"/> seconds later, if they are still in it.</summary>
        public EnemyHazard Strike(Vector2 centre, float radius, float delay, float damage, Enemy owner = null)
        {
            return Launch(EnemyHazardKind.Strike, centre, radius, delay, damage, owner);
        }

        /// <summary>A strike whose marker is hit by a rock falling from the sky.</summary>
        public EnemyHazard Meteor(Vector2 centre, float radius, float delay, float damage, Enemy owner = null)
        {
            return Launch(EnemyHazardKind.Meteor, centre, radius, delay, damage, owner);
        }

        /// <summary>
        /// Marks a circle that burns for <paramref name="duration"/> seconds once <paramref name="delay"/> is over: every
        /// <paramref name="interval"/> while the player's centre is inside, the first time at once.
        /// </summary>
        public EnemyHazard Pool(Vector2 centre, float radius, float delay, float duration, float interval, float damage, Enemy owner = null)
        {
            EnemyHazard hazard = Launch(EnemyHazardKind.Pool, centre, radius, delay, damage, owner);
            hazard.Duration = duration;
            hazard.Interval = interval;
            hazard.NextBurn = delay;
            return hazard;
        }

        /// <summary>Shows a lane for <paramref name="seconds"/>, as wide as what will come along it. It never hits.</summary>
        public EnemyHazard Lane(Vector2 from, Vector2 direction, float length, float startWidth, float endWidth, float seconds, Enemy owner = null)
        {
            EnemyHazard hazard = Launch(EnemyHazardKind.Lane, from, startWidth * 0.5f, seconds, 0f, owner);
            hazard.ShowLane(from + direction * length, startWidth, endWidth);
            return hazard;
        }

        public int CountActive(EnemyHazardKind kind)
        {
            int count = 0;
            for (int i = 0; i < m_Active.Count; i++)
            {
                if (m_Active[i].Kind == kind)
                    count++;
            }

            return count;
        }

        public void DespawnAll()
        {
            for (int i = m_Active.Count - 1; i >= 0; i--)
                Release(i);
        }

        public void Tick(Vector2 player, float playerRadius, PlayerHealth health, float deltaTime)
        {
            for (int i = m_Active.Count - 1; i >= 0; i--)
            {
                EnemyHazard hazard = m_Active[i];
                hazard.Elapsed += deltaTime;
                if (hazard.Owner.IsGone || TickHazard(hazard, player, playerRadius, health))
                    Release(i);
            }
        }

        // Returns true when the hazard is over.
        private static bool TickHazard(EnemyHazard hazard, Vector2 player, float playerRadius, PlayerHealth health)
        {
            switch (hazard.Kind)
            {
                case EnemyHazardKind.Lane:
                    return hazard.Elapsed >= hazard.Delay;
                case EnemyHazardKind.Pool:
                    return TickPool(hazard, player, health);
                default:
                    return TickStrike(hazard, player, playerRadius, health);
            }
        }

        private static bool TickPool(EnemyHazard hazard, Vector2 player, PlayerHealth health)
        {
            if (hazard.Elapsed < hazard.Delay)
            {
                hazard.ShowCountdown(hazard.Elapsed / hazard.Delay);
                return false;
            }

            float left = hazard.Delay + hazard.Duration - hazard.Elapsed;
            hazard.ShowLava(Mathf.Clamp01(left / k_PoolFadeSeconds));
            // The centre, not the edge: walking past lava is safe.
            if (hazard.Elapsed >= hazard.NextBurn && (player - hazard.Centre).sqrMagnitude <= hazard.Radius * hazard.Radius)
            {
                // Keeps the beat while the player stays inside; starts a new one when they come back later.
                float next = hazard.NextBurn + hazard.Interval;
                hazard.NextBurn = next > hazard.Elapsed ? next : hazard.Elapsed + hazard.Interval;
                health.TakeDamage(hazard.Damage);
            }

            return left <= 0f;
        }

        private static bool TickStrike(EnemyHazard hazard, Vector2 player, float playerRadius, PlayerHealth health)
        {
            if (hazard.Elapsed < hazard.Delay)
            {
                hazard.ShowCountdown(hazard.Elapsed / hazard.Delay);
                return false;
            }

            if (!hazard.HasLanded)
            {
                hazard.HasLanded = true;
                hazard.ShowFlash();
                float reach = hazard.Radius + playerRadius;
                if ((player - hazard.Centre).sqrMagnitude <= reach * reach)
                    health.TakeDamage(hazard.Damage);
            }

            return hazard.Elapsed >= hazard.Delay + k_FlashSeconds;
        }

        private EnemyHazard Launch(EnemyHazardKind kind, Vector2 centre, float radius, float delay, float damage, Enemy owner)
        {
            EnemyHazard hazard = m_Pool.Get();
            hazard.Launch(kind, centre, radius, delay, damage, owner);
            m_Active.Add(hazard);
            return hazard;
        }

        // Swap-remove: iterating backwards, only hazards already ticked move into this index.
        private void Release(int index)
        {
            EnemyHazard hazard = m_Active[index];
            int last = m_Active.Count - 1;
            m_Active[index] = m_Active[last];
            m_Active.RemoveAt(last);
            m_Pool.Release(hazard);
        }

        private EnemyHazard CreatePooled()
        {
            EnemyHazard hazard = Object.Instantiate(m_Prefab, m_Container);
            hazard.name = "Enemy Hazard " + (++m_CreatedCount);
            return hazard;
        }

        private static void OnDestroyPooled(EnemyHazard hazard)
        {
            if (hazard != null)
                Object.Destroy(hazard.gameObject);
        }
    }
}
