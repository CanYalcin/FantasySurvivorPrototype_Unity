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

        /// <summary>The camera's visible area; zero-size (tests) counts as everywhere on screen.</summary>
        public readonly Rect VisibleArea;

        /// <summary>Where ranged enemies fire their shots; null when no enemy fires (tests).</summary>
        public readonly EnemyProjectileSystem Shots;

        /// <summary>Where bosses start their ground hazards; null when no enemy does (tests).</summary>
        public readonly EnemyHazardSystem Hazards;

        /// <summary>The ring that confines the player and bosses in the stage boss fight; null otherwise.</summary>
        public readonly Circle? Arena;

        /// <summary>For behaviours that remove their own enemy; null in tests that need none.</summary>
        public readonly EnemySystem Enemies;

        private const float k_OnScreenInset = 0.5f;

        public EnemyTickContext(Vector2 playerPosition, IReadOnlyList<Enemy> activeEnemies, PlayerHealth player, float runTime,
            StageWorld world = null, Rect visibleArea = default, EnemyProjectileSystem shots = null,
            EnemyHazardSystem hazards = null, Circle? arena = null, EnemySystem enemies = null)
        {
            Enemies = enemies;
            Arena = arena;
            Hazards = hazards;
            VisibleArea = visibleArea;
            Shots = shots;
            World = world;
            PlayerPosition = playerPosition;
            ActiveEnemies = activeEnemies;
            Player = player;
            RunTime = runTime;
        }

        /// <summary>
        /// Whether a position is visibly on screen (inside the view shrunk by half a unit). Ranged attacks start only on
        /// screen (TECHNICAL_DESIGN.md, Section 7.3).
        /// </summary>
        public bool IsOnScreen(Vector2 position)
        {
            if (VisibleArea.width <= 0f || VisibleArea.height <= 0f)
                return true;

            return position.x >= VisibleArea.xMin + k_OnScreenInset && position.x <= VisibleArea.xMax - k_OnScreenInset
                && position.y >= VisibleArea.yMin + k_OnScreenInset && position.y <= VisibleArea.yMax - k_OnScreenInset;
        }
    }
}
