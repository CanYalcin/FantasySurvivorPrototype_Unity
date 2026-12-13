using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The exploder (TECHNICAL_DESIGN.md, Section 7.4): it runs at the player, stops close by and marks the ground around it,
    /// then explodes and is gone. Killed earlier, it leaves the same marked explosion where it died.
    /// </summary>
    /// <remarks>
    /// The explosion has no owner, so it outlives the exploder; it hurts only the player. Exploding gives no rewards, being
    /// killed does.
    /// </remarks>
    [CreateAssetMenu(menuName = "Game/Enemy Behaviours/Exploder", fileName = "ExploderBehaviour")]
    public sealed class ExploderBehaviour : EnemyTickBehaviour
    {
        [SerializeField, Min(0f), Tooltip("Stops and marks its explosion this close to the player.")] private float m_TriggerDistance = 1.8f;
        [SerializeField, Min(0.1f)] private float m_Radius = 2.5f;
        [SerializeField, Min(0f), Tooltip("Seconds from the marker to the explosion.")] private float m_DelaySeconds = 1f;
        [SerializeField, Min(0f), Tooltip("Before the enemy's damage multiplier.")] private float m_Damage = 12f;

        /// <summary>Per-enemy state for the exploder.</summary>
        [Serializable]
        public sealed class State : EnemyBehaviourState
        {
            [SerializeField] internal bool IsPrimed;
            [SerializeField] internal float ExplodeTime;
        }

        public override EnemyBehaviourState CreateState()
        {
            return new State();
        }

        public override void Tick(Enemy enemy, EnemyBehaviourState state, in EnemyTickContext context, float deltaTime)
        {
            var exploder = (State)state;
            if (exploder.IsPrimed)
            {
                if (context.RunTime >= exploder.ExplodeTime)
                    context.Enemies?.Despawn(enemy);
                return;
            }

            Vector2 toPlayer = context.PlayerPosition - enemy.Position;
            float distance = toPlayer.magnitude;
            if (distance <= m_TriggerDistance)
            {
                exploder.IsPrimed = true;
                exploder.ExplodeTime = context.RunTime + m_DelaySeconds;
                MarkExplosion(enemy, context.Hazards);
                return;
            }

            enemy.Position += toPlayer * (Mathf.Min(enemy.Definition.MoveSpeed * enemy.MoveSpeedMultiplier * deltaTime, distance) / distance);
        }

        public override void OnKilled(Enemy enemy, EnemyHazardSystem hazards)
        {
            if (!((State)enemy.BehaviourState).IsPrimed)
                MarkExplosion(enemy, hazards);
        }

        private void MarkExplosion(Enemy enemy, EnemyHazardSystem hazards)
        {
            hazards?.Strike(enemy.Position, m_Radius, m_DelaySeconds, m_Damage * enemy.DamageMultiplier);
        }
    }
}
