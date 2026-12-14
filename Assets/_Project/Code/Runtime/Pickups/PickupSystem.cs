using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Game.Runtime
{
    /// <summary>
    /// Owns a run's XP pickups: pooling, spawning, the registry, and the central tick in step 6 with magnet, collection
    /// and bounded merging (TECHNICAL_DESIGN.md, Sections 6 and 7.8).
    /// </summary>
    /// <remarks>
    /// XP is never deleted: pickups are removed only when collected or merged into another pickup. While the active
    /// count exceeds the soft cap, a fixed budget of pickups is examined per frame and at most a fixed number merge,
    /// so merging never causes a spike. The tick removes collected pickups with swap-remove while iterating
    /// backwards, so no deferred despawn is needed.
    /// </remarks>
    public sealed class PickupSystem
    {
        private const int k_DefaultPoolCapacity = 128;
        private const int k_MaxPoolSize = 1024;
        private const float k_PullAllSeconds = 2f;

        // The on-screen test uses pickup centres; this margin covers the largest pickup sprite, so a pickup that is
        // partly visible at the screen edge never merges away in view.
        private const float k_OnScreenMargin = 0.5f;

        private readonly Pickup m_Prefab;
        private readonly Transform m_Container;
        private readonly PickupSettings m_Settings;
        private readonly ObjectPool<Pickup> m_Pool;
        private readonly List<Pickup> m_Active = new List<Pickup>(k_DefaultPoolCapacity);
        private float m_PickupRadius;
        private int m_MergeCursor;
        private int m_CreatedCount;

        public PickupSystem(Pickup prefab, Transform container, PickupSettings settings)
        {
            m_Prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
            m_Container = container;
            m_Settings = settings;
            m_PickupRadius = settings.PickupRadius;
            m_Pool = new ObjectPool<Pickup>(CreatePooled, OnTakeFromPool, OnReturnToPool, OnDestroyPooled,
                collectionCheck: Application.isEditor, defaultCapacity: k_DefaultPoolCapacity, maxSize: k_MaxPoolSize);
        }

        /// <summary>The registry of active pickups. Iterate by index.</summary>
        public IReadOnlyList<Pickup> ActivePickups => m_Active;

        public int ActiveCount => m_Active.Count;

        /// <summary>The current pickup radius; starts at the settings value and follows the player's stats.</summary>
        public float PickupRadius => m_PickupRadius;

        public void SetPickupRadius(float radius) => m_PickupRadius = radius;

        /// <summary>Total XP put into pickups this run; merging does not change it.</summary>
        public int TotalXpDropped { get; private set; }

        /// <summary>Spawns a pickup worth <paramref name="value"/> XP. Returns null for a non-positive value.</summary>
        public Pickup Spawn(int value, Vector2 position)
        {
            if (value <= 0)
                return null;

            Pickup pickup = m_Pool.Get();
            pickup.Initialize(value, position);
            pickup.RegistryIndex = m_Active.Count;
            m_Active.Add(pickup);
            TotalXpDropped += value;
            return pickup;
        }

        /// <summary>Spawns a health pickup (TECHNICAL_DESIGN.md, Section 7.8).</summary>
        public Pickup SpawnHealth(Vector2 position)
        {
            Pickup pickup = m_Pool.Get();
            pickup.InitializeHealth(position);
            pickup.RegistryIndex = m_Active.Count;
            m_Active.Add(pickup);
            return pickup;
        }

        /// <summary>XP pickups of <see cref="PullAllXp"/> are still on their way.</summary>
        public bool IsPullingAll { get; private set; }

        /// <summary>Sends every XP pickup on the ground to the player, wherever it is; it arrives within two seconds. Later drops stay.</summary>
        public void PullAllXp(Vector2 player)
        {
            for (int i = 0; i < m_Active.Count; i++)
            {
                Pickup pickup = m_Active[i];
                if (pickup.Kind != PickupKind.Xp)
                    continue;

                pickup.IsPulled = true;
                pickup.ArrivesIn = Mathf.Clamp((pickup.Position - player).magnitude / m_Settings.MaxSpeed, 0.1f, k_PullAllSeconds);
                IsPullingAll = true;
            }
        }

        public void DespawnAll()
        {
            for (int i = m_Active.Count - 1; i >= 0; i--)
                RemoveAndRelease(m_Active[i]);
        }

        /// <summary>Moves pulled pickups, collects those that reach the player, then merges. Returns the XP collected.</summary>
        public int Tick(in PickupTickContext context, float deltaTime) => Tick(context, deltaTime, out _);

        /// <summary>As <see cref="Tick(in PickupTickContext, float)"/>, also counting the health pickups collected.</summary>
        public int Tick(in PickupTickContext context, float deltaTime, out int healthCollected)
        {
            healthCollected = 0;
            Vector2 player = context.PlayerPosition;
            float pickupRadiusSqr = m_PickupRadius * m_PickupRadius;
            float collectRadiusSqr = m_Settings.CollectRadius * m_Settings.CollectRadius;
            int collected = 0;
            bool pullingAll = false;

            // Backwards, so the swap-remove only moves pickups that were already ticked.
            for (int i = m_Active.Count - 1; i >= 0; i--)
            {
                Pickup pickup = m_Active[i];
                Vector2 offset = player - pickup.Position;
                float sqrDistance = offset.sqrMagnitude;

                if (!pickup.IsPulled && sqrDistance <= pickupRadiusSqr)
                {
                    pickup.IsPulled = true;
                    pickup.Speed = m_Settings.StartSpeed;
                }

                if (pickup.ArrivesIn > 0f)
                {
                    // The remaining way in the remaining time, so it also reaches a player who runs away.
                    pickup.Position += offset * Mathf.Min(1f, deltaTime / pickup.ArrivesIn);
                    pickup.ArrivesIn -= deltaTime;
                    if (pickup.ArrivesIn <= 0f)
                        pickup.Position = player;
                    sqrDistance = (player - pickup.Position).sqrMagnitude;
                }
                else if (pickup.IsPulled && sqrDistance > 0f)
                {
                    pickup.Speed = Mathf.Min(pickup.Speed + m_Settings.Acceleration * deltaTime, m_Settings.MaxSpeed);
                    float distance = Mathf.Sqrt(sqrDistance);
                    float step = pickup.Speed * deltaTime;
                    pickup.Position = step >= distance ? player : pickup.Position + offset * (step / distance);
                    sqrDistance = (player - pickup.Position).sqrMagnitude;
                }

                if (sqrDistance <= collectRadiusSqr)
                {
                    if (pickup.Kind == PickupKind.Health)
                        healthCollected++;
                    else
                        collected += pickup.Value;
                    RemoveAndRelease(pickup);
                }
                else if (pickup.ArrivesIn > 0f)
                {
                    pullingAll = true;
                }
            }

            IsPullingAll = pullingAll;

            if (m_Active.Count > m_Settings.SoftCap)
                Merge(context);

            return collected;
        }

        private void Merge(in PickupTickContext context)
        {
            int merges = 0;
            for (int examined = 0;
                 examined < m_Settings.CandidateBudget && merges < m_Settings.MaxMergesPerFrame && m_Active.Count > m_Settings.SoftCap;
                 examined++)
            {
                if (m_MergeCursor >= m_Active.Count)
                    m_MergeCursor = 0;

                Pickup donor = m_Active[m_MergeCursor];
                Pickup receiver = IsCandidate(donor, context) ? FindMergePartner(donor, context) : null;
                if (receiver == null)
                {
                    m_MergeCursor++;
                    continue;
                }

                receiver.AddValue(donor.Value);
                RemoveAndRelease(donor); // swap-remove puts an unexamined pickup at the cursor
                merges++;
            }
        }

        private bool IsCandidate(Pickup pickup, in PickupTickContext context)
        {
            Rect visible = context.VisibleWorldArea;
            Vector2 position = pickup.Position;
            bool onScreen = position.x >= visible.xMin - k_OnScreenMargin && position.x <= visible.xMax + k_OnScreenMargin
                && position.y >= visible.yMin - k_OnScreenMargin && position.y <= visible.yMax + k_OnScreenMargin;
            return pickup.Kind == PickupKind.Xp
                && !pickup.IsPulled
                && !onScreen
                && (pickup.Position - context.PlayerPosition).sqrMagnitude > m_Settings.MergeDistance * m_Settings.MergeDistance;
        }

        private Pickup FindMergePartner(Pickup donor, in PickupTickContext context)
        {
            float radiusSqr = m_Settings.MergeRadius * m_Settings.MergeRadius;
            for (int i = 0; i < m_Active.Count; i++)
            {
                Pickup other = m_Active[i];
                if (other != donor && (other.Position - donor.Position).sqrMagnitude <= radiusSqr && IsCandidate(other, context))
                    return other;
            }

            return null;
        }

        private void RemoveAndRelease(Pickup pickup)
        {
            int index = pickup.RegistryIndex;
            int lastIndex = m_Active.Count - 1;
            Pickup last = m_Active[lastIndex];
            m_Active[index] = last;
            last.RegistryIndex = index;
            m_Active.RemoveAt(lastIndex);

            m_Pool.Release(pickup);
        }

        private Pickup CreatePooled()
        {
            Pickup pickup = Object.Instantiate(m_Prefab, m_Container);
            pickup.name = "Pickup " + (++m_CreatedCount);
            return pickup;
        }

        private static void OnTakeFromPool(Pickup pickup)
        {
            pickup.gameObject.SetActive(true);
        }

        private static void OnReturnToPool(Pickup pickup)
        {
            pickup.ResetForPool();
            pickup.gameObject.SetActive(false);
        }

        private static void OnDestroyPooled(Pickup pickup)
        {
            if (pickup != null)
                Object.Destroy(pickup.gameObject);
        }
    }
}
