using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The ranged enemy (TECHNICAL_DESIGN.md, Sections 7.3 and 7.4): approaches until it is within its hold distance and
    /// on screen, then holds; while on screen it fires a shot at the player's current position on its interval.
    /// </summary>
    /// <remarks>
    /// It never fires from off screen (agreed rule: ranged attacks do not hit from outside the visible play area). The
    /// first shot is delayed by a per-enemy fraction of the interval so a group does not fire in sync. A stunned enemy
    /// does not fire, because its behaviour is not ticked.
    /// </remarks>
    [CreateAssetMenu(menuName = "Game/Enemy Behaviours/Ranged", fileName = "RangedBehaviour")]
    public sealed class RangedBehaviour : EnemyTickBehaviour
    {
        private const float k_GoldenRatioFraction = 0.618034f;
        private const float k_GoldenAngleRadians = 2.3999632f;
        private const float k_CoincidentDistance = 1e-4f;

        [SerializeField, Min(0f), Tooltip("Holds at this distance from the player once on screen, in world units.")]
        private float m_HoldDistance = 6f;

        [SerializeField, Min(0.1f), Tooltip("Seconds between shots.")]
        private float m_FireInterval = 2f;

        [SerializeField, Min(0.1f)] private float m_ShotSpeed = 6f;
        [SerializeField, Min(0f), Tooltip("Before the enemy's damage multiplier.")] private float m_ShotDamage = 3f;
        [SerializeField, Min(0.1f)] private float m_ShotRange = 12f;

        [SerializeField, Min(0f), Tooltip("Ranged enemies closer than this push apart, so each shooter stays readable (world units).")]
        private float m_Spacing = 0.9f;

        [SerializeField, Range(0f, 1f), Tooltip("The push is capped at this fraction of the move speed, so the approach always dominates.")]
        private float m_MaxPushSpeedFraction = 0.3f;

        /// <summary>Per-enemy state for the ranged behaviour.</summary>
        [Serializable]
        public sealed class State : EnemyBehaviourState
        {
            [SerializeField] private float m_NextFireTime;
            [SerializeField] private bool m_Started;

            public float NextFireTime { get => m_NextFireTime; internal set => m_NextFireTime = value; }
            public bool Started { get => m_Started; internal set => m_Started = value; }
        }

        public override EnemyBehaviourState CreateState()
        {
            return new State();
        }

        public override void Tick(Enemy enemy, EnemyBehaviourState state, in EnemyTickContext context, float deltaTime)
        {
            var ranged = (State)state;
            float spread = Mathf.Repeat(enemy.RegistryIndex * k_GoldenRatioFraction, 1f);
            if (!ranged.Started)
            {
                ranged.Started = true;
                ranged.NextFireTime = context.RunTime + spread * m_FireInterval;
            }

            Vector2 position = enemy.Position;
            Vector2 toPlayer = context.PlayerPosition - position;
            float distance = toPlayer.magnitude;
            bool onScreen = context.IsOnScreen(position);

            // Off screen the first shot keeps waiting, so the player sees the enemy for 1–2 s before it fires.
            if (!onScreen)
                ranged.NextFireTime = Mathf.Max(ranged.NextFireTime, context.RunTime + (0.5f + 0.5f * spread) * m_FireInterval);

            if (onScreen && context.Shots != null && context.RunTime >= ranged.NextFireTime && distance > 0f)
            {
                context.Shots.Fire(position, toPlayer * (m_ShotSpeed / distance), m_ShotDamage * enemy.DamageMultiplier, m_ShotRange);
                ranged.NextFireTime = context.RunTime + m_FireInterval;
            }

            // Off screen it keeps closing in, even inside the hold distance, until it can be seen.
            float speed = enemy.Definition.MoveSpeed * enemy.MoveSpeedMultiplier * deltaTime;
            float remaining = onScreen ? distance - m_HoldDistance : distance - 1f;
            if (remaining > 0f)
                position += toPlayer * (Mathf.Min(speed, remaining) / distance);

            float maxPush = speed * m_MaxPushSpeedFraction;
            enemy.Position = position + Vector2.ClampMagnitude(GetSpacingPush(enemy, position, context.ActiveEnemies) * maxPush, maxPush);
        }

        /// <summary>Sum of pushes away from other ranged enemies within the spacing, each 1 when stacked, 0 at the spacing.</summary>
        private Vector2 GetSpacingPush(Enemy enemy, Vector2 position, IReadOnlyList<Enemy> enemies)
        {
            Vector2 push = Vector2.zero;
            float maxSqrDistance = m_Spacing * m_Spacing;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy other = enemies[i];
                Vector2 away = position - other.Position;
                float sqrDistance = away.sqrMagnitude;
                if (sqrDistance >= maxSqrDistance || ReferenceEquals(other, enemy) || !ReferenceEquals(other.Definition.Behaviour, this))
                    continue;

                float distance = Mathf.Sqrt(sqrDistance);
                if (distance < k_CoincidentDistance)
                {
                    // Exactly stacked enemies have no direction to separate in, so each takes its own.
                    float angle = enemy.RegistryIndex * k_GoldenAngleRadians;
                    push += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    continue;
                }

                push += away * ((1f - distance / m_Spacing) / distance);
            }

            return push;
        }
    }
}
