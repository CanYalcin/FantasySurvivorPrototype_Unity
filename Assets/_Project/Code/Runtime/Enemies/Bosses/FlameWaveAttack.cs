using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Sends a widening wave at the player after showing its lane (TECHNICAL_DESIGN.md, Section 7.4); at low health several
    /// at once, evenly around the boss, with one still at the player. It is dodged sideways or through the gaps. A second
    /// volley follows: a single wave at the player's new place, several into the gaps of the first.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Boss Attacks/Flame Wave", fileName = "FlameWaveAttack")]
    public sealed class FlameWaveAttack : BossAttack
    {
        [SerializeField, Min(0f)] private float m_WindUpSeconds = 0.9f;
        [SerializeField, Min(0.1f), Tooltip("Between the two volleys; also the second one's warning.")] private float m_SecondVolleySeconds = 1f;
        [SerializeField, Min(1)] private int m_LowHealthCount = 6;
        [SerializeField, Min(0.1f)] private float m_Speed = 14f;
        [SerializeField, Min(0.1f)] private float m_Range = 16f;
        [SerializeField, Min(0.1f)] private float m_HalfWidth = 1f;
        [SerializeField, Min(0f), Tooltip("Half-width gained per unit travelled.")] private float m_GrowthPerUnit = 0.15f;
        [SerializeField, Min(0.1f)] private float m_MaxHalfWidth = 3f;
        [SerializeField, Min(0f), Tooltip("Before the enemy's damage multiplier.")] private float m_Damage = 15f;

        public override void Begin(Enemy boss, BossAttackState state, in EnemyTickContext context)
        {
            state.Direction = DirectionToPlayer(boss, context);
            state.Count = state.IsLowHealth ? m_LowHealthCount : 1;
            state.Remaining = 1f; // volleys after this one
            Warn(boss, state, context, m_WindUpSeconds);
        }

        public override bool Tick(Enemy boss, BossAttackState state, in EnemyTickContext context, float deltaTime)
        {
            if (context.RunTime < state.EndTime)
                return false;

            for (int i = 0; i < state.Count; i++)
                context.Shots?.FireWave(state.Target, Direction(state, i) * m_Speed, m_Damage * boss.DamageMultiplier, m_Range,
                    m_HalfWidth, m_GrowthPerUnit, m_MaxHalfWidth, boss);
            if (state.Remaining <= 0f)
                return true;

            state.Remaining--;
            state.Direction = state.Count > 1 ? Rotate(state.Direction, Mathf.PI / state.Count) : DirectionToPlayer(boss, context);
            Warn(boss, state, context, m_SecondVolleySeconds);
            return false;
        }

        private void Warn(Enemy boss, BossAttackState state, in EnemyTickContext context, float seconds)
        {
            state.EndTime = context.RunTime + seconds;
            state.Target = boss.Position; // the shrinking ring may push the boss meanwhile
            // Past the wave's widest point the lane grows on: a straight-sided lane is never narrower than the wave that way.
            float endHalfWidth = m_HalfWidth + m_GrowthPerUnit * m_Range;
            for (int i = 0; i < state.Count; i++)
                context.Hazards?.Lane(boss.Position, Direction(state, i), m_Range, m_HalfWidth * 2f, endHalfWidth * 2f, seconds, boss);
        }

        private static Vector2 Direction(BossAttackState state, int index) => Rotate(state.Direction, index * 2f * Mathf.PI / state.Count);
    }
}
