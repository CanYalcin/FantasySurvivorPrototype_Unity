using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The mini-boss's phase.</summary>
    public enum MiniBossPhase
    {
        Approach,
        SlamWindUp,
        SlamRecover,
        ChargeWindUp,
        ChargeDash,
        ChargeRecover,
        WaveWindUp,
        WaveRecover,
    }

    /// <summary>
    /// The mini-boss (TECHNICAL_DESIGN.md, Section 7.4): a slow brute that chases and repeats three telegraphed attacks in
    /// a fixed, learnable order: a slam around itself, a charge along a locked lane, and an expanding wave.
    /// </summary>
    /// <remarks>
    /// An attack starts only on screen and is always followed by a recovery in which the boss stands still and can be hit.
    /// Every attack can be escaped on foot: the player has no dash. The slam and the wave are ground hazards owned by the
    /// boss, so they vanish with it. Bosses are immune to stuns, so nothing pauses the phases.
    /// </remarks>
    [CreateAssetMenu(menuName = "Game/Enemy Behaviours/Mini-Boss", fileName = "MiniBossBehaviour")]
    public sealed class MiniBossBehaviour : EnemyTickBehaviour
    {
        private const int k_AttackCount = 3;

        [SerializeField, Min(0f), Tooltip("Chasing stops this close to the player. Must be below the contact range.")]
        private float m_StoppingDistance = 1.2f;

        [SerializeField, Min(0f), Tooltip("Seconds of chasing after a recovery (or after spawning) before the next attack.")]
        private float m_AttackGapSeconds = 2.5f;

        [Header("Slam")]
        [SerializeField, Min(0.1f)] private float m_SlamRadius = 3f;
        [SerializeField, Min(0f)] private float m_SlamDelaySeconds = 1f;
        [SerializeField, Min(0f), Tooltip("Before the enemy's damage multiplier.")] private float m_SlamDamage = 15f;
        [SerializeField, Min(0f)] private float m_SlamRecoverSeconds = 1.2f;

        [Header("Charge")]
        [SerializeField, Min(0f)] private float m_ChargeWindUpSeconds = 0.9f;
        [SerializeField, Min(0.1f)] private float m_ChargeDistance = 8f;
        [SerializeField, Min(0.1f)] private float m_ChargeSpeed = 14f;
        [SerializeField, Min(0f)] private float m_ChargeRecoverSeconds = 1f;

        [Header("Wave")]
        [SerializeField, Min(0f), Tooltip("The wave's reach is shown for this long before it starts.")] private float m_WavePreviewSeconds = 0.8f;
        [SerializeField, Min(0.1f)] private float m_WaveRadius = 7f;
        [SerializeField, Min(0.1f), Tooltip("Keep below the player's speed, so the wave can be outrun.")] private float m_WaveSpeed = 3.5f;
        [SerializeField, Min(0.05f)] private float m_WaveThickness = 0.5f;
        [SerializeField, Min(0f), Tooltip("Before the enemy's damage multiplier.")] private float m_WaveDamage = 8f;
        [SerializeField, Min(0f)] private float m_WaveRecoverSeconds = 0.6f;

        public float StoppingDistance => m_StoppingDistance;

        /// <summary>Per-enemy state for the mini-boss.</summary>
        [Serializable]
        public sealed class State : EnemyBehaviourState
        {
            [SerializeField] internal MiniBossPhase Phase;
            [SerializeField] internal bool Started;
            [SerializeField] internal float PhaseEnd;
            [SerializeField] internal float NextAttackTime;
            [SerializeField] internal int AttackCount;
            [SerializeField] internal Vector2 Direction;
            [SerializeField] internal float DashRemaining;
        }

        public MiniBossPhase Phase(Enemy enemy) => enemy.BehaviourState is State state ? state.Phase : MiniBossPhase.Approach;

        public override EnemyBehaviourState CreateState()
        {
            return new State();
        }

        public override void Tick(Enemy enemy, EnemyBehaviourState state, in EnemyTickContext context, float deltaTime)
        {
            var boss = (State)state;
            float now = context.RunTime;
            if (!boss.Started)
            {
                boss.Started = true;
                boss.NextAttackTime = now + m_AttackGapSeconds;
            }

            switch (boss.Phase)
            {
                case MiniBossPhase.Approach:
                    if (now >= boss.NextAttackTime && context.IsOnScreen(enemy.Position))
                        StartAttack(enemy, boss, context);
                    else
                        Chase(enemy, context.PlayerPosition, deltaTime);
                    return;

                case MiniBossPhase.SlamWindUp:
                    if (now >= boss.PhaseEnd)
                        Enter(boss, MiniBossPhase.SlamRecover, now + m_SlamRecoverSeconds);
                    return;

                case MiniBossPhase.ChargeWindUp:
                    if (now < boss.PhaseEnd)
                        return;

                    enemy.HideTelegraph();
                    boss.Phase = MiniBossPhase.ChargeDash;
                    boss.DashRemaining = m_ChargeDistance;
                    goto case MiniBossPhase.ChargeDash;

                case MiniBossPhase.ChargeDash:
                    float step = Mathf.Min(m_ChargeSpeed * enemy.MoveSpeedMultiplier * deltaTime, boss.DashRemaining);
                    enemy.Position += boss.Direction * step;
                    boss.DashRemaining -= step;
                    if (boss.DashRemaining <= 1e-4f)
                        Enter(boss, MiniBossPhase.ChargeRecover, now + m_ChargeRecoverSeconds);
                    return;

                case MiniBossPhase.WaveWindUp:
                    if (now >= boss.PhaseEnd)
                        Enter(boss, MiniBossPhase.WaveRecover, now + m_WaveRecoverSeconds);
                    return;

                default: // the recoveries
                    if (now >= boss.PhaseEnd)
                    {
                        boss.Phase = MiniBossPhase.Approach;
                        boss.NextAttackTime = now + m_AttackGapSeconds;
                    }

                    return;
            }
        }

        private void StartAttack(Enemy enemy, State boss, in EnemyTickContext context)
        {
            float now = context.RunTime;
            Vector2 position = enemy.Position;
            switch (boss.AttackCount++ % k_AttackCount)
            {
                case 0:
                    context.Hazards?.Strike(position, m_SlamRadius, m_SlamDelaySeconds, m_SlamDamage * enemy.DamageMultiplier, enemy);
                    Enter(boss, MiniBossPhase.SlamWindUp, now + m_SlamDelaySeconds);
                    return;

                case 1:
                    Vector2 toPlayer = context.PlayerPosition - position;
                    boss.Direction = toPlayer.sqrMagnitude > 1e-8f ? toPlayer.normalized : Vector2.right;
                    // The lane covers the whole body at the end of the dash, not only its centre.
                    enemy.ShowTelegraph(boss.Direction, m_ChargeDistance + enemy.Definition.CollisionRadius);
                    Enter(boss, MiniBossPhase.ChargeWindUp, now + m_ChargeWindUpSeconds);
                    return;

                default:
                    context.Hazards?.Wave(position, m_WaveRadius, m_WaveSpeed, m_WaveThickness, m_WaveDamage * enemy.DamageMultiplier,
                        m_WavePreviewSeconds, enemy);
                    Enter(boss, MiniBossPhase.WaveWindUp, now + m_WavePreviewSeconds);
                    return;
            }
        }

        private void Chase(Enemy enemy, Vector2 player, float deltaTime)
        {
            Vector2 toPlayer = player - enemy.Position;
            float distance = toPlayer.magnitude;
            float remaining = distance - m_StoppingDistance;
            if (remaining > 0f)
                enemy.Position += toPlayer * (Mathf.Min(enemy.Definition.MoveSpeed * enemy.MoveSpeedMultiplier * deltaTime, remaining) / distance);
        }

        private static void Enter(State boss, MiniBossPhase phase, float phaseEnd)
        {
            boss.Phase = phase;
            boss.PhaseEnd = phaseEnd;
        }
    }
}
