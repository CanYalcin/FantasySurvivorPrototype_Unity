using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// One kind of boss attack (TECHNICAL_DESIGN.md, Section 7.4). <see cref="BossBehaviour"/> begins it, ticks it until it
    /// is finished, and then lets the boss recover. A boss is a list of these assets.
    /// </summary>
    /// <remarks>
    /// Stateless like a behaviour: only private serialized configuration here, everything that changes lives in
    /// <see cref="BossAttackState"/>. The boss does not chase while an attack runs; the attack moves it if it wants to.
    /// </remarks>
    public abstract class BossAttack : ScriptableObject
    {
        [SerializeField, Min(0f), Tooltip("The boss stands still for this long afterwards and can be hit.")]
        private float m_RecoverSeconds = 1f;

        [SerializeField, Tooltip("Also starts while the boss is off screen. Only for attacks whose warning is at the player.")]
        private bool m_MayStartOffScreen;

        [SerializeField, Tooltip("Never directly after this attack (while the boss is on screen).")]
        private BossAttack m_NotAfter;

        public float RecoverSeconds => m_RecoverSeconds;
        public bool MayStartOffScreen => m_MayStartOffScreen;
        public BossAttack NotAfter => m_NotAfter;

        /// <summary>False when the attack makes no sense now; the boss then picks another one.</summary>
        public virtual bool CanBegin(Enemy boss, in EnemyTickContext context) => true;

        public abstract void Begin(Enemy boss, BossAttackState state, in EnemyTickContext context);

        /// <summary>Called every tick after the one it began in. Returns true when the attack is finished.</summary>
        public abstract bool Tick(Enemy boss, BossAttackState state, in EnemyTickContext context, float deltaTime);

        /// <summary>Turns a direction counterclockwise.</summary>
        protected static Vector2 Rotate(Vector2 direction, float radians)
        {
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
        }

        /// <summary>The unit direction from the boss to the player; right when they stand on each other.</summary>
        protected static Vector2 DirectionToPlayer(Enemy boss, in EnemyTickContext context)
        {
            Vector2 toPlayer = context.PlayerPosition - boss.Position;
            return toPlayer.sqrMagnitude > 1e-8f ? toPlayer.normalized : Vector2.right;
        }
    }
}
