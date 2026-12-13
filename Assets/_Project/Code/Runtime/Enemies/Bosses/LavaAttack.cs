using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Turns marked circles around the player into pools that burn for a long time (TECHNICAL_DESIGN.md, Section 7.4), so
    /// the room in the arena shrinks.
    /// </summary>
    /// <remarks>
    /// Never on the player, always inside the arena, and always with a gap between two pools, so there is a way through. A
    /// pool that finds no such place is left out. It refuses to begin while the most pools allowed are burning, or
    /// when the pools around the player leave no room for another.
    /// </remarks>
    [CreateAssetMenu(menuName = "Game/Boss Attacks/Lava", fileName = "LavaAttack")]
    public sealed class LavaAttack : BossAttack
    {
        private const int k_TriesPerPool = 20;
        private const int k_RoomChecks = 24;

        [SerializeField, Min(1)] private int m_PoolsPerCast = 5;
        [SerializeField, Min(1), Tooltip("Most pools alive at once.")] private int m_MaxPools = 9;
        [SerializeField, Min(0.1f)] private float m_Radius = 3f;
        [SerializeField, Min(0f)] private float m_WarningSeconds = 1.2f;
        [SerializeField, Min(0f)] private float m_BurnSeconds = 25f;
        [SerializeField, Min(0.05f), Tooltip("Seconds between two burns while the player stands inside.")] private float m_BurnInterval = 0.5f;
        [SerializeField, Min(0f), Tooltip("Per burn, before the enemy's damage multiplier.")] private float m_Damage = 4f;

        [Header("Placement")]
        [SerializeField, Min(0f), Tooltip("From a pool's edge to the player's centre.")] private float m_PlayerGap = 1f;
        [SerializeField, Min(0f), Tooltip("From a pool's centre to the player's centre.")] private float m_MaxDistance = 10f;
        [SerializeField, Min(0f), Tooltip("Between the edges of two pools.")] private float m_PoolGap = 1.5f;

        public override bool CanBegin(Enemy boss, in EnemyTickContext context)
        {
            return context.Hazards != null && context.Hazards.CountActive(EnemyHazardKind.Pool) < m_MaxPools && HasRoom(context);
        }

        // A coarse look around the player, so the boss does not begin a cast that places nothing.
        private bool HasRoom(in EnemyTickContext context)
        {
            for (int i = 0; i < k_RoomChecks; i++)
            {
                float angle = i * 2f * Mathf.PI / k_RoomChecks;
                float distance = Mathf.Lerp(m_Radius + m_PlayerGap, m_MaxDistance, i % 3 * 0.5f);
                Vector2 centre = context.PlayerPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                if (IsInsideArena(centre, context.Arena) && IsClearOfPools(centre, context.Hazards.ActiveHazards))
                    return true;
            }

            return false;
        }

        public override void Begin(Enemy boss, BossAttackState state, in EnemyTickContext context)
        {
            state.EndTime = context.RunTime + m_WarningSeconds;
            int room = m_MaxPools - context.Hazards.CountActive(EnemyHazardKind.Pool);
            for (int i = Mathf.Min(m_PoolsPerCast, room); i > 0; i--)
            {
                if (TryPlace(state, context, out Vector2 centre))
                    context.Hazards.Pool(centre, m_Radius, m_WarningSeconds, m_BurnSeconds, m_BurnInterval, m_Damage * boss.DamageMultiplier, boss);
            }
        }

        public override bool Tick(Enemy boss, BossAttackState state, in EnemyTickContext context, float deltaTime)
        {
            return context.RunTime >= state.EndTime;
        }

        private bool TryPlace(BossAttackState state, in EnemyTickContext context, out Vector2 centre)
        {
            float nearest = m_Radius + m_PlayerGap;
            for (int i = 0; i < k_TriesPerPool; i++)
            {
                float angle = (float)state.Random.NextDouble() * 2f * Mathf.PI;
                float distance = Mathf.Lerp(nearest, m_MaxDistance, (float)state.Random.NextDouble());
                centre = context.PlayerPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                if (IsInsideArena(centre, context.Arena) && IsClearOfPools(centre, context.Hazards.ActiveHazards))
                    return true;
            }

            centre = default;
            return false;
        }

        private bool IsInsideArena(Vector2 centre, Circle? arena)
        {
            if (arena == null)
                return true;

            float reach = arena.Value.Radius - m_Radius;
            return reach >= 0f && (centre - arena.Value.Centre).sqrMagnitude <= reach * reach;
        }

        private bool IsClearOfPools(Vector2 centre, IReadOnlyList<EnemyHazard> hazards)
        {
            for (int i = 0; i < hazards.Count; i++)
            {
                if (hazards[i].Kind != EnemyHazardKind.Pool)
                    continue;

                float apart = m_Radius + hazards[i].Radius + m_PoolGap;
                if ((hazards[i].Centre - centre).sqrMagnitude < apart * apart)
                    return false;
            }

            return true;
        }
    }
}
