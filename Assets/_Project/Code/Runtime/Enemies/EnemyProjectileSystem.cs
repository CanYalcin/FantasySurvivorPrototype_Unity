using System;
using System.Collections.Generic;
using Game.Core;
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

        private readonly Transform m_Container;
        private readonly ObjectPool<EnemyShot> m_Pool;
        private readonly ObjectPool<EnemyShot> m_WavePool;
        private readonly List<EnemyShot> m_Active = new List<EnemyShot>(32);
        private int m_CreatedCount;

        /// <param name="wavePrefab">The look of a wave; null when no enemy sends any (tests).</param>
        public EnemyProjectileSystem(EnemyShot prefab, Transform container, EnemyShot wavePrefab = null)
        {
            if (prefab == null)
                throw new ArgumentNullException(nameof(prefab));

            m_Container = container;
            m_Pool = CreatePool(prefab, 32, 128);
            m_WavePool = wavePrefab != null ? CreatePool(wavePrefab, 6, 32) : null;
        }

        public IReadOnlyList<EnemyShot> ActiveShots => m_Active;
        public int ActiveCount => m_Active.Count;
        public int PooledCount => m_Pool.CountInactive + (m_WavePool?.CountInactive ?? 0);

        public EnemyShot Fire(Vector2 position, Vector2 velocity, float damage, float range)
        {
            EnemyShot shot = m_Pool.Get();
            shot.Launch(position, velocity, damage, range);
            m_Active.Add(shot);
            return shot;
        }

        /// <summary>
        /// Sends out a front that flies along <paramref name="velocity"/> and widens by <paramref name="growthPerUnit"/> per
        /// unit travelled. It hits the player once, anywhere along its width, and vanishes with its owner.
        /// </summary>
        public EnemyShot FireWave(Vector2 position, Vector2 velocity, float damage, float range, float halfWidth, float growthPerUnit,
            float maxHalfWidth, Enemy owner = null)
        {
            EnemyShot wave = m_WavePool.Get();
            wave.Launch(position, velocity, damage, range);
            wave.MakeWave(halfWidth, growthPerUnit, maxHalfWidth, owner);
            m_Active.Add(wave);
            return wave;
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
                if (shot.Owner.IsGone)
                {
                    Release(i);
                    continue;
                }

                float speed = shot.Velocity.magnitude;
                float travel = Mathf.Min(speed * deltaTime, shot.Range - shot.Travelled);
                Vector2 start = shot.Position;
                Vector2 end = speed > 0f ? start + shot.Velocity * (travel / speed) : start;

                if (shot.IsWave)
                {
                    TickWave(shot, start, end, travel, playerPrevious, playerCurrent, playerRadius, player);
                    if (shot.Travelled >= shot.Range - k_RangeEpsilon)
                        Release(i);
                    continue;
                }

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

        private static void TickWave(EnemyShot wave, Vector2 start, Vector2 end, float travel, Vector2 playerPrevious, Vector2 playerCurrent,
            float playerRadius, PlayerHealth player)
        {
            float halfWidth = wave.WaveHalfWidthAt(wave.Travelled + travel);
            if (!wave.HasHit)
            {
                // The area the front swept, relative to the player, who stands at the origin of that frame.
                Vector2 across = new Vector2(-wave.Velocity.y, wave.Velocity.x).normalized;
                Vector2 from = start - playerPrevious;
                Vector2 to = end - playerCurrent;
                if (CollisionRules.CircleTouchesSweep(Vector2.zero, playerRadius, from - across * wave.HalfWidth, from + across * wave.HalfWidth,
                    to + across * halfWidth, to - across * halfWidth))
                {
                    wave.HasHit = true;
                    player.TakeDamage(wave.Damage);
                }
            }

            wave.Position = end;
            wave.Travelled += travel;
            wave.SetWaveWidth(halfWidth);
        }

        // Swap-remove: iterating backwards, only shots already ticked move into this index.
        private void Release(int index)
        {
            EnemyShot shot = m_Active[index];
            int last = m_Active.Count - 1;
            m_Active[index] = m_Active[last];
            m_Active.RemoveAt(last);
            (shot.IsWave ? m_WavePool : m_Pool).Release(shot);
        }

        private ObjectPool<EnemyShot> CreatePool(EnemyShot prefab, int capacity, int maxSize)
        {
            return new ObjectPool<EnemyShot>(() => CreatePooled(prefab), s => s.gameObject.SetActive(true), s => s.gameObject.SetActive(false),
                OnDestroyPooled, collectionCheck: Application.isEditor, defaultCapacity: capacity, maxSize: maxSize);
        }

        private EnemyShot CreatePooled(EnemyShot prefab)
        {
            EnemyShot shot = Object.Instantiate(prefab, m_Container);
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
