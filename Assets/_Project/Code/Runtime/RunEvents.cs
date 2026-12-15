using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Gameplay moments of one run that several unrelated systems react to (TECHNICAL_DESIGN.md, Section 5).
    /// Created by <see cref="StageRoot"/> for each run; not static.
    /// </summary>
    /// <remarks>Events are added when a listener needs them.</remarks>
    public sealed class RunEvents
    {
        /// <summary>An enemy killed by the player, resolved in tick step 7: its definition and death position.</summary>
        public event Action<EnemyDefinition, Vector2> EnemyKilled;

        /// <summary>The player reached a new level; raised once per level gained.</summary>
        public event Action<int> LevelGained;

        /// <summary>The player collected health, also at full health.</summary>
        public event Action HealthCollected;

        internal void RaiseHealthCollected() => HealthCollected?.Invoke();

        internal void RaiseEnemyKilled(EnemyDefinition definition, Vector2 position)
        {
            EnemyKilled?.Invoke(definition, position);
        }

        internal void RaiseLevelGained(int level)
        {
            LevelGained?.Invoke(level);
        }
    }
}
