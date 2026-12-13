using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Game.Runtime
{
    /// <summary>
    /// Owns the ground hazards that enemies start: telegraphed circle strikes and falling meteors (TECHNICAL_DESIGN.md,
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
                if (IsOwnerGone(hazard) || TickStrike(hazard, player, playerRadius, health))
                    Release(i);
            }
        }

        private static bool IsOwnerGone(EnemyHazard hazard)
        {
            Enemy owner = hazard.Owner;
            return owner is not null && (!owner.IsActive || owner.IsDead || owner.SpawnSerial != hazard.OwnerSerial);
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
