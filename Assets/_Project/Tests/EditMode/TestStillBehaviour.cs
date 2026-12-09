using System;
using Game.Core;
using Game.Runtime;

namespace Game.Tests
{
    /// <summary>
    /// Test-only enemy behaviour that never moves, so contact tests are deterministic. <see cref="OnTick"/> lets a
    /// test act during the enemy's tick (for example, despawn it); tests reset it in their teardown.
    /// </summary>
    public sealed class TestStillBehaviour : EnemyTickBehaviour
    {
        public static Action<Enemy> OnTick;

        public override EnemyBehaviourState CreateState()
        {
            return new State();
        }

        public override void Tick(Enemy enemy, EnemyBehaviourState state, in EnemyTickContext context, float deltaTime)
        {
            OnTick?.Invoke(enemy);
        }

        [Serializable]
        private sealed class State : EnemyBehaviourState
        {
        }
    }
}
