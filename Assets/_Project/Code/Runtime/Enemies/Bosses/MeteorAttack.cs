using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Drops marked rocks one after another around the player (TECHNICAL_DESIGN.md, Section 7.4). Every third one falls on
    /// the player, so standing still is punished; the others spread evenly on a golden-angle spiral, which leaves room to
    /// walk between them. Each aims at the player's position of that moment.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Boss Attacks/Meteors", fileName = "MeteorAttack")]
    public sealed class MeteorAttack : BossAttack
    {
        private const int k_AimedEvery = 3;
        private const float k_GoldenAngleRadians = 2.3999632f;

        [SerializeField, Min(1)] private int m_Count = 12;
        [SerializeField, Min(0f), Tooltip("Seconds between two markers.")] private float m_IntervalSeconds = 0.12f;
        [SerializeField, Min(0f), Tooltip("Seconds from a marker to its impact.")] private float m_DelaySeconds = 1f;
        [SerializeField, Min(0.1f)] private float m_Radius = 1.1f;
        [SerializeField, Min(0f), Tooltip("How far around the player they spread.")] private float m_Spread = 6f;
        [SerializeField, Min(0f), Tooltip("Before the enemy's damage multiplier.")] private float m_Damage = 10f;

        public override void Begin(Enemy boss, BossAttackState state, in EnemyTickContext context)
        {
            state.NextTime = context.RunTime;
            Drop(boss, state, context);
        }

        public override bool Tick(Enemy boss, BossAttackState state, in EnemyTickContext context, float deltaTime)
        {
            while (state.Count < m_Count && context.RunTime >= state.NextTime)
                Drop(boss, state, context);
            return state.Count >= m_Count;
        }

        private void Drop(Enemy boss, BossAttackState state, in EnemyTickContext context)
        {
            int index = state.Count++;
            state.NextTime += m_IntervalSeconds;
            Vector2 centre = context.PlayerPosition;
            if (index % k_AimedEvery != 0)
            {
                int slot = index * 5 % m_Count; // near and far in turn instead of inside out
                float distance = m_Spread * Mathf.Sqrt((slot + 0.5f) / m_Count);
                float angle = slot * k_GoldenAngleRadians + state.Casts; // another layout each time
                centre += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            }

            context.Hazards?.Meteor(centre, m_Radius, m_DelaySeconds, m_Damage * boss.DamageMultiplier, boss);
        }
    }
}
