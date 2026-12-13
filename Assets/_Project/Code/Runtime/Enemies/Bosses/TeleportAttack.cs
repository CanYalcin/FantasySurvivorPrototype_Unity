using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The boss vanishes, its landing spot is marked where the player stands, and it lands there with a strike
    /// (TECHNICAL_DESIGN.md, Section 7.4). It cannot be hit while it is gone.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Boss Attacks/Teleport", fileName = "TeleportAttack")]
    public sealed class TeleportAttack : BossAttack
    {
        [SerializeField, Min(0.1f), Tooltip("Seconds between vanishing and landing; also the warning.")] private float m_GoneSeconds = 1f;
        [SerializeField, Min(0.1f)] private float m_StrikeRadius = 2.5f;
        [SerializeField, Min(0f), Tooltip("Before the enemy's damage multiplier.")] private float m_Damage = 15f;

        public override void Begin(Enemy boss, BossAttackState state, in EnemyTickContext context)
        {
            state.Target = context.PlayerPosition;
            state.EndTime = context.RunTime + m_GoneSeconds;
            boss.SetHidden(true);
            context.Hazards?.Strike(state.Target, m_StrikeRadius, m_GoneSeconds, m_Damage * boss.DamageMultiplier, boss);
        }

        public override bool Tick(Enemy boss, BossAttackState state, in EnemyTickContext context, float deltaTime)
        {
            if (context.RunTime < state.EndTime)
                return false;

            boss.JumpTo(state.Target);
            boss.SetHidden(false);
            return true;
        }
    }
}
