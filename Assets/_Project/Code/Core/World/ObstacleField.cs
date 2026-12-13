using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// A stage's static obstacles in a uniform grid, built once at run start, so each query checks only the obstacles
    /// near it (TECHNICAL_DESIGN.md, Sections 7.10 and 9.1).
    /// </summary>
    /// <remarks>Each obstacle is registered in every cell its bounding box touches. Queries allocate nothing.</remarks>
    public sealed class ObstacleField
    {
        // A few passes settle a circle touching several obstacles; with the generator's minimum gap one pass suffices.
        private const int k_MaxPasses = 4;

        private readonly ObstacleData[] m_Obstacles;
        private readonly bool[] m_Removed;
        private readonly int[][] m_Cells;
        private readonly Vector2 m_Origin;
        private readonly float m_CellSize;
        private readonly int m_Columns;
        private readonly int m_Rows;

        public ObstacleField(IReadOnlyList<ObstacleData> obstacles, Vector2 areaSize, float cellSize = 4f)
        {
            m_CellSize = cellSize;
            m_Origin = -areaSize * 0.5f;
            m_Columns = Mathf.Max(1, Mathf.CeilToInt(areaSize.x / cellSize));
            m_Rows = Mathf.Max(1, Mathf.CeilToInt(areaSize.y / cellSize));

            m_Obstacles = new ObstacleData[obstacles.Count];
            m_Removed = new bool[obstacles.Count];
            var buckets = new List<int>[m_Columns * m_Rows];
            for (int i = 0; i < obstacles.Count; i++)
            {
                ObstacleData obstacle = obstacles[i];
                m_Obstacles[i] = obstacle;
                GetCellRange(obstacle.Position, obstacle.Radius, out int minX, out int minY, out int maxX, out int maxY);
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                        (buckets[y * m_Columns + x] ??= new List<int>()).Add(i);
            }

            m_Cells = new int[buckets.Length][];
            for (int i = 0; i < buckets.Length; i++)
                m_Cells[i] = buckets[i]?.ToArray();
        }

        /// <summary>Pushes a circle out of every obstacle it overlaps.</summary>
        public Vector2 PushOut(Vector2 position, float radius)
        {
            for (int pass = 0; pass < k_MaxPasses; pass++)
            {
                bool moved = false;
                GetCellRange(position, radius, out int minX, out int minY, out int maxX, out int maxY);
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        int[] cell = m_Cells[y * m_Columns + x];
                        if (cell == null)
                            continue;

                        for (int i = 0; i < cell.Length; i++)
                        {
                            if (m_Removed[cell[i]])
                                continue;

                            ObstacleData obstacle = m_Obstacles[cell[i]];
                            Vector2 pushed = CollisionRules.PushOutOfCircle(position, radius, obstacle.Position, obstacle.Radius);
                            if (pushed != position)
                            {
                                position = pushed;
                                moved = true;
                            }
                        }
                    }
                }

                if (!moved)
                    break;
            }

            return position;
        }

        /// <summary>Removes every obstacle that touches the circle, for the rest of the run.</summary>
        public void RemoveTouching(in Circle circle)
        {
            for (int i = 0; i < m_Obstacles.Length; i++)
                m_Removed[i] |= Touches(circle, m_Obstacles[i]);
        }

        public static bool Touches(in Circle circle, in ObstacleData obstacle)
        {
            float reach = circle.Radius + obstacle.Radius;
            return (obstacle.Position - circle.Centre).sqrMagnitude < reach * reach;
        }

        /// <summary>Whether a circle overlaps any obstacle.</summary>
        public bool Overlaps(Vector2 position, float radius)
        {
            GetCellRange(position, radius, out int minX, out int minY, out int maxX, out int maxY);
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int[] cell = m_Cells[y * m_Columns + x];
                    if (cell == null)
                        continue;

                    for (int i = 0; i < cell.Length; i++)
                    {
                        if (m_Removed[cell[i]])
                            continue;

                        ObstacleData obstacle = m_Obstacles[cell[i]];
                        float minDistance = radius + obstacle.Radius;
                        if ((position - obstacle.Position).sqrMagnitude < minDistance * minDistance)
                            return true;
                    }
                }
            }

            return false;
        }

        private void GetCellRange(Vector2 centre, float radius, out int minX, out int minY, out int maxX, out int maxY)
        {
            minX = CellIndex(centre.x - radius - m_Origin.x, m_Columns);
            maxX = CellIndex(centre.x + radius - m_Origin.x, m_Columns);
            minY = CellIndex(centre.y - radius - m_Origin.y, m_Rows);
            maxY = CellIndex(centre.y + radius - m_Origin.y, m_Rows);
        }

        private int CellIndex(float offset, int count)
        {
            return Mathf.Clamp(Mathf.FloorToInt(offset / m_CellSize), 0, count - 1);
        }
    }
}
