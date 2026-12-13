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
        MeteorCast,
        MeteorRecover,
    }

    /// <summary>
    /// The mini-boss (TECHNICAL_DESIGN.md, Section 7.4): a slow brute that chases and repeats three telegraphed attacks in
    /// a fixed, learnable order: a slam around itself, a charge along a locked lane, and a rain of meteors around the player.
    /// </summary>
    /// <remarks>
    /// An attack starts only on screen and is always followed by a recovery in which the boss stands still and can be hit.
    /// Every attack can be escaped on foot: the player has no dash. The slam and the meteors are ground hazards owned by the
    /// boss, so they vanish with it. Bosses are immune to stuns, so nothing pauses the phases.
    /// </remarks>
    [CreateAssetMenu(menuName = "Game/Enemy Behaviours/Mini-Boss", fileName = "MiniBossBehaviour")]
    public sealed class MiniBossBehaviour : EnemyTickBehaviour
    {
        private const int k_AttackCount = 3;
        private const int k_AimedEvery = 3;
        private const float k_GoldenAngleRadians = 2.3999632f;

        [SerializeField, Min(0f), Tooltip("Chasing stops this close to the player. Must be below the contact range.")]
        private float m_StoppingDistance = 1.2f;

        [SerializeField, Min(0f), Tooltip("Seconds of chasing after a recovery (or after spawning) before the next attack.")]
        private float m_AttackGapSeconds = 2.5f;

        [Header("Slam")]
        [SerializeField, Min(0.1f)] private float m_SlamRadius = 4f;
        [SerializeField, Min(0f)] private float m_SlamDelaySeconds = 1.4f;
        [SerializeField, Min(0f), Tooltip("Before the enemy's damage multiplier.")] private float m_SlamDamage = 15f;
        [SerializeField, Min(0f)] private float m_SlamRecoverSeconds = 1.2f;

        [Header("Charge")]
        [SerializeField, Min(0f)] private float m_ChargeWindUpSeconds = 0.9f;
        [SerializeField, Min(0.1f)] private float m_ChargeDistance = 8f;
        [SerializeField, Min(0.1f)] private float m_ChargeSpeed = 14f;
        [SerializeField, Min(0f)] private float m_ChargeRecoverSeconds = 1f;

        [Header("Meteors")]
        [SerializeField, Min(1)] private int m_MeteorCount = 12;
        [SerializeField, Min(0f), Tooltip("Seconds between two markers.")] private float m_MeteorIntervalSeconds = 0.12f;
        [SerializeField, Min(0f), Tooltip("Seconds from a marker to its impact.")] private float m_MeteorDelaySeconds = 1f;
        [SerializeField, Min(0.1f)] private float m_MeteorRadius = 1.1f;
        [SerializeField, Min(0f), Tooltip("How far around the player they spread.")] private float m_MeteorSpread = 6f;
        [SerializeField, Min(0f), Tooltip("Before the enemy's damage multiplier.")] private float m_MeteorDamage = 10f;
        [SerializeField, Min(0f)] private float m_MeteorRecoverSeconds = 0.8f;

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
            [SerializeField] internal int MeteorsDropped;
            [SerializeField] internal float NextMeteorTime;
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

                case MiniBossPhase.MeteorCast:
                    while (boss.MeteorsDropped < m_MeteorCount && now >= boss.NextMeteorTime)
                        DropMeteor(enemy, boss, context);
                    if (boss.MeteorsDropped >= m_MeteorCount)
                        Enter(boss, MiniBossPhase.MeteorRecover, now + m_MeteorRecoverSeconds);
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
                    boss.Phase = MiniBossPhase.MeteorCast;
                    boss.MeteorsDropped = 0;
                    boss.NextMeteorTime = now;
                    DropMeteor(enemy, boss, context);
                    return;
            }
        }

        // Every third meteor falls on the player, so standing still is punished; the others spread evenly around them on a
        // golden-angle spiral, which leaves room to walk between them. Each aims at the player's position of that moment.
        private void DropMeteor(Enemy enemy, State boss, in EnemyTickContext context)
        {
            int index = boss.MeteorsDropped++;
            boss.NextMeteorTime += m_MeteorIntervalSeconds;
            Vector2 centre = context.PlayerPosition;
            if (index % k_AimedEvery != 0)
            {
                int slot = index * 5 % m_MeteorCount; // near and far in turn instead of inside out
                float distance = m_MeteorSpread * Mathf.Sqrt((slot + 0.5f) / m_MeteorCount);
                float angle = slot * k_GoldenAngleRadians + boss.AttackCount; // another layout each time
                centre += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            }

            context.Hazards?.Meteor(centre, m_MeteorRadius, m_MeteorDelaySeconds, m_MeteorDamage * enemy.DamageMultiplier, enemy);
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
