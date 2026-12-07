using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Per-frame data shared by every enemy behaviour tick. Built once per frame by <see cref="RunSession"/>
    /// from positions written earlier in the same tick (TECHNICAL_DESIGN.md, Section 6).
    /// </summary>
    public readonly struct EnemyTickContext
    {
        public readonly Vector2 PlayerPosition;

        /// <summary>The EnemySystem registry, including the enemy being ticked. Iterate by index.</summary>
        public readonly IReadOnlyList<Enemy> ActiveEnemies;

        public EnemyTickContext(Vector2 playerPosition, IReadOnlyList<Enemy> activeEnemies)
        {
            PlayerPosition = playerPosition;
            ActiveEnemies = activeEnemies;
        }
    }
}
