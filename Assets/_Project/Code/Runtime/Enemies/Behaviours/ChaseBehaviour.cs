using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Moves the enemy straight towards the player at the definition's move speed and stops a configurable distance
    /// short of it. An enemy already inside that distance neither closes in nor backs away from the player.
    /// </summary>
    /// <remarks>
    /// A crowd is meant to be dense and to overlap. Enemies sharing this behaviour only nudge each other slightly when
    /// almost on top of one another, so that they do not become one sprite; the chase always dominates.
    /// </remarks>
    [CreateAssetMenu(menuName = "Game/Enemy Behaviours/Chase", fileName = "ChaseBehaviour")]
    public sealed class ChaseBehaviour : EnemyTickBehaviour
    {
        // Higher values make a crowd jitter at 30 fps.
        private const float k_MaxSeparationStrength = 20f;
        private const float k_CoincidentDistance = 0.0001f;
        private const float k_GoldenAngleRadians = 2.39996f;
        private const float k_GoldenRatioFraction = 0.618034f;

        // Near the player the nudge only reaches this share of the separation distance. Otherwise stopped enemies keep
        // sliding along the stopping distance until they form an evenly spaced ring.
        private const float k_StoppedSeparationScale = 0.12f;
        private const float k_ApproachBlendDistance = 0.35f;

        // The share of a crowd that always goes all the way to the stopping distance.
        private const float k_FullyClosingShare = 0.6f;

        /// <summary>Per-enemy state for the chase behaviour.</summary>
        [Serializable]
        public sealed class State : EnemyBehaviourState
        {
            [SerializeField]
            private float m_DistanceToPlayer;

            /// <summary>Distance to the player at the start of the last tick (debug information).</summary>
            public float DistanceToPlayer
            {
                get => m_DistanceToPlayer;
                internal set => m_DistanceToPlayer = value;
            }
        }

        [SerializeField, Min(0f)]
        [Tooltip("Distance between the enemy's and the player's centres at which the enemy stops, in world units.")]
        private float m_StoppingDistance = 1f;

        [SerializeField, Min(0f)]
        [Tooltip("Enemies with this behaviour nudge each other apart when their centres are closer than this, in world units.")]
        private float m_SeparationDistance = 0.52f;

        [SerializeField, Range(0f, k_MaxSeparationStrength)]
        [Tooltip("How firmly they nudge apart. 0 turns the nudge off.")]
        private float m_SeparationStrength = 2.6f;

        [SerializeField, Range(0f, 1f)]
        [Tooltip("The fastest the nudge can be, as a fraction of the enemy's move speed.")]
        private float m_MaxSeparationSpeedFraction = 0.13f;

        [SerializeField, Min(0f)]
        [Tooltip("Some enemies overlapping others stop up to this much further from the player, in world units, so that a crowd has an irregular edge. A lone enemy always stops at the stopping distance. 0 turns this off.")]
        private float m_CrowdStopVariation = 0.35f;

        public float StoppingDistance => m_StoppingDistance;
        public float SeparationDistance => m_SeparationDistance;
        public float SeparationStrength => m_SeparationStrength;
        public float MaxSeparationSpeedFraction => m_MaxSeparationSpeedFraction;
        public float CrowdStopVariation => m_CrowdStopVariation;

        public override EnemyBehaviourState CreateState()
        {
            return new State();
        }

        public override void Tick(Enemy enemy, EnemyBehaviourState state, in EnemyTickContext context, float deltaTime)
        {
            var chase = (State)state;
            Vector2 position = enemy.Position;
            Vector2 toPlayer = context.PlayerPosition - position;
            float distance = toPlayer.magnitude;
            chase.DistanceToPlayer = distance;

            float maxStep = enemy.Definition.MoveSpeed * enemy.MoveSpeedMultiplier * deltaTime;
            Vector2 step = Vector2.zero;

            float remaining = distance - m_StoppingDistance;
            Vector2 push = GetSeparationPush(enemy, position, remaining, context.ActiveEnemies, out float crowding);

            // Never step past the stopping distance, so a stopped enemy does not jitter. A positive remainder
            // also guarantees a positive distance to divide by.
            remaining -= GetStopVariation(enemy, crowding);
            if (remaining > 0f)
                step = toPlayer * (Mathf.Min(maxStep, remaining) / distance);

            step += Vector2.ClampMagnitude(push * (m_SeparationStrength * deltaTime), maxStep * m_MaxSeparationSpeedFraction);

            if (step == Vector2.zero)
                return;

            Vector2 next = position + Vector2.ClampMagnitude(step, maxStep);

            // Separation must not push an enemy past the stopping distance, or closer to the player if it is already inside.
            float minDistance = Mathf.Min(distance, m_StoppingDistance);
            Vector2 fromPlayer = next - context.PlayerPosition;
            float nextDistance = fromPlayer.magnitude;
            if (nextDistance < minDistance)
            {
                if (nextDistance <= Mathf.Epsilon)
                    return;

                next = context.PlayerPosition + fromPlayer * (minDistance / nextDistance);
            }

            enemy.Position = next;
        }

        /// <summary>
        /// The summed push away from nearby enemies: each contributes 0 at the separation distance up to 1 at contact.
        /// </summary>
        /// <param name="remaining">How far the enemy is from the stopping distance.</param>
        /// <param name="crowding">The summed overlap with nearby enemies; 0 for a lone enemy.</param>
        private Vector2 GetSeparationPush(Enemy enemy, Vector2 position, float remaining, IReadOnlyList<Enemy> enemies, out float crowding)
        {
            Vector2 push = Vector2.zero;
            crowding = 0f;

            // Full distance while chasing, reduced within the crowd around the player, blended in between.
            float approach = Mathf.InverseLerp(m_CrowdStopVariation, m_CrowdStopVariation + k_ApproachBlendDistance, remaining);
            float pushDistance = m_SeparationDistance * Mathf.Lerp(k_StoppedSeparationScale, 1f, approach);

            float maxSqrDistance = m_SeparationDistance * m_SeparationDistance;
            int count = enemies.Count;
            for (int i = 0; i < count; i++)
            {
                Enemy other = enemies[i];
                Vector2 away = position - other.Position;
                float sqrDistance = away.sqrMagnitude;
                if (sqrDistance >= maxSqrDistance || ReferenceEquals(other, enemy) || !ReferenceEquals(other.Definition.Behaviour, this))
                    continue;

                float distance = Mathf.Sqrt(sqrDistance);
                crowding += 1f - distance / m_SeparationDistance;
                if (distance >= pushDistance)
                    continue;

                if (distance < k_CoincidentDistance)
                {
                    // Exactly stacked enemies have no direction to separate in, so each takes its own.
                    float angle = enemy.RegistryIndex * k_GoldenAngleRadians;
                    push += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    continue;
                }

                push += away * ((1f - distance / pushDistance) / distance);
            }

            return push;
        }

        /// <summary>How much further out than the stopping distance this enemy stops: 0 for most enemies and for a lone one.</summary>
        private float GetStopVariation(Enemy enemy, float crowding)
        {
            // Spreads consecutive indices evenly over 0–1.
            float share = Mathf.Repeat(enemy.RegistryIndex * k_GoldenRatioFraction, 1f);
            return m_CrowdStopVariation * Mathf.InverseLerp(k_FullyClosingShare, 1f, share) * Mathf.Clamp01(crowding);
        }
    }
}
