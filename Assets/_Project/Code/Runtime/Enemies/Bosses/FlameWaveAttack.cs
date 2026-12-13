using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Sends a widening wave at the player after showing its lane (TECHNICAL_DESIGN.md, Section 7.4); at low health several
    /// at once, evenly around the boss, with one still at the player. It is dodged sideways or through the gaps.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Boss Attacks/Flame Wave", fileName = "FlameWaveAttack")]
    public sealed class FlameWaveAttack : BossAttack
    {
        [SerializeField, Min(0f)] private float m_WindUpSeconds = 0.9f;
        [SerializeField, Min(1)] private int m_LowHealthCount = 6;
        [SerializeField, Min(0.1f)] private float m_Speed = 7f;
        [SerializeField, Min(0.1f)] private float m_Range = 16f;
        [SerializeField, Min(0.1f)] private float m_HalfWidth = 1f;
        [SerializeField, Min(0f), Tooltip("Half-width gained per unit travelled.")] private float m_GrowthPerUnit = 0.15f;
        [SerializeField, Min(0.1f)] private float m_MaxHalfWidth = 3f;
        [SerializeField, Min(0f), Tooltip("Before the enemy's damage multiplier.")] private float m_Damage = 15f;

        public override void Begin(Enemy boss, BossAttackState state, in EnemyTickContext context)
        {
            state.Direction = DirectionToPlayer(boss, context);
            state.Count = state.IsLowHealth ? m_LowHealthCount : 1;
            state.EndTime = context.RunTime + m_WindUpSeconds;
            float endHalfWidth = Mathf.Min(m_HalfWidth + m_GrowthPerUnit * m_Range, m_MaxHalfWidth);
            for (int i = 0; i < state.Count; i++)
                context.Hazards?.Lane(boss.Position, Direction(state, i), m_Range, m_HalfWidth * 2f, endHalfWidth * 2f, m_WindUpSeconds, boss);
        }

        public override bool Tick(Enemy boss, BossAttackState state, in EnemyTickContext context, float deltaTime)
        {
            if (context.RunTime < state.EndTime)
                return false;

            for (int i = 0; i < state.Count; i++)
                context.Shots?.FireWave(boss.Position, Direction(state, i) * m_Speed, m_Damage * boss.DamageMultiplier, m_Range,
                    m_HalfWidth, m_GrowthPerUnit, m_MaxHalfWidth, boss);
            return true;
        }

        private static Vector2 Direction(BossAttackState state, int index) => Rotate(state.Direction, index * 2f * Mathf.PI / state.Count);
    }
}
