using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// The stage's play area and obstacles at runtime: resolves moving circles and picks valid spawn positions
    /// (TECHNICAL_DESIGN.md, Section 7.10). The area is centred on the origin.
    /// </summary>
    public sealed class StageWorld
    {
        private const int k_SpawnAttempts = 8;
        private const int k_ArenaSpawnAttempts = 32;
        private const float k_ArenaPlayerMargin = 1f;
        private const float k_TowardsSpread = 40f * Mathf.Deg2Rad;

        private readonly ObstacleField m_Field;
        private readonly Vector2[] m_Candidates = new Vector2[k_SpawnAttempts];

        public StageWorld(Vector2 areaSize, IReadOnlyList<ObstacleData> obstacles)
        {
            AreaSize = areaSize;
            m_Field = new ObstacleField(obstacles, areaSize);
        }

        public Vector2 AreaSize { get; }

        /// <summary>The ring that confines the player and bosses during the stage boss fight; null otherwise.</summary>
        public Circle? Arena { get; private set; }

        /// <summary>Raised when the arena rises, shrinks or falls.</summary>
        public event System.Action ArenaChanged;

        /// <summary>
        /// Raises an arena around the player, shifted so that it fits the area, and removes the obstacles it touches for the
        /// rest of the run. It is never shifted so far that the player would end up outside: in a corner of the area it
        /// reaches a little past it instead.
        /// </summary>
        public Circle RaiseArena(Vector2 player, float radius)
        {
            Vector2 fitting = CollisionRules.ClampToArea(player, radius, AreaSize);
            Vector2 centre = player + Vector2.ClampMagnitude(fitting - player, Mathf.Max(0f, radius - k_ArenaPlayerMargin));
            var arena = new Circle(centre, radius);
            m_Field.RemoveTouching(arena);
            Arena = arena;
            ArenaChanged?.Invoke();
            return arena;
        }

        /// <summary>Tightens the arena around its centre; it never grows. Whoever is confined and left outside is pushed in.</summary>
        public void ShrinkArena(float radius)
        {
            if (Arena == null || radius >= Arena.Value.Radius)
                return;

            Arena = new Circle(Arena.Value.Centre, radius);
            ArenaChanged?.Invoke();
        }

        public void LowerArena()
        {
            if (Arena == null)
                return;

            Arena = null;
            ArenaChanged?.Invoke();
        }

        /// <summary>
        /// Pushes a circle out of obstacles, then keeps it inside the area, and inside the arena too if it is
        /// <paramref name="confined"/> (the player and bosses).
        /// </summary>
        public Vector2 Resolve(Vector2 position, float radius, bool confined = false)
        {
            position = CollisionRules.ClampToArea(m_Field.PushOut(position, radius), radius, AreaSize);
            return confined && Arena != null ? CollisionRules.ClampToCircle(position, radius, Arena.Value) : position;
        }

        /// <summary>Inside the area and not overlapping an obstacle.</summary>
        public bool IsValidSpawn(Vector2 position, float radius)
        {
            float halfWidth = AreaSize.x * 0.5f - radius;
            float halfHeight = AreaSize.y * 0.5f - radius;
            return Mathf.Abs(position.x) <= halfWidth && Mathf.Abs(position.y) <= halfHeight && !m_Field.Overlaps(position, radius);
        }

        /// <summary>
        /// A valid spawn point just outside <paramref name="view"/>: tries several random directions; if none is valid,
        /// resolves the candidates into the area and prefers one that is still off-screen. With <paramref name="towards"/>,
        /// the directions stay within <see cref="k_TowardsSpread"/> of it, unless the area ends on that side. A
        /// <paramref name="confined"/> point also lies inside the arena, in any direction if that one leads out of it.
        /// </summary>
        public Vector2 FindSpawnPoint(Rect view, float margin, float radius, System.Random random, Vector2 towards = default, bool confined = false)
        {
            float expand = margin + radius;
            float halfWidth = view.width * 0.5f + expand;
            float halfHeight = view.height * 0.5f + expand;
            Vector2 centre = view.center;
            float limitX = AreaSize.x * 0.5f - radius;
            float limitY = AreaSize.y * 0.5f - radius;

            Circle? arena = confined ? Arena : null;
            int attempts = arena != null ? k_ArenaSpawnAttempts : k_SpawnAttempts;
            for (int i = 0; i < attempts; i++)
            {
                float angle = towards.sqrMagnitude > 1e-8f && i < k_SpawnAttempts
                    ? Mathf.Atan2(towards.y, towards.x) + ((float)random.NextDouble() * 2f - 1f) * k_TowardsSpread
                    : (float)(random.NextDouble() * Mathf.PI * 2.0);
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float scaleX = Mathf.Abs(direction.x) > 1e-4f ? halfWidth / Mathf.Abs(direction.x) : float.MaxValue;
                float scaleY = Mathf.Abs(direction.y) > 1e-4f ? halfHeight / Mathf.Abs(direction.y) : float.MaxValue;
                Vector2 candidate = centre + direction * Mathf.Min(scaleX, scaleY);

                // Near an edge, a point past it is mirrored to the opposite side of the view, which stays off-screen
                // and lies inside the area whenever the view is smaller than the area.
                if (Mathf.Abs(candidate.x) > limitX)
                    candidate.x = 2f * centre.x - candidate.x;
                if (Mathf.Abs(candidate.y) > limitY)
                    candidate.y = 2f * centre.y - candidate.y;

                if (IsValidSpawn(candidate, radius) && (arena == null || CollisionRules.ClampToCircle(candidate, radius, arena.Value) == candidate))
                    return candidate;

                m_Candidates[i % k_SpawnAttempts] = candidate;
            }

            for (int i = 0; i < k_SpawnAttempts; i++)
            {
                Vector2 resolved = Resolve(m_Candidates[i], radius, confined);
                if (!view.Contains(resolved) && IsValidSpawn(resolved, radius))
                    return resolved;
            }

            return Resolve(m_Candidates[0], radius, confined);
        }
    }
}
