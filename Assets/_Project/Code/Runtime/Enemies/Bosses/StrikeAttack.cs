using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Marks circles around the boss that land together (TECHNICAL_DESIGN.md, Section 7.4): one on the boss is a slam,
    /// several can cover its surroundings in any shape. The shape is turned toward the player, and may grow at low health.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Boss Attacks/Strike", fileName = "StrikeAttack")]
    public sealed class StrikeAttack : BossAttack
    {
        [SerializeField, Tooltip("The circles' centres from the boss: X toward the player, Y to the side.")]
        private Vector2[] m_Centres = { Vector2.zero };

        [SerializeField, Min(0.1f)] private float m_Radius = 4f;
        [SerializeField, Min(1f), Tooltip("The whole shape's size below the boss's low-health mark; 1 for no change.")] private float m_LowHealthSize = 1f;
        [SerializeField, Min(0f), Tooltip("Seconds from the marker to the impact.")] private float m_DelaySeconds = 1.4f;
        [SerializeField, Min(0f), Tooltip("Before the enemy's damage multiplier.")] private float m_Damage = 15f;

        public override void Begin(Enemy boss, BossAttackState state, in EnemyTickContext context)
        {
            Vector2 forward = DirectionToPlayer(boss, context);
            var side = new Vector2(-forward.y, forward.x);
            float size = state.IsLowHealth ? m_LowHealthSize : 1f;
            foreach (Vector2 centre in m_Centres)
            {
                context.Hazards?.Strike(boss.Position + (forward * centre.x + side * centre.y) * size, m_Radius * size, m_DelaySeconds, m_Damage * boss.DamageMultiplier, boss);
            }

            state.EndTime = context.RunTime + m_DelaySeconds;
        }

        public override bool Tick(Enemy boss, BossAttackState state, in EnemyTickContext context, float deltaTime)
        {
            return context.RunTime >= state.EndTime;
        }
    }
}
