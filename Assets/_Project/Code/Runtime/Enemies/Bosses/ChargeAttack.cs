using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Shows a lane as wide as the boss, then dashes along it (TECHNICAL_DESIGN.md, Section 7.4). The direction is locked
    /// when the lane appears; the dash hits through the boss's contact damage.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Boss Attacks/Charge", fileName = "ChargeAttack")]
    public sealed class ChargeAttack : BossAttack
    {
        [SerializeField, Min(0f)] private float m_WindUpSeconds = 0.9f;
        [SerializeField, Min(0.1f)] private float m_Distance = 8f;
        [SerializeField, Min(0.1f)] private float m_Speed = 14f;

        public override void Begin(Enemy boss, BossAttackState state, in EnemyTickContext context)
        {
            state.Direction = DirectionToPlayer(boss, context);
            state.Remaining = m_Distance;
            state.EndTime = context.RunTime + m_WindUpSeconds;
            // The lane covers the whole body at the end of the dash, not only its centre.
            boss.ShowTelegraph(state.Direction, m_Distance + boss.Definition.CollisionRadius);
        }

        public override bool Tick(Enemy boss, BossAttackState state, in EnemyTickContext context, float deltaTime)
        {
            if (context.RunTime < state.EndTime)
                return false;

            boss.HideTelegraph();
            float step = Mathf.Min(m_Speed * boss.MoveSpeedMultiplier * deltaTime, state.Remaining);
            boss.Position += state.Direction * step;
            state.Remaining -= step;
            return state.Remaining <= 1e-4f;
        }
    }
}
