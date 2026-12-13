using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    public enum BossPhase
    {
        Approach,
        Attack,
        Recover,
        Rest,
    }

    public enum BossAttackOrder
    {
        /// <summary>The list's order, so the pattern can be learned.</summary>
        Fixed,

        /// <summary>Random, but never the same attack twice in a row.</summary>
        Shuffled,
    }

    /// <summary>
    /// Every boss (TECHNICAL_DESIGN.md, Section 7.4): it chases, begins an attack from its list when the gap is over, stands
    /// still to recover, and rests after a set number of attacks. A new boss from known attacks is a new asset, not a class.
    /// </summary>
    /// <remarks>
    /// An attack starts only while the boss is on screen, unless the attack allows otherwise; off screen only those are
    /// considered, and they may repeat, so a player who outruns the boss is still caught up with. Bosses are immune to stuns,
    /// so nothing pauses the phases.
    /// </remarks>
    [CreateAssetMenu(menuName = "Game/Enemy Behaviours/Boss", fileName = "BossBehaviour")]
    public sealed class BossBehaviour : EnemyTickBehaviour
    {
        [SerializeField, Min(0f), Tooltip("Chasing stops this close to the player. Must be below the contact range.")]
        private float m_StoppingDistance = 1.2f;

        [SerializeField, Min(0f), Tooltip("Seconds of chasing after a recovery, a rest or spawning before the next attack.")]
        private float m_GapSeconds = 2.5f;

        [SerializeField] private BossAttack[] m_Attacks = new BossAttack[0];
        [SerializeField] private BossAttackOrder m_Order = BossAttackOrder.Fixed;

        [Header("Rest")]
        [SerializeField, Min(0), Tooltip("0 = never rests.")] private int m_AttacksPerRest;
        [SerializeField, Min(0f)] private float m_RestSeconds = 2f;

        [Header("Low health")]
        [SerializeField, Range(0f, 1f), Tooltip("At or below this share of its health the low-health gap applies, and attacks may change. 0 = never.")]
        private float m_LowHealthFraction;

        [SerializeField, Min(0f)] private float m_LowHealthGapSeconds = 1f;

        public float StoppingDistance => m_StoppingDistance;
        public IReadOnlyList<BossAttack> Attacks => m_Attacks;
        public BossAttackOrder Order => m_Order;
        public int AttacksPerRest => m_AttacksPerRest;
        public float RestSeconds => m_RestSeconds;

        /// <summary>Per-enemy state for a boss.</summary>
        [Serializable]
        public sealed class State : EnemyBehaviourState
        {
            [SerializeField] internal BossPhase Phase;
            [SerializeField] internal float PhaseEnd;
            [SerializeField] internal float NextAttackTime;

            // Index of the running or last attack; -1 before the first.
            [SerializeField] internal int AttackIndex = -1;
            [SerializeField] internal BossAttackState Attack = new BossAttackState();
        }

        public BossPhase Phase(Enemy enemy) => enemy.BehaviourState is State state ? state.Phase : BossPhase.Approach;

        /// <summary>The attack that is running or being recovered from; null otherwise.</summary>
        public BossAttack CurrentAttack(Enemy enemy)
        {
            return enemy.BehaviourState is State state && (state.Phase == BossPhase.Attack || state.Phase == BossPhase.Recover)
                ? m_Attacks[state.AttackIndex]
                : null;
        }

        public override EnemyBehaviourState CreateState()
        {
            return new State();
        }

        public override void Tick(Enemy enemy, EnemyBehaviourState state, in EnemyTickContext context, float deltaTime)
        {
            var boss = (State)state;
            float now = context.RunTime;
            if (boss.Attack.Random == null)
            {
                boss.Attack.Random = new System.Random(enemy.SpawnSerial);
                boss.NextAttackTime = now + m_GapSeconds;
            }

            boss.Attack.IsLowHealth = enemy.CurrentHealth <= enemy.MaxHealth * m_LowHealthFraction;
            switch (boss.Phase)
            {
                case BossPhase.Approach:
                    int next = now >= boss.NextAttackTime ? PickAttack(enemy, boss, context) : -1;
                    if (next < 0)
                    {
                        Chase(enemy, context.PlayerPosition, deltaTime);
                        return;
                    }

                    boss.Phase = BossPhase.Attack;
                    boss.AttackIndex = next;
                    boss.Attack.Reset();
                    boss.Attack.Casts++;
                    m_Attacks[next].Begin(enemy, boss.Attack, context);
                    return;

                case BossPhase.Attack:
                    if (m_Attacks[boss.AttackIndex].Tick(enemy, boss.Attack, context, deltaTime))
                        Enter(boss, BossPhase.Recover, now + m_Attacks[boss.AttackIndex].RecoverSeconds);
                    return;

                case BossPhase.Recover:
                    if (now < boss.PhaseEnd)
                        return;

                    if (m_AttacksPerRest > 0 && boss.Attack.Casts % m_AttacksPerRest == 0)
                        Enter(boss, BossPhase.Rest, now + m_RestSeconds);
                    else
                        Approach(boss, now);
                    return;

                case BossPhase.Rest:
                    if (now >= boss.PhaseEnd)
                        Approach(boss, now);
                    return;
            }
        }

        private void Approach(State boss, float now)
        {
            boss.Phase = BossPhase.Approach;
            boss.NextAttackTime = now + (boss.Attack.IsLowHealth ? m_LowHealthGapSeconds : m_GapSeconds);
        }

        /// <summary>The next attack's index, or -1 when none may start now.</summary>
        private int PickAttack(Enemy enemy, State boss, in EnemyTickContext context)
        {
            bool onScreen = context.IsOnScreen(enemy.Position);
            int picked = -1;
            int candidates = 0;
            for (int i = 1; i <= m_Attacks.Length; i++)
            {
                // From the one after the last, so a fixed order takes the first candidate it meets.
                int index = (boss.AttackIndex + i) % m_Attacks.Length;
                BossAttack attack = m_Attacks[index];
                if (onScreen ? !MayFollow(index, boss.AttackIndex) : !attack.MayStartOffScreen)
                    continue;
                if (!attack.CanBegin(enemy, context))
                    continue;
                if (m_Order == BossAttackOrder.Fixed)
                    return index;

                candidates++;
                if (boss.Attack.Random.Next(candidates) == 0)
                    picked = index;
            }

            return picked;
        }

        private bool MayFollow(int index, int lastIndex)
        {
            if (lastIndex < 0 || m_Attacks.Length == 1)
                return true;

            BossAttack notAfter = m_Attacks[index].NotAfter;
            return index != lastIndex && (notAfter == null || notAfter != m_Attacks[lastIndex]);
        }

        private void Chase(Enemy enemy, Vector2 player, float deltaTime)
        {
            Vector2 toPlayer = player - enemy.Position;
            float distance = toPlayer.magnitude;
            float remaining = distance - m_StoppingDistance;
            if (remaining > 0f)
                enemy.Position += toPlayer * (Mathf.Min(enemy.Definition.MoveSpeed * enemy.MoveSpeedMultiplier * deltaTime, remaining) / distance);
        }

        private static void Enter(State boss, BossPhase phase, float phaseEnd)
        {
            boss.Phase = phase;
            boss.PhaseEnd = phaseEnd;
        }
    }
}
