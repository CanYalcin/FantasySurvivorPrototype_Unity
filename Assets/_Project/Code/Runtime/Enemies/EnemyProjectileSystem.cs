using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Game.Runtime
{
    /// <summary>
    /// Owns the enemies' shots: pooling, straight movement and hits on the player (TECHNICAL_DESIGN.md, Sections 6 and
    /// 9.2). Ticked by <see cref="RunSession"/> right after the enemy tick, so a shot that kills ends the frame like
    /// contact damage does.
    /// </summary>
    /// <remarks>
    /// Each shot's path for the frame is tested against the player's circle relative to the player's own movement, so a
    /// fast shot does not pass through and a player stepping into a shot is hit; stepping aside dodges it. Shots ignore
    /// obstacles. Separate from <see cref="ProjectileSystem"/> so the player's projectile loop stays simple.
    /// </remarks>
    public sealed class EnemyProjectileSystem
    {
        private const float k_ShotRadius = 0.25f;
        private const float k_RangeEpsilon = 1e-4f;

        private readonly EnemyShot m_Prefab;
        private readonly Transform m_Container;
        private readonly ObjectPool<EnemyShot> m_Pool;
        private readonly List<EnemyShot> m_Active = new List<EnemyShot>(32);
        private int m_CreatedCount;

        public EnemyProjectileSystem(EnemyShot prefab, Transform container)
        {
            m_Prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
            m_Container = container;
            m_Pool = new ObjectPool<EnemyShot>(CreatePooled, s => s.gameObject.SetActive(true), s => s.gameObject.SetActive(false),
                OnDestroyPooled, collectionCheck: Application.isEditor, defaultCapacity: 32, maxSize: 128);
        }

        public IReadOnlyList<EnemyShot> ActiveShots => m_Active;
        public int ActiveCount => m_Active.Count;
        public int PooledCount => m_Pool.CountInactive;

        public EnemyShot Fire(Vector2 position, Vector2 velocity, float damage, float range)
        {
            EnemyShot shot = m_Pool.Get();
            shot.Launch(position, velocity, damage, range);
            m_Active.Add(shot);
            return shot;
        }

        public void DespawnAll()
        {
            for (int i = m_Active.Count - 1; i >= 0; i--)
                Release(i);
        }

        public void Tick(Vector2 playerPrevious, Vector2 playerCurrent, float playerRadius, PlayerHealth player, float deltaTime)
        {
            float reach = k_ShotRadius + playerRadius;
            for (int i = m_Active.Count - 1; i >= 0; i--)
            {
                EnemyShot shot = m_Active[i];
                float speed = shot.Velocity.magnitude;
                float travel = Mathf.Min(speed * deltaTime, shot.Range - shot.Travelled);
                Vector2 start = shot.Position;
                Vector2 end = speed > 0f ? start + shot.Velocity * (travel / speed) : start;

                // The path relative to the player, who also moved this frame.
                Vector2 from = start - playerPrevious;
                Vector2 delta = end - playerCurrent - from;
                float lengthSqr = delta.sqrMagnitude;
                float t = lengthSqr > 0f ? Mathf.Clamp01(-Vector2.Dot(from, delta) / lengthSqr) : 0f;
                if ((from + delta * t).sqrMagnitude <= reach * reach)
                {
                    player.TakeDamage(shot.Damage);
                    Release(i);
                    continue;
                }

                shot.Position = end;
                shot.Travelled += travel;
                if (shot.Travelled >= shot.Range - k_RangeEpsilon)
                    Release(i);
            }
        }

        // Swap-remove: iterating backwards, only shots already ticked move into this index.
        private void Release(int index)
        {
            EnemyShot shot = m_Active[index];
            int last = m_Active.Count - 1;
            m_Active[index] = m_Active[last];
            m_Active.RemoveAt(last);
            m_Pool.Release(shot);
        }

        private EnemyShot CreatePooled()
        {
            EnemyShot shot = Object.Instantiate(m_Prefab, m_Container);
            shot.name = "Enemy Shot " + (++m_CreatedCount);
            return shot;
        }

        private static void OnDestroyPooled(EnemyShot shot)
        {
            if (shot != null)
                Object.Destroy(shot.gameObject);
        }
    }
}
