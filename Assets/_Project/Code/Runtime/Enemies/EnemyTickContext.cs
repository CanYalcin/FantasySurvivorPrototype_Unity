using System.Collections.Generic;
using Game.Core;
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

        /// <summary>The player's health, the target of contact damage.</summary>
        public readonly PlayerHealth Player;

        /// <summary>Seconds of gameplay ticked in this run; contact cooldowns are measured against it.</summary>
        public readonly float RunTime;

        /// <summary>The play area and obstacles each enemy resolves against after moving; null means unbounded.</summary>
        public readonly StageWorld World;

        public EnemyTickContext(Vector2 playerPosition, IReadOnlyList<Enemy> activeEnemies, PlayerHealth player, float runTime,
            StageWorld world = null)
        {
            World = world;
            PlayerPosition = playerPosition;
            ActiveEnemies = activeEnemies;
            Player = player;
            RunTime = runTime;
        }
    }
}
