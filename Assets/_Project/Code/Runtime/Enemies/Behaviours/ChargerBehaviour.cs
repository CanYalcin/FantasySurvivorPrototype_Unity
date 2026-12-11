using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The charger's phase.</summary>
    public enum ChargerPhase
    {
        Approach,
        WindUp,
        Dash,
        Recover,
    }

    /// <summary>
    /// The charger (TECHNICAL_DESIGN.md, Section 7.4): it chases; within its trigger distance and on screen, with its
    /// cooldown ready, it stops and shows a warning line along a locked direction, then dashes a fixed distance along it,
    /// recovers, and waits for its cooldown before charging again.
    /// </summary>
    /// <remarks>
    /// The warning starts only on screen; once started, the wind-up and dash continue off screen (user decision). A stun
    /// pauses the phases: the time it skipped is added to the phase end and the cooldown when the behaviour resumes.
    /// </remarks>
    [CreateAssetMenu(menuName = "Game/Enemy Behaviours/Charger", fileName = "ChargerBehaviour")]
    public sealed class ChargerBehaviour : EnemyTickBehaviour
    {
        [SerializeField, Min(0f), Tooltip("Starts a charge within this distance of the player, in world units.")]
        private float m_TriggerDistance = 6f;

        [SerializeField, Min(0f)] private float m_WindUpSeconds = 0.6f;
        [SerializeField, Min(0.1f)] private float m_DashSpeed = 12f;
        [SerializeField, Min(0f), Tooltip("Dash distance = dash speed × this.")] private float m_DashSeconds = 0.45f;
        [SerializeField, Min(0f)] private float m_RecoverSeconds = 0.8f;
        [SerializeField, Min(0f), Tooltip("Seconds after a recovery before the next charge.")] private float m_CooldownSeconds = 3f;
        [SerializeField, Min(0f), Tooltip("Chasing stops this close to the player.")] private float m_StopDistance = 1f;

        /// <summary>Per-enemy state for the charger.</summary>
        [Serializable]
        public sealed class State : EnemyBehaviourState
        {
            [SerializeField] internal ChargerPhase Phase;
            [SerializeField] internal float PhaseEnd;
            [SerializeField] internal float CooldownUntil;
            [SerializeField] internal Vector2 Direction;
            [SerializeField] internal float DashRemaining;
            [SerializeField] internal float LastTickTime = -1f;
        }

        public ChargerPhase Phase(Enemy enemy) => enemy.BehaviourState is State state ? state.Phase : ChargerPhase.Approach;

        public override EnemyBehaviourState CreateState()
        {
            return new State();
        }

        public override void Tick(Enemy enemy, EnemyBehaviourState state, in EnemyTickContext context, float deltaTime)
        {
            var charger = (State)state;
            float now = context.RunTime;

            // Ticks skipped by a stun pause the phases.
            if (charger.LastTickTime >= 0f)
            {
                float skipped = now - charger.LastTickTime - deltaTime;
                if (skipped > 1e-4f)
                {
                    charger.PhaseEnd += skipped;
                    charger.CooldownUntil += skipped;
                }
            }

            charger.LastTickTime = now;
            float dashLength = m_DashSpeed * m_DashSeconds;
            Vector2 position = enemy.Position;
            Vector2 toPlayer = context.PlayerPosition - position;
            float distance = toPlayer.magnitude;

            switch (charger.Phase)
            {
                case ChargerPhase.Approach:
                    if (distance <= m_TriggerDistance && now >= charger.CooldownUntil && context.IsOnScreen(position))
                    {
                        charger.Phase = ChargerPhase.WindUp;
                        charger.PhaseEnd = now + m_WindUpSeconds;
                        charger.Direction = distance > 1e-4f ? toPlayer / distance : Vector2.right;
                        enemy.ShowTelegraph(charger.Direction, dashLength);
                        return;
                    }

                    float remaining = distance - m_StopDistance;
                    if (remaining > 0f)
                        enemy.Position = position + toPlayer * (Mathf.Min(enemy.Definition.MoveSpeed * enemy.MoveSpeedMultiplier * deltaTime, remaining) / distance);
                    return;

                case ChargerPhase.WindUp:
                    if (now < charger.PhaseEnd)
                    {
                        // Shown again after a stun hid it.
                        enemy.ShowTelegraph(charger.Direction, dashLength);
                        return;
                    }

                    enemy.HideTelegraph();
                    charger.Phase = ChargerPhase.Dash;
                    charger.DashRemaining = dashLength;
                    goto case ChargerPhase.Dash;

                case ChargerPhase.Dash:
                    float step = Mathf.Min(m_DashSpeed * enemy.MoveSpeedMultiplier * deltaTime, charger.DashRemaining);
                    enemy.Position = enemy.Position + charger.Direction * step;
                    charger.DashRemaining -= step;
                    if (charger.DashRemaining <= 1e-4f)
                    {
                        charger.Phase = ChargerPhase.Recover;
                        charger.PhaseEnd = now + m_RecoverSeconds;
                    }

                    return;

                case ChargerPhase.Recover:
                    if (now >= charger.PhaseEnd)
                    {
                        charger.Phase = ChargerPhase.Approach;
                        charger.CooldownUntil = now + m_CooldownSeconds;
                    }

                    return;
            }
        }
    }
}
