using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Draws the stage's obstacles as placeholder sprites, built once at run start (TECHNICAL_DESIGN.md, Section 7.10).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ObstacleView : MonoBehaviour
    {
        [SerializeField]
        private Sprite m_Sprite;

        [SerializeField]
        private Color m_Color = new Color(0.32f, 0.32f, 0.36f, 1f);

        [SerializeField]
        private int m_SortingOrder = -6;

        public void Initialize(IReadOnlyList<ObstacleData> obstacles)
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                var obstacle = new GameObject("Obstacle " + i);
                obstacle.transform.SetParent(transform, false);
                obstacle.transform.position = obstacles[i].Position;
                float diameter = obstacles[i].Radius * 2f;
                obstacle.transform.localScale = new Vector3(diameter, diameter, 1f);
                var renderer = obstacle.AddComponent<SpriteRenderer>();
                renderer.sprite = m_Sprite;
                renderer.color = m_Color;
                renderer.sortingOrder = m_SortingOrder;
            }
        }
    }
}
