using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Marks circles around the boss that land together (TECHNICAL_DESIGN.md, Section 7.4): one on the boss is a slam,
    /// several at an offset leave gaps between them. The first one lies toward the player.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Boss Attacks/Strike", fileName = "StrikeAttack")]
    public sealed class StrikeAttack : BossAttack
    {
        [SerializeField, Min(1)] private int m_Count = 1;
        [SerializeField, Min(0f), Tooltip("Distance of the circles from the boss; 0 puts them on it.")] private float m_Offset;
        [SerializeField, Min(0.1f)] private float m_Radius = 4f;
        [SerializeField, Min(0f), Tooltip("Seconds from the marker to the impact.")] private float m_DelaySeconds = 1.4f;
        [SerializeField, Min(0f), Tooltip("Before the enemy's damage multiplier.")] private float m_Damage = 15f;

        public override void Begin(Enemy boss, BossAttackState state, in EnemyTickContext context)
        {
            Vector2 forward = DirectionToPlayer(boss, context);
            for (int i = 0; i < m_Count; i++)
            {
                float angle = i * 2f * Mathf.PI / m_Count;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                var direction = new Vector2(forward.x * cos - forward.y * sin, forward.x * sin + forward.y * cos);
                context.Hazards?.Strike(boss.Position + direction * m_Offset, m_Radius, m_DelaySeconds, m_Damage * boss.DamageMultiplier, boss);
            }

            state.EndTime = context.RunTime + m_DelaySeconds;
        }

        public override bool Tick(Enemy boss, BossAttackState state, in EnemyTickContext context, float deltaTime)
        {
            return context.RunTime >= state.EndTime;
        }
    }
}
